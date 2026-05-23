import os
import logging
import requests
from fastapi import FastAPI, File, Form, UploadFile, HTTPException

# Backend module imports
from models import AskRequest, SummarizeRequest
from helpers import sanitize_filename, convert_to_wav
from prompts import ASK_SYSTEM_PROMPT, SUMMARIZE_SYSTEM_PROMPT

# ============================================================================
# CONFIG
# ============================================================================
WHISPER_URL = "http://whisper:8080/inference"
LLM_URL = "http://llm:8080/v1/chat/completions"
DEBUG_DIR = "/app/debug_audio"
REQUEST_TIMEOUT = 300

os.makedirs(DEBUG_DIR, exist_ok=True)

# ============================================================================
# LOGGING (Configured once globally)
# ============================================================================
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
)
logger = logging.getLogger(__name__)

app = FastAPI()

# ============================================================================
# ENDPOINTS
# ============================================================================


@app.post("/ask")
def ask(request: AskRequest):
    audio_text = request.audio_text
    question = request.question

    payload = {
        "messages": [
            {
                "role": "system",
                "content": ASK_SYSTEM_PROMPT,
            },
            {
                "role": "user",
                "content": f"Transcript:\n{audio_text}\n\nQuestion:\n{question}",
            },
        ]
    }

    try:
        response = requests.post(LLM_URL, json=payload, timeout=REQUEST_TIMEOUT)
        response.raise_for_status()
        return response.json()
    except requests.exceptions.RequestException as e:
        logger.exception("LLM communication failed")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )


@app.post("/summarize")
def summarize(request: SummarizeRequest):
    audio_text = request.audio_text

    payload = {
        "messages": [
            {
                "role": "system",
                "content": SUMMARIZE_SYSTEM_PROMPT,
            },
            {"role": "user", "content": f"Transcript:\n{audio_text}"},
        ]
    }

    try:
        response = requests.post(LLM_URL, json=payload, timeout=REQUEST_TIMEOUT)
        response.raise_for_status()
        return response.json()
    except requests.exceptions.RequestException as e:
        logger.exception("LLM communication failed")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )


@app.post("/transcribe")
def transcribe(file: UploadFile = File(...), language: str = "None"):
    try:
        # 1. Convert audio using imported helper
        wav_buffer = convert_to_wav(file)

        # 2. Save debug copy using imported helper
        safe_filename = sanitize_filename(file.filename or "audio")
        debug_filename = f"converted_{safe_filename}.wav"
        debug_filepath = os.path.join(DEBUG_DIR, debug_filename)

        with open(debug_filepath, "wb") as debug_file:
            debug_file.write(wav_buffer.getvalue())

        logger.info("Saved converted audio to %s", debug_filepath)

        # 3. Whisper parameters
        whisper_form_data = {
            "language": language if language and language != "None" else "auto",
            "beam_size": "5",
            "best_of": "5",
            # Structural safety nets for large-v3 stability
            "condition_on_previous_text": "false",
            "compression_ratio_threshold": "2.4",
            "logprob_threshold": "-1.0",
            "no_speech_threshold": "0.6",
        }

        # 4. Send to Whisper container
        wav_buffer.seek(0)
        response = requests.post(
            WHISPER_URL,
            files={"file": (debug_filename, wav_buffer, "audio/wav")},
            data=whisper_form_data,
            timeout=REQUEST_TIMEOUT,
        )

        if response.status_code != 200:
            logger.error("Whisper error %s: %s", response.status_code, response.text)
            raise HTTPException(
                status_code=response.status_code,
                detail=f"Whisper container error: {response.text}",
            )

        try:
            response_json = response.json()
        except Exception:
            logger.error("Whisper returned invalid JSON: %s", response.text)
            raise HTTPException(
                status_code=502, detail="Whisper returned invalid JSON response."
            )

        transcript = response_json.get("text", "").strip()
        transcript = transcript.replace("\n", "")
        if not transcript:
            logger.warning("Whisper returned empty transcript.")

        logger.info("Transcription completed successfully.")
        return {"transcript": transcript}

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
