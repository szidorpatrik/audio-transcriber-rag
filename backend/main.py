import asyncio
import json
import os
import glob
import shutil
import uuid
import io
import re
import logging
import httpx
import contextlib
from fastapi import FastAPI, File, UploadFile, HTTPException, Form
from pydantic_core import ValidationError
from config import settings

# Backend module imports
from db import run_migrations
from models import AskRequest, SummarizeRequest, SummaryResponse
from helpers import (
    sanitize_filename,
    convert_to_wav,
    get_whisper_config,
    get_segment_command,
    clean_llm_transcript,
    get_dynamic_split_times,
)
from prompts import ASK_SYSTEM_PROMPT, SUMMARIZE_SYSTEM_PROMPT, CLEANUP_PROMPT

# ============================================================================
# CONFIG
# ============================================================================
WHISPER_URL = settings.WHISPER_URL
LLM_URL = settings.LLM_URL
DEBUG_DIR = "/app/debug_audio"
REQUEST_TIMEOUT = httpx.Timeout(300.0, connect=10.0)

os.makedirs(DEBUG_DIR, exist_ok=True)

# ============================================================================
# LOGGING & ASYNC CLIENT SETUP
# ============================================================================
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
)

logger = logging.getLogger(__name__)
async_client: httpx.AsyncClient


@contextlib.asynccontextmanager
async def lifespan(app: FastAPI):
    logger.info("Starting up application...")
    try:
        run_migrations()
        logger.info("Database migrations completed successfully.")
    except Exception as e:
        logger.error(f"Migration failed: {e}", exc_info=True)

    global async_client
    limits = httpx.Limits(max_keepalive_connections=10, max_connections=20)
    async_client = httpx.AsyncClient(limits=limits, timeout=REQUEST_TIMEOUT)

    yield

    logger.info("Shutting down application...")
    await async_client.aclose()
    logger.info("Async HTTP client successfully closed.")


app = FastAPI(lifespan=lifespan)


# ============================================================================
# ASYNC RETRY HELPER
# ============================================================================
async def async_post_with_retry(url: str, **kwargs) -> httpx.Response:
    """
    Aszinkron HTTP POST wrapper, amely automatikusan újrapróbálkozik
    502, 503 és 504-es hibák esetén exponenciális várakozással (1s, 2s, 4s).
    """
    backoff = 1
    max_retries = 3

    for attempt in range(max_retries + 1):
        try:
            response = await async_client.post(url, **kwargs)

            if response.status_code in [502, 503, 504] and attempt < max_retries:
                logger.warning(
                    "Transient error %s from %s. Retrying in %ds... (Attempt %d/%d)",
                    response.status_code,
                    url,
                    backoff,
                    attempt + 1,
                    max_retries,
                )
                await asyncio.sleep(backoff)
                backoff *= 2
                continue

            response.raise_for_status()
            return response

        except (httpx.HTTPStatusError, httpx.RequestError) as e:
            if attempt == max_retries:
                raise
            logger.warning(
                "Network issue connecting to %s. Retrying in %ds... Error: %s",
                url,
                backoff,
                str(e),
            )
            await asyncio.sleep(backoff)
            backoff *= 2

    raise httpx.RequestError("Max retries exceeded without receiving a response.")


# ============================================================================
# ENDPOINTS
# ============================================================================


@app.post("/ask")
async def ask(request: AskRequest):
    audio_text = request.audio_text
    question = request.question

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
        response = await async_post_with_retry(LLM_URL, json=payload)
        return response.json()
    except (httpx.HTTPStatusError, httpx.RequestError) as e:
        logger.exception("LLM communication failed permanently after retries")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error: {str(e)}"
        )


@app.post("/summarize", response_model=SummaryResponse)
async def summarize(request: SummarizeRequest):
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

    raw_json = None
    content_str = None

    try:
        llm_response = await async_post_with_retry(LLM_URL, json=payload)

        # Extract the actual content from OpenAI-style response
        if isinstance(llm_response, dict) and "choices" in llm_response:
            content_str = llm_response["choices"][0]["message"]["content"]
        else:
            content_str = (
                llm_response.json()["choices"][0]["message"]["content"]
                if hasattr(llm_response, "json")
                else str(llm_response)
            )

        # Clean possible markdown/code fences
        content_str = content_str.strip()
        if content_str.startswith("```json"):
            content_str = content_str.split("```json")[1]
        if content_str.endswith("```"):
            content_str = content_str.rsplit("```", 1)[0]

        # Parse the JSON string
        raw_json = json.loads(content_str)

        # Validate with Pydantic
        validated = SummaryResponse.model_validate(raw_json)

        return validated

    except json.JSONDecodeError as e:
        logger.error(f"Failed to parse JSON from LLM: {e}")
        if raw_json or "content_str" in locals():
            logger.error(
                f"Raw content was: {content_str if 'content_str' in locals() else raw_json}"
            )
        raise HTTPException(status_code=502, detail="LLM returned invalid JSON format.")

    except ValidationError as e:
        logger.error(f"LLM returned invalid structure: {e}")
        if raw_json:
            logger.error(f"Raw parsed JSON: {raw_json}")
        raise HTTPException(
            status_code=502,
            detail="LLM returned malformed summary structure. Please try again.",
        )
    except Exception as e:
        logger.exception("Unexpected error during summarization")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")


