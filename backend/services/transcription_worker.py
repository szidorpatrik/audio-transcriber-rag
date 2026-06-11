"""
Background worker for processing transcription jobs.
Processes queue and updates DB with results.
"""

import asyncio
import logging
import os
import tempfile
from typing import Optional
from services.transcription_queue import get_queue, TranscriptionJob
from services import db_service
from services.transcription_service import transcribe_audio
from fastapi import UploadFile
from starlette.datastructures import FormData
import io

logger = logging.getLogger(__name__)


class FileWrapper:
    """Wrapper to mimic UploadFile for file path reading"""
    def __init__(self, file_path: str, filename: str):
        self.file_path = file_path
        self.filename = filename
        self._file = None

    async def read(self) -> bytes:
        """Read entire file"""
        def _read():
            with open(self.file_path, "rb") as f:
                return f.read()
        return await asyncio.to_thread(_read)


async def process_transcription_job(job: TranscriptionJob) -> bool:
    """
    Process a single transcription job.
    Returns True if successful, False if failed.
    """
    try:
        logger.info("Starting transcription for job: %s", job.transcript_id)

        # Update status to PROCESSING
        await db_service.update_transcript_status(job.transcript_id, "PROCESSING")

        # Create a wrapper that mimics UploadFile
        file_wrapper = FileWrapper(job.file_path, job.filename)

        # Transcribe
        result = await transcribe_audio(file_wrapper, job.language)

        # Update DB with results
        await db_service.update_transcript_completed(
            job.transcript_id, result.transcript_raw, result.transcript_cleaned
        )

        logger.info("Completed transcription for job: %s", job.transcript_id)
        return True

    except Exception as e:
        logger.error(
            "Failed to transcribe job %s: %s", job.transcript_id, str(e), exc_info=True
        )
        error_msg = f"Transcription failed: {str(e)}"
        await db_service.update_transcript_failed(job.transcript_id, error_msg)
        return False

    finally:
        # Clean up temp file
        if os.path.exists(job.file_path):
            try:
                os.remove(job.file_path)
                logger.debug("Cleaned up temp file: %s", job.file_path)
            except Exception as e:
                logger.warning("Failed to clean up temp file %s: %s", job.file_path, e)


async def transcription_worker() -> None:
    """
    Main worker loop. Continuously processes transcription jobs from queue.
    """
    queue = await get_queue()
    logger.info("Transcription worker started")

    while True:
        try:
            job: Optional[TranscriptionJob] = await queue.dequeue()

            if job is None:
                # No job available, sleep briefly
                await asyncio.sleep(1)
                continue

            try:
                await process_transcription_job(job)
            finally:
                queue.mark_done(job.transcript_id)

        except Exception as e:
            logger.error("Unexpected error in worker loop: %s", str(e), exc_info=True)
            await asyncio.sleep(2)

