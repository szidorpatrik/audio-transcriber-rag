import asyncio
import os
import glob
import shutil
import uuid
import io
import re
import logging
import subprocess
from fastapi import FastAPI, File, UploadFile, HTTPException, Form
from requests.adapters import HTTPAdapter
from urllib3.util import Retry

# Using a Session instead of raw requests modules
import requests

# Backend module imports
from models import AskRequest, SummarizeRequest
from helpers import (
    sanitize_filename,
    convert_to_wav,
    get_whisper_config,
    get_segment_command,
    clean_llm_transcript,
)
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
async def transcribe(file: UploadFile = File(...), language: str = Form("None")):
    # Create a completely unique tracking directory for this request's chunks
    request_id = str(uuid.uuid7())
    chunk_dir = os.path.join(DEBUG_DIR, f"chunks_{request_id}")
    os.makedirs(chunk_dir, exist_ok=True)

    try:
        # 1. Convert raw audio
        wav_buffer = await convert_to_wav(file)

        # 2. Save the copy to disk
        safe_filename = sanitize_filename(file.filename or "audio")
        truncated_name = safe_filename.split(".")[:-1]
        base_name = "_".join(truncated_name)
        master_filepath = os.path.join(DEBUG_DIR, f"{base_name}_master.wav")

        with open(master_filepath, "wb") as debug_file:
            debug_file.write(wav_buffer.getvalue())

        logger.info("Saved master converted audio to %s", master_filepath)

        # 3. Slice the master audio into 30-second chunks
        chunk_pattern = os.path.join(chunk_dir, "chunk_%04d.wav")
        segment_command = get_segment_command(master_filepath, chunk_pattern)

        slice_process = await asyncio.create_subprocess_exec(
            *segment_command,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE
        )
        _, stderr_data = await slice_process.communicate()

        if slice_process.returncode != 0:
            error_msg = stderr_data.decode("utf-8", errors="ignore")
            logger.error("FFmpeg chunk division failed: %s", error_msg)
            raise HTTPException(
                status_code=500, detail=f"Failed to segment audio track: {error_msg}"
            )

        # 4. Gather and chronologically sort all generated chunk paths
        chunk_files = sorted(glob.glob(os.path.join(chunk_dir, "chunk_*.wav")))
        total_chunks = len(chunk_files)
        logger.info("Audio track split into %d chronological segments.", total_chunks)

        # 5. Fetch Whisper configurations
        whisper_form_data = get_whisper_config(language)

        # 6. Sequentially process chunks through the Whisper container
        full_transcript_segments = []
        previous_text = ""

        for index, chunk_path in enumerate(chunk_files):
            logger.info(
                "Processing segment %d/%d: %s",
                index + 1,
                total_chunks,
                os.path.basename(chunk_path),
            )

            # Clean copy of form data for this request
            current_form_data = whisper_form_data.copy()

            if previous_text:
                cleaned_prompt = clean_llm_transcript(previous_text)
                short_context = " ".join(cleaned_prompt.split()[-15:])
                current_form_data["prompt"] = short_context
            else:
                current_form_data["prompt"] = (
                    f"The primary language is {whisper_form_data['language']}."
                )

            with open(chunk_path, "rb") as cf:
                chunk_bytes = cf.read()

            chunk_buffer = io.BytesIO(chunk_bytes)

            response = http_client.post(
                WHISPER_URL,
                files={
                    "file": (os.path.basename(chunk_path), chunk_buffer, "audio/wav")
                },
                data=current_form_data,
                timeout=REQUEST_TIMEOUT,
            )

            if response.status_code != 200:
                logger.error("Whisper error at segment %d: %s", index, response.text)
                raise HTTPException(
                    status_code=response.status_code,
                    detail=f"Whisper container failed during processing at chunk {index}.",
                )

            try:
                response_json = response.json()
            except Exception:
                logger.error(
                    "Whisper returned invalid JSON at segment %d: %s",
                    index,
                    response.text,
                )
                raise HTTPException(
                    status_code=502,
                    detail=f"Whisper returned invalid JSON payload at chunk {index}.",
                )

            text_segment = response_json.get("text", "").strip()
            if text_segment:
                full_transcript_segments.append(text_segment)
                previous_text = text_segment

        # 7. Merge responses into a single formatted string
        final_transcript = " ".join(full_transcript_segments).strip()
        final_transcript = final_transcript.replace("\n", "")
        final_transcript = re.sub(r"\s+", " ", final_transcript).strip()

        logger.info(
            "Transcription process completed successfully. Merged %d segments.",
            total_chunks,
        )
        return {"transcript": final_transcript}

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
    finally:
        # Remove all chunk files and the master file
        if os.path.exists(chunk_dir):
            shutil.rmtree(chunk_dir)
            logger.info(
                "Cleaned up temporary workspace segments for request %s", request_id
            )
