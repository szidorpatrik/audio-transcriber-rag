import io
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


def convert_to_wav(file: UploadFile) -> io.BytesIO:
    """
    Converts uploaded audio into optimized mono 16kHz WAV for Whisper.
    Includes:
    - loudness normalization
    - high-pass filtering
    - low-pass filtering
    """
    file_bytes = file.file.read()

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
            "silenceremove="
            "start_periods=1:"
            "start_silence=0.3:"
            "start_threshold=-50dB:"
            "stop_periods=-1:"
            "stop_duration=0.8:"
            "stop_silence=0.3:"
            "stop_threshold=-50dB"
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
        process = subprocess.Popen(
            ffmpeg_command,
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
        )

        stdout_data, stderr_data = process.communicate(input=file_bytes)

        if process.returncode != 0:
            ffmpeg_error = stderr_data.decode("utf-8", errors="ignore")
            logger.error("FFmpeg failed: %s", ffmpeg_error)
            raise HTTPException(
                status_code=400, detail=f"FFmpeg conversion failed: {ffmpeg_error}"
            )

        if not stdout_data:
            raise HTTPException(
                status_code=400, detail="FFmpeg produced empty WAV output."
            )

        logger.info("Audio conversion successful.")
        return io.BytesIO(stdout_data)

    except HTTPException:
        raise
    except Exception as e:
        logger.exception("Unexpected audio conversion error")
        raise HTTPException(
            status_code=500, detail=f"Audio conversion crashed: {str(e)}"
        )


def get_whisper_config(language: str) -> dict[str, str]:
    return {
        "language": language if language and language != "None" else "auto",
        "beam_size": "5",
        "best_of": "5",
        # Structural safety nets for large-v3 stability
        "condition_on_previous_text": "false",
        "compression_ratio_threshold": "2.4",
        "logprob_threshold": "-1.0",
        "no_speech_threshold": "0.6",
    }
