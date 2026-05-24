import asyncio
import io
import html
import re
import subprocess
import logging
from fastapi import HTTPException, UploadFile

# Simply grab the logger for this module name
logger = logging.getLogger(__name__)


def sanitize_filename(filename: str) -> str:
    """
    Prevent unsafe filenames from reaching filesystem.
    """
    if not filename:
        return "audio"
    sanitized = re.sub(r"[^a-zA-Z0-9._-]", "_", filename)
    return sanitized[:200]


async def convert_to_wav(file: UploadFile) -> io.BytesIO:
    file_bytes = await file.read()
    if not file_bytes:
        raise HTTPException(status_code=400, detail="Uploaded file is empty.")

    ffmpeg_command = [
        "ffmpeg",
        "-hide_banner",
        "-loglevel",
        "error",
        "-i",
        "pipe:0",
        "-af",
        (
            "highpass=f=80,"
            "loudnorm,"
            "silenceremove=start_periods=1:start_silence=0.3:start_threshold=-50dB:"
            "stop_periods=-1:stop_duration=0.8:stop_silence=0.3:stop_threshold=-50dB"
        ),
        "-ac",
        "1",
        "-ar",
        "16000",
        "-f",
        "wav",
        "pipe:1",
    ]

    try:
        process = await asyncio.create_subprocess_exec(
            *ffmpeg_command,
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
        )
        stdout_data, stderr_data = await process.communicate(input=file_bytes)

        if process.returncode != 0:
            error_log = stderr_data.decode("utf-8", errors="ignore")
            logger.error("FFmpeg pre-processing failed: %s", error_log)
            raise HTTPException(status_code=400, detail="Audio pre-processing failed.")

        return io.BytesIO(stdout_data)
    except HTTPException:
        raise
    except Exception as e:
        logger.exception("Unexpected audio conversion error")
        raise HTTPException(status_code=500, detail="Internal audio conversion crash.")


async def get_dynamic_split_times(
    master_path: str, target_chunk_size: float = 30.0, max_chunk_size: float = 40.0
) -> str:
    """
    Silencedetect based dynamic splitting to find optimal chunk boundaries for Whisper.
    Returns a comma-separated string of split times in seconds.
    """
    # silencdetect filter command to analyze the audio and find silences
    cmd = [
        "ffmpeg",
        "-hide_banner",
        "-i",
        master_path,
        "-af",
        "silencedetect=noise=-45dB:d=0.3",
        "-f",
        "null",
        "-",
    ]

    process = await asyncio.create_subprocess_exec(
        *cmd, stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.PIPE
    )
    _, stderr_data = await process.communicate()
    output = stderr_data.decode("utf-8", errors="ignore")

    # Extract silence start and end times using regex
    silence_starts = [
        float(x) for x in re.findall(r"silence_start:\s+(\d+\.?\d*)", output)
    ]
    silence_ends = [float(x) for x in re.findall(r"silence_end:\s+(\d+\.?\d*)", output)]

    # If no silences detected or mismatch in starts/ends, return empty string to trigger fallback
    if not silence_starts or len(silence_starts) != len(silence_ends):
        return ""

    # Get the midpoints of silences to use as potential split points
    silence_midpoints = [
        (start + end) / 2 for start, end in zip(silence_starts, silence_ends)
    ]

    split_times = []
    last_split = 0.0

    # Find the closest silence midpoint to our target chunk size,
    # but also enforce a max chunk size to avoid very long segments if silences are sparse
    for midpoint in silence_midpoints:
        current_chunk_len = midpoint - last_split

        # If the current chunk length is within a reasonable range of our target
        if (
            current_chunk_len >= (target_chunk_size - 5.0)
            and current_chunk_len <= max_chunk_size
        ):
            split_times.append(f"{midpoint:.2f}")
            last_split = midpoint
        # If the current chunk length exceeds our max, we force a split at the max chunk size
        elif current_chunk_len > max_chunk_size:
            forced_split = last_split + target_chunk_size
            split_times.append(f"{forced_split:.2f}")
            last_split = forced_split

    return ",".join(split_times)


def get_whisper_config(language: str) -> dict[str, str]:
    lang_code = language if language and language != "None" else "auto"
    return {
        "language": lang_code,
        "beam_size": "5",
        "best_of": "5",
        # Enable conditioning on previous text to maintain language consistency
        "condition_on_previous_text": "true",
        "compression_ratio_threshold": "2.0",
        "logprob_threshold": "-0.5",
        "no_speech_threshold": "0.6",
        "temperature": "0.0",
        # Include language hint in prompt to improve language detection
        "prompt": f"Transcribe accurately in {lang_code}. Include slang and swear words.",
    }


def get_segment_command(
    master_filepath: str, chunk_pattern: str, split_times: str = "30"
) -> list[str]:
    is_explicit_list = "," in split_times
    time_flag = "-segment_times" if is_explicit_list else "-segment_time"

    return [
        "ffmpeg",
        "-hide_banner",
        "-loglevel",
        "error",
        "-i",
        master_filepath,
        "-f",
        "segment",
        time_flag,
        split_times,
        "-c",
        "copy",
        chunk_pattern,
    ]


def clean_llm_transcript(text: str) -> str:
    if not text:
        return ""

    # 1. Unescape HTML entities (handles &amp;, &quot;, &#39;, etc., common in raw API outputs)
    cleaned = html.unescape(text)

    # 2. Strip Markdown block syntax (if the LLM wrapped response in ```xml or ```text)
    cleaned = re.sub(r"^```[a-zA-Z]*\n|```$", "", cleaned, flags=re.MULTILINE)

    # 3. Your Regex + Extras: Removes music notes, replacement chars (), control codes, and BOMs
    # Added \x7f-\x9f (C1 control codes) and \ufeff (Byte Order Mark)
    cleaned = re.sub(r"[♪ÿ\ufffd\x00-\x1f\x7f-\x9f\ufeff]", "", cleaned)

    # 4. Normalize Whitespace: Collapse multiple spaces/tabs but preserve single line breaks
    cleaned = re.sub(r"[ \t]+", " ", cleaned)  # Space/tab compression
    cleaned = re.sub(r"\n\s*\n+", "\n\n", cleaned)  # Max 2 consecutive newlines

    return cleaned.strip()
