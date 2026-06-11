from pydantic import BaseModel, Field
from typing import List, Optional, Dict, Any
from datetime import datetime
from enum import Enum


class TranscriptStatus(str, Enum):
    PENDING = "PENDING"
    PROCESSING = "PROCESSING"
    COMPLETED = "COMPLETED"
    FAILED = "FAILED"

# ============================================================================
# LLM SERVICE - REQUEST MODELS
# ============================================================================


class SummarizeRequest(BaseModel):
    audio_text: str = Field(..., description="The transcribed text to summarize")


class AskRequest(BaseModel):
    question: str = Field(..., description="User question")
    audio_text: str = Field(..., description="Context from the transcript")


# ============================================================================
# LLM SERVICE - RESPONSE MODELS
# ============================================================================


class BulletPoint(BaseModel):
    title: str = Field(..., max_length=100)
    details: str = Field(..., max_length=2000)


class SummaryResponse(BaseModel):
    summary_title: str = Field(..., max_length=100)
    summary: str
    bulletpoints: List[BulletPoint]


class AskResponse(BaseModel):
    answer: str
    sources: Optional[List[dict]] = Field(
        default=None, description="Relevant chunks used"
    )


# ============================================================================
# TRANSCRIPTION SERVICE - REQUEST MODELS
# ============================================================================


class TranscriptionRequest(BaseModel):
    file: bytes = Field(..., description="Audio file content")
    language: str = Field(
        default="auto", description="Language code (e.g., 'en', 'es', 'auto')"
    )


# ============================================================================
# TRANSCRIPTION SERVICE - RESPONSE MODELS
# ============================================================================


class TranscriptionResponse(BaseModel):
    filename: str = Field(..., description="Original filename")
    transcript_raw: str = Field(..., description="Raw transcribed text")
    transcript_cleaned: str = Field(..., description="Cleaned transcribed text")


# ============================================================================
# DATABASE SERVICE - REQUEST MODELS
# ============================================================================


class CreateTranscriptRequest(BaseModel):
    title: str = Field(..., description="Title of the transcript")
    description: Optional[str] = Field(None, description="Description")
    filename: str = Field(..., description="Name of the transcript file")
    language: str = Field(default="auto", description="Language code")
    raw_text: str = Field(..., description="Raw transcribed text")
    cleaned_text: Optional[str] = Field(
        None, description="Cleaned/processed transcript text"
    )
    status: TranscriptStatus = Field(default=TranscriptStatus.PENDING, description="Processing status")


class UpdateTranscriptRequest(BaseModel):
    title: str = Field(..., description="Title of the transcript")
    description: Optional[str] = Field(None, description="Description")
    cleaned_text: Optional[str] = Field(
        None, description="Cleaned/processed transcript text"
    )
    language: str = Field(default="auto", description="Language code")


class CreateChunkRequest(BaseModel):
    chunk_index: int = Field(..., description="Index of the chunk")
    content: str = Field(..., description="Content of the chunk")
    token_estimate: Optional[int] = Field(None, description="Estimated token count")
    metadata: Optional[Dict[str, Any]] = Field(
        default_factory=dict, description="Additional metadata"
    )


class UpdateChunkRequest(BaseModel):
    content: str = Field(..., description="Updated chunk content")
    token_estimate: Optional[int] = Field(None, description="Updated token estimate")
    metadata: Optional[Dict[str, Any]] = Field(
        default_factory=dict, description="Updated metadata"
    )


class CreateSummaryRequest(BaseModel):
    transcript_id: str = Field(..., description="ID of the transcript to summarize")
    summary_text: str = Field(..., description="Summary text content")


class UpdateSummaryRequest(BaseModel):
    summary_text: str = Field(..., description="Updated summary text")


class CreateBulletpointRequest(BaseModel):
    title: str = Field(..., max_length=100, description="Bulletpoint title")
    details: str = Field(..., max_length=2000, description="Bulletpoint details")


class UpdateBulletpointRequest(BaseModel):
    title: str = Field(..., max_length=100, description="Updated title")
    details: str = Field(..., max_length=2000, description="Updated details")


