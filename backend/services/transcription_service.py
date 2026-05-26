import asyncio
import glob
import os
import re
import shutil
import uuid
import logging
import httpx
from fastapi import HTTPException, UploadFile
from config import settings
from core.http_client import async_post_with_retry
from helpers import (
    sanitize_filename,
    convert_to_wav,
    get_whisper_config,
    get_segment_command,
    get_dynamic_split_times,
)
from models import TranscriptionResponse
from services.llm_service import cleanup_transcript

logger = logging.getLogger(__name__)

WHISPER_URL = settings.WHISPER_URL
DEBUG_DIR = "/app/debug_audio"

os.makedirs(DEBUG_DIR, exist_ok=True)


async def transcribe_audio(file: UploadFile, language: str) -> TranscriptionResponse:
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
                # Append context to existing prompt to preserve language hint
                current_form_data["prompt"] = (
                    f"{whisper_form_data['prompt']} Context: {short_context}"
                )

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
                    detail=(
                        f"Whisper container failed during processing at chunk {index}."
                    ),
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

        logger.info(
            "Transcription process completed successfully. Merged %d segments.",
            total_chunks,
        )

        response = TranscriptionResponse(
            filename=safe_filename,
            transcript_raw=final_transcript,
            transcript_cleaned=cleaned,
        )
        return response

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
