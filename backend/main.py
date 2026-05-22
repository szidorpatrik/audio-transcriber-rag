import io
import os
import re
import subprocess
import logging

from pydantic import BaseModel
import requests
from fastapi import FastAPI, File, UploadFile, HTTPException

app = FastAPI()

# ============================================================================
# CONFIG
# ============================================================================

WHISPER_URL = "http://whisper:8080/inference"
LLM_URL = "http://llm:8080/v1/chat/completions"

DEBUG_DIR = "./debug_audio"
os.makedirs(DEBUG_DIR, exist_ok=True)

# Optional timeout protection
REQUEST_TIMEOUT = 300

# ============================================================================
# LOGGING
# ============================================================================

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
)

logger = logging.getLogger(__name__)

# ============================================================================
# HELPERS
# ============================================================================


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
        # Input
        "-i",
        "pipe:0",
        # Audio cleanup
        "-af",
        (
            "silenceremove="
            "start_periods=1:"
            "start_silence=0.3:"
            "start_threshold=-50dB:"
            "stop_periods=-1:"
            "stop_silence=1:"
            "stop_threshold=-50dB,"
            "highpass=f=80,"
            "loudnorm"
        ),
        # Mono
        "-ac",
        "1",
        # 16khz
        "-ar",
        "16000",
        # WAV output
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


# ============================================================================
# ASK ENDPOINT
# ============================================================================


@app.post("/ask")
def ask(audio_text: str, question: str):
    payload = {
        "messages": [
            {
                "role": "system",
                "content": (
                    "You answer questions about transcripts." "Be concise and accurate."
                ),
            },
            {
                "role": "user",
                "content": (f"Transcript:\n{audio_text}\n\n" f"Question:\n{question}"),
            },
        ]
    }

    try:
        response = requests.post(
            LLM_URL,
            json=payload,
            timeout=REQUEST_TIMEOUT,
        )
        response.raise_for_status()
        return response.json()

    except requests.exceptions.RequestException as e:
        logger.exception("LLM communication failed")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )


# ============================================================================
# SUMMARIZE ENDPOINT
# ============================================================================

class SummarizeRequest(BaseModel):
    audio_text: str

@app.post("/summarize")
def summarize(request: SummarizeRequest):
    audio_text = request.audio_text

    payload = {
        "messages": [
            {
                "role": "system",
                "content": (
                    """
You are a structured data extraction system.

Return ONLY valid JSON.

Rules:
- No markdown
- No code fences
- No explanations
- Output must be parseable JSON
- Do not include trailing commas
- Preserve important technical details
- Avoid duplicate bulletpoints

Required JSON schema:

{
  "summary": "string",
  "bulletpoints": [
    {
      "title": "string",
      "details": "string"
    }
  ]
}

Requirements:
- Generate 5-10 bulletpoints
- title:
  - concise
  - maximum 8 words
- details:
  - 1-3 sentences
  - technically informative
  - clear and professional
"""
                ),
            },
            {"role": "user", "content": f"Transcript:\n{audio_text}"},
        ]
    }

    try:
        response = requests.post(
            LLM_URL,
            json=payload,
            timeout=REQUEST_TIMEOUT,
        )
        response.raise_for_status()
        return response.json()

    except requests.exceptions.RequestException as e:
        logger.exception("LLM communication failed")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )


# ============================================================================
# TRANSCRIBE ENDPOINT
# ============================================================================

@app.post("/transcribe")
def transcribe(
    file: UploadFile = File(...),
    language: str = "None",
):
    try:
        # 1. Convert audio to optimized WAV
        wav_buffer = convert_to_wav(file)
        
        # 2. Save debug copy
        safe_filename = sanitize_filename(file.filename or "audio")
        debug_filename = f"converted_{safe_filename}.wav"
        debug_filepath = os.path.join(DEBUG_DIR, debug_filename)

        with open(debug_filepath, "wb") as debug_file:
            debug_file.write(wav_buffer.getvalue())

        logger.info("Saved converted audio to %s", debug_filepath)
        
        # 3. Whisper parameters
        whisper_form_data = {
            "language": language,
            "temperature": "0.0",
            "beam_size": "5",
            "best_of": "3",
            "condition_on_previous_text": "false",
            "compression_ratio_threshold": "2.2",
            "logprob_threshold": "-0.8",
            "no_speech_threshold": "0.7",
        }

        # Remove empty values
        whisper_form_data = {k: v for k, v in whisper_form_data.items() if v != ""}
        
        # 4. Send to Whisper container
        wav_buffer.seek(0)
        response = requests.post(
            WHISPER_URL,
            files={"file": (debug_filename, wav_buffer, "audio/wav")},
            data=whisper_form_data,
            timeout=REQUEST_TIMEOUT,
        )
        
        # 5. Handle Whisper errors
        if response.status_code != 200:
            logger.error("Whisper error %s: %s", response.status_code, response.text)
            raise HTTPException(
                status_code=response.status_code,
                detail=f"Whisper container error: {response.text}",
            )
        
        # 6. Parse response
        try:
            response_json = response.json()
        except Exception:
            logger.error("Whisper returned invalid JSON: %s", response.text)
            raise HTTPException(
                status_code=502, detail=("Whisper returned invalid JSON response.")
            )

        transcript = response_json.get("text", "").strip()

        if not transcript:
            logger.warning("Whisper returned empty transcript.")

        logger.info("Transcription completed successfully.")
        
        # 7. Return result
        return {
            "transcript": transcript,
        }

    except HTTPException:
        raise

    except requests.exceptions.Timeout:
        logger.exception("Whisper request timed out")

        raise HTTPException(status_code=504, detail="Whisper transcription timed out.")

    except requests.exceptions.RequestException as e:
        logger.exception("Whisper connection failed")

        raise HTTPException(
            status_code=502, detail=f"Failed to connect to Whisper container: {str(e)}"
        )

    except Exception as e:
        logger.exception("Unexpected transcription error")

        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")