# ============================================================================
# DATABASE SERVICE - RESPONSE MODELS
# ============================================================================


class TranscriptResponse(BaseModel):
    id: str = Field(..., description="Unique transcript ID")
    title: str = Field(..., description="Title of the transcript")
    description: Optional[str] = Field(None, description="Description")
    filename: str = Field(..., description="Original filename")
    raw_text: Optional[str] = Field(None, description="Raw transcribed text")
    cleaned_text: Optional[str] = Field(None, description="Cleaned transcribed text")
    language: str = Field(..., description="Language code")
    status: TranscriptStatus = Field(..., description="Current processing status")
    error_message: Optional[str] = Field(None, description="Error message if failed")
    created_at: datetime
    updated_at: datetime
    chunks: Optional[List[TranscriptChunkResponse]] = Field(
        None, description="Associated chunks"
    )
    summary: Optional[SummaryDetailResponse] = Field(
        None, description="Associated summary with bulletpoints"
    )


class TranscriptChunkResponse(BaseModel):
    id: str = Field(..., description="Unique chunk ID")
    transcript_id: str = Field(..., description="ID of parent transcript")
    chunk_index: int = Field(..., description="Index of the chunk")
    content: str = Field(..., description="Chunk content")
    char_length: int = Field(..., description="Character length")
    token_estimate: Optional[int] = Field(None, description="Estimated token count")
    metadata: Dict[str, Any] = Field(
        default_factory=dict, description="Additional metadata"
    )
    created_at: datetime
    updated_at: datetime
    deleted_at: Optional[datetime] = None


class BulletPointResponse(BaseModel):
    id: str = Field(..., description="Unique bulletpoint ID")
    summary_id: str = Field(..., description="ID of parent summary")
    title: str = Field(..., max_length=100)
    details: str = Field(..., max_length=2000)
    created_at: datetime
    updated_at: datetime
    deleted_at: Optional[datetime] = None


class SummaryDetailResponse(BaseModel):
    id: str = Field(..., description="Unique summary ID")
    transcript_id: str = Field(..., description="ID of parent transcript")
    summary_text: str = Field(..., description="Summary content")
    created_at: datetime
    updated_at: datetime
    deleted_at: Optional[datetime] = None
    bulletpoints: Optional[List[BulletPointResponse]] = None


class TranscriptListItemResponse(BaseModel):
    id: str = Field(..., description="Unique transcript ID")
    title: str = Field(..., description="Title of the transcript")
    description: Optional[str] = Field(None, description="Description")
    filename: str = Field(..., description="Original filename")
    language: str = Field(..., description="Language code")
    status: TranscriptStatus = Field(..., description="Current processing status")
    created_at: datetime
    updated_at: datetime


class SearchResultsResponse(BaseModel):
    total: int = Field(..., description="Total number of results")
    results: List[Dict[str, Any]] = Field(..., description="Search results")


class DatabaseStatisticsResponse(BaseModel):
    total_transcripts: int = Field(..., description="Total non-deleted transcripts")
    total_chunks: int = Field(..., description="Total non-deleted chunks")
    total_summaries: int = Field(..., description="Total non-deleted summaries")
    total_bulletpoints: int = Field(..., description="Total non-deleted bulletpoints")
    avg_chunks_per_transcript: float = Field(
        ..., description="Average chunks per transcript"
    )
    avg_bulletpoints_per_summary: float = Field(
        ..., description="Average bulletpoints per summary"
    )


class DeleteResponse(BaseModel):
    message: str = Field(..., description="Status message")
    deleted_at: Optional[datetime] = Field(
        None, description="Timestamp of deletion (soft delete)"
    )


class SuccessResponse(BaseModel):
    message: str = Field(..., description="Success message")


class AcceptedResponse(BaseModel):
    id: str = Field(..., description="Transcript ID")
    status: TranscriptStatus = Field(..., description="Current processing status")
    message: str = Field(..., description="Status message")



# ============================================================================
# ERROR RESPONSE
# ============================================================================


class ErrorResponse(BaseModel):
    code: int = Field(..., description="HTTP status code")
    detail: str = Field(..., description="Error detail message")
