from pydantic import BaseModel, Field
from typing import List, Optional
from datetime import datetime


# REQUEST MODELS
class SummarizeRequest(BaseModel):
    audio_text: str = Field(..., description="The transcribed text to summarize")


class AskRequest(BaseModel):
    question: str = Field(..., description="User question")
    audio_text: str = Field(..., description="Context from the transcript")


# RESPONSE MODELS
class BulletPoint(BaseModel):
    title: str = Field(..., max_length=100)
    details: str = Field(..., max_length=2000)


class SummaryResponse(BaseModel):
    summary_title: str = Field(..., max_length=100)
    summary: str
    bulletpoints: List[BulletPoint]


class TranscriptChunkResponse(BaseModel):
    chunk_index: int
    content: str
    char_length: int
    metadata: dict = Field(default_factory=dict)


class TranscriptResponse(BaseModel):
    id: int
    filename: str
    raw_text: Optional[str] = None
    cleaned_text: Optional[str] = None
    language: str
    created_at: datetime
    chunks: Optional[List[TranscriptChunkResponse]] = None
    summary: Optional[SummaryResponse] = None


class AskResponse(BaseModel):
    answer: str
    sources: Optional[List[dict]] = Field(
        default=None, description="Relevant chunks used"
    )


# Optional: Error response
class ErrorResponse(BaseModel):
    code: int
    detail: str
