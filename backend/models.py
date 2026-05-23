from fastapi import File, UploadFile
from pydantic import BaseModel


class SummarizeRequest(BaseModel):
    audio_text: str


class AskRequest(BaseModel):
    question: str
    audio_text: str
