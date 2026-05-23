import os
import logging
from fastapi import FastAPI, File, UploadFile, HTTPException, Form
from requests.adapters import HTTPAdapter
from urllib3.util import Retry

# Using a Session instead of raw requests modules
import requests

# Backend module imports
from models import AskRequest, SummarizeRequest
from helpers import sanitize_filename, convert_to_wav, get_whisper_config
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
# LOGGING & CLIENT SESSION SETUP
# ============================================================================
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
)
logger = logging.getLogger(__name__)

# Configure automated retry strategy
retry_strategy = Retry(
    total=3,
    backoff_factor=1,
    status_forcelist=[502, 503, 504],
    raise_on_status=False,
)
adapter = HTTPAdapter(max_retries=retry_strategy)

# Centralized session that inherits our retry configurations
http_client = requests.Session()
http_client.mount("http://", adapter)
http_client.mount("https://", adapter)

app = FastAPI()

# ============================================================================
# ENDPOINTS
# ============================================================================


@app.post("/ask")
def ask(request: AskRequest):
    audio_text = request.audio_text
    question = request.question

    # TODO: Query db for transcript and bullet points, include in prompt

    payload = {
        "messages": [
            {"role": "system", "content": ASK_SYSTEM_PROMPT},
            {
                "role": "user",
                "content": f"Transcript:\n{audio_text}\n\nQuestion:\n{question}",
            },
        ]
    }

    try:
        response = http_client.post(LLM_URL, json=payload, timeout=REQUEST_TIMEOUT)
        response.raise_for_status()
        return response.json()
    except requests.exceptions.RequestException as e:
        logger.exception("LLM communication failed permanently after retries")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )


@app.post("/summarize")
def summarize(request: SummarizeRequest):
    """
    Stateless endpoint: Generates summary JSON from LLM but does NOT save it.
    """
    audio_text = request.audio_text

    payload = {
        "messages": [
            {"role": "system", "content": SUMMARIZE_SYSTEM_PROMPT},
            {"role": "user", "content": f"Transcript:\n{audio_text}"},
        ]
    }

    try:
        response = http_client.post(LLM_URL, json=payload, timeout=REQUEST_TIMEOUT)
        response.raise_for_status()
        return response.json()
    except requests.exceptions.RequestException as e:
        logger.exception("LLM communication failed permanently after retries")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )
    except Exception as e:
        logger.exception("Unexpected error during summarization")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")


# ============================================================================
# PERSISTENT DB RESOURCES (/summaries)
# ============================================================================


@app.post("/summaries")
def create_and_save_summary(request: SummarizeRequest):
    """
    Stateful endpoint: Requests summary from LLM, saves it to the DB,
    and returns the saved database record.
    """
    # 1. Hit LLM (reusing the /summarize execution logic)
    # 2. Extract payload response
    # 3. TODO: Establish ORM session and run `db.add()` to insert record
    return {"message": "Summary successfully created and stored in database."}


@app.get("/summaries")
def get_all_summaries():
    """
    Fetches all saved summaries from database.
    """
    # TODO: return db.query(Summary).all()
    return []


@app.get("/summaries/{summary_id}")
def get_summary(summary_id: int):
    """
    Fetches a specific summary from the database using its unique tracking ID.
    """
    # TODO: Fetch and return unique item or raise 404
    return {"summary_id": summary_id}


@app.put("/summaries/{summary_id}")
def update_summary(summary_id: int, request: SummarizeRequest):
    """
    Overwrites/updates an existing summary record already saved in the database.
    """
    # TODO: Update properties where ID matches summary_id
    return {"message": f"Summary {summary_id} updated successfully."}


# ============================================================================
# AUDIO PROCESSING
# ============================================================================


@app.post("/transcribe")
def transcribe(file: UploadFile = File(...), language: str = Form("None")):
    try:
        # 1. Convert audio using imported helper
        wav_buffer = convert_to_wav(file)

        # 2. Save debug copy using imported helper
        safe_filename = sanitize_filename(file.filename or "audio")
        truncated_name = safe_filename.split(".")[:-1]
        debug_filename = f"{'_'.join(truncated_name)}.wav"
        debug_filepath = os.path.join(DEBUG_DIR, debug_filename)

        with open(debug_filepath, "wb") as debug_file:
            debug_file.write(wav_buffer.getvalue())

        logger.info("Saved converted audio to %s", debug_filepath)

        # 3. Whisper parameters
        whisper_form_data = get_whisper_config(language)

        # 4. Send to Whisper container using retry client
        wav_buffer.seek(0)
        response = http_client.post(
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
        if not transcript:
            logger.warning("Whisper returned empty transcript.")

        transcript = transcript.replace("\n", "")
        logger.info(f"Transcription completed successfully: {debug_filename}")
        return {"transcript": transcript}

    except HTTPException:
        raise
    except requests.exceptions.Timeout:
        logger.exception("Whisper request timed out completely")
        raise HTTPException(status_code=504, detail="Whisper transcription timed out.")
    except requests.exceptions.RequestException as e:
        logger.exception("Whisper connection failed permanently after retries")
        raise HTTPException(
            status_code=502, detail=f"Failed to connect to Whisper container: {str(e)}"
        )
    except Exception as e:
        logger.exception("Unexpected transcription error")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")
