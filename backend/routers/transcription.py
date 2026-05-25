from fastapi import APIRouter, File, Form, UploadFile
from models import TranscriptionResponse
from services.transcription_service import transcribe_audio

router = APIRouter()


@router.post("/transcribe", response_model=TranscriptionResponse)
async def transcribe(file: UploadFile = File(...), language: str = Form("auto")):
    return await transcribe_audio(file, language)