# ============================================================================
# PERSISTENT DB RESOURCES (/summaries)
# ============================================================================


@app.post("/summaries")
async def create_and_save_summary(request: SummarizeRequest):
    return {"message": "Summary successfully created and stored in database."}


@app.get("/summaries")
async def get_all_summaries():
    return []


@app.get("/summaries/{summary_id}")
async def get_summary(summary_id: int):
    return {"summary_id": summary_id}


@app.put("/summaries/{summary_id}")
async def update_summary(summary_id: int, request: SummarizeRequest):
    return {"message": f"Summary {summary_id} updated successfully."}


# ============================================================================
# AUDIO PROCESSING
# ============================================================================


@app.post("/transcribe")
async def transcribe(file: UploadFile = File(...), language: str = Form("None")):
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

        def save_master():
            with open(master_filepath, "wb") as debug_file:
                debug_file.write(wav_buffer.getvalue())

        await asyncio.to_thread(save_master)
        logger.info("Saved master converted audio to %s", master_filepath)

        # 3. Slice the master audio into 30-second chunks
        chunk_pattern = os.path.join(chunk_dir, "chunk_%04d.wav")
        split_times = await get_dynamic_split_times(
            master_filepath, target_chunk_size=30.0
        )

        if split_times:
            logger.info("Dynamic silence split points found: %s", split_times)
            segment_command = get_segment_command(
                master_filepath, chunk_pattern, split_times
            )
        else:
            logger.warning(
                "No clear silence detected. Falling back to rigid 30s chunks."
            )
            segment_command = get_segment_command(master_filepath, chunk_pattern, "30")

        slice_process = await asyncio.create_subprocess_exec(
            *segment_command,
            stdout=asyncio.subprocess.PIPE,
            stderr=asyncio.subprocess.PIPE,
        )
        _, stderr_data = await slice_process.communicate()

        if slice_process.returncode != 0:
            error_msg = stderr_data.decode("utf-8", errors="ignore")
            logger.error("FFmpeg chunk division failed: %s", error_msg)
            raise HTTPException(
                status_code=500, detail=f"Failed to segment audio track: {error_msg}"
            )

        # 4. Gather and chronologically sort all generated chunk paths
        chunk_files = await asyncio.to_thread(
            lambda: sorted(glob.glob(os.path.join(chunk_dir, "chunk_*.wav")))
        )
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

            current_form_data = whisper_form_data.copy()

            if previous_text:
                # Take last ~80-100 words
                words = previous_text.split()
                short_context = " ".join(words[-80:])
                current_form_data["prompt"] = short_context

            def read_chunk():
                with open(chunk_path, "rb") as cf:
                    return cf.read()

            chunk_bytes = await asyncio.to_thread(read_chunk)

            files = {"file": (os.path.basename(chunk_path), chunk_bytes, "audio/wav")}
            response = await async_post_with_retry(
                WHISPER_URL, files=files, data=current_form_data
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

        cleaned = await cleanup_transcript(final_transcript)

        if not cleaned:
            logger.warning("Transcript cleanup resulted in empty text.")
            raise HTTPException(
                status_code=500, detail="Transcript cleanup failed to produce output."
            )

        chunks = cleaned.split("\n\n")
        chunks_count = len(chunks)

        logger.info(
            "Transcription process completed successfully. Merged %d segments.",
            total_chunks,
        )
        return {"transcript_raw": final_transcript, "transcript_cleaned": cleaned}

    except HTTPException:
        raise
    except httpx.TimeoutException:
        logger.exception("Whisper request timed out completely")
        raise HTTPException(status_code=504, detail="Whisper transcription timed out.")
    except (httpx.HTTPStatusError, httpx.RequestError) as e:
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
            await asyncio.to_thread(lambda: shutil.rmtree(chunk_dir))
            logger.info(
                "Cleaned up temporary workspace segments for request %s", request_id
            )


async def cleanup_transcript(raw_transcript: str) -> str:
    payload = {
        "messages": [
            {"role": "system", "content": CLEANUP_PROMPT},
            {"role": "user", "content": f"Raw Transcript:\n{raw_transcript}"},
        ]
    }

    try:
        response = await async_post_with_retry(LLM_URL, json=payload)
        return response.json()["choices"][0]["message"]["content"].strip()
    except (httpx.HTTPStatusError, httpx.RequestError) as e:
        logger.exception("LLM communication failed during transcript cleanup")
        raise HTTPException(
            status_code=502, detail=f"LLM communication error during cleanup: {str(e)}"
        )
    except Exception as e:
        logger.exception("Unexpected error during transcript cleanup")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")
