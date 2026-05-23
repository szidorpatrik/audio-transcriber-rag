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
            stderr=subprocess.PIPE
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


def get_whisper_config(language: str) -> dict[str, str]:
    return {
        "language": language if language and language != "None" else "auto",
        "beam_size": "1",
        "best_of": "5",
        # Structural safety nets for large-v3 stability
        "condition_on_previous_text": "false",
        "compression_ratio_threshold": "2.4",
        "logprob_threshold": "-1.0",
        "no_speech_threshold": "0.6",
    }


def get_segment_command(master_filepath: str, chunk_pattern: str) -> list[str]:
    return [
        "ffmpeg",
        "-hide_banner",
        "-loglevel",
        "error",
        "-i",
        master_filepath,
        "-f",
        "segment",
        "-segment_time",
        "30",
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
