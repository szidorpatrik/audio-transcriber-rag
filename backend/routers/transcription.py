from fastapi import APIRouter, File, Form, UploadFile
from services.transcription_service import transcribe_audio

router = APIRouter()


@router.post("/transcribe")
async def transcribe(file: UploadFile = File(...), language: str = Form("None")):
    return await transcribe_audio(file, language)
