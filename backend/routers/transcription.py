from fastapi import APIRouter, File, Form, UploadFile, HTTPException
from models import AcceptedResponse, TranscriptStatus
from services import db_service
from services.transcription_queue import get_queue, TranscriptionJob
import uuid
import os
import tempfile
import logging

logger = logging.getLogger(__name__)
router = APIRouter()


@router.post("/transcribe", response_model=AcceptedResponse, status_code=202)
async def transcribe(file: UploadFile = File(...), language: str = Form("auto")):
    """
    Accept audio file for transcription.
    Returns 202 with transcript ID, processes asynchronously in background.
    """
    try:
        if not file.filename:
            raise HTTPException(status_code=400, detail="Filename required")

        # Create pending transcript in DB
        title = os.path.splitext(file.filename)[0]
        transcript = await db_service.insert_transcript_pending(
            title=title, filename=file.filename, language=language
        )

        if not transcript:
            raise HTTPException(status_code=500, detail="Failed to create transcript record")

        transcript_id = transcript["id"]

        # Save file to temp location
        temp_dir = tempfile.gettempdir()
        file_id = str(uuid.uuid7())
        file_path = os.path.join(temp_dir, f"transcribe_{file_id}_{file.filename}")

        try:
            content = await file.read()
            with open(file_path, "wb") as f:
                f.write(content)
        except Exception as e:
            logger.error("Failed to save temp file: %s", str(e))
            await db_service.update_transcript_failed(
                transcript_id, f"Failed to save file: {str(e)}"
            )
            raise HTTPException(status_code=500, detail="Failed to save uploaded file")

        # Queue transcription job
        queue = await get_queue()
        job = TranscriptionJob(
            transcript_id=transcript_id,
            file_path=file_path,
            language=language,
            title=title,
            filename=file.filename,
        )
        await queue.enqueue(job)

        logger.info("Queued transcription job: %s", transcript_id)

        return AcceptedResponse(
            id=transcript_id,
            status=TranscriptStatus.PENDING,
            message=f"Transcription queued for processing. Job ID: {transcript_id}",
        )

    except HTTPException:
        raise
    except Exception as e:
        logger.exception("Unexpected error in transcribe endpoint")
        raise HTTPException(status_code=500, detail=f"Internal server error: {str(e)}")

