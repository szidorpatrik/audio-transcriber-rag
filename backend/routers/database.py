"""
Database API endpoints for CRUD operations on all tables.
Demonstrates usage of async db_service functions.
"""

from datetime import datetime
from fastapi import APIRouter, HTTPException, Query
from typing import List, Optional, Dict, Any
from services import db_service
from models import (
    TranscriptResponse,
    TranscriptListItemResponse,
    TranscriptChunkResponse,
    CreateTranscriptRequest,
    UpdateTranscriptRequest,
    CreateChunkRequest,
    UpdateChunkRequest,
    CreateSummaryRequest,
    UpdateSummaryRequest,
    CreateBulletpointRequest,
    UpdateBulletpointRequest,
    SummaryDetailResponse,
    BulletPointResponse,
    SearchResultsResponse,
    DatabaseStatisticsResponse,
    DeleteResponse,
    SuccessResponse,
    ErrorResponse,
)

router = APIRouter(prefix="", tags=["database"])


# ============================================================================
# TRANSCRIPTS ENDPOINTS
# ============================================================================


@router.post("/transcripts", response_model=TranscriptResponse)
async def create_transcript(request: CreateTranscriptRequest):
    """Create a new transcript"""
    try:
        result = await db_service.insert_transcript(request.title, request.filename, request.raw_text, request.language)
        if not result:
            raise HTTPException(status_code=500, detail="Failed to create transcript")
        print(f"Created transcript with ID: {result}")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/transcripts", response_model=List[TranscriptListItemResponse])
async def list_transcripts():
    """Get all transcripts"""
    try:
        results = await db_service.select_all_transcripts()
        return results
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/transcripts/{transcript_id}", response_model=TranscriptResponse)
async def get_transcript(transcript_id: str):
    """Get a specific transcript by ID"""
    try:
        result = await db_service.select_transcript_by_id(transcript_id)
        if not result:
            raise HTTPException(status_code=404, detail="Transcript not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/transcripts/search/filename", response_model=List[TranscriptListItemResponse])
async def search_transcripts(q: str = Query(..., min_length=1)):
    """Search transcripts by filename"""
    try:
        results = await db_service.select_transcript_by_filename(q)
        return results
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.put("/transcripts/{transcript_id}", response_model=TranscriptResponse)
async def update_transcript(
    transcript_id: str, request: UpdateTranscriptRequest
):
    """Update a transcript"""
    try:
        result = await db_service.update_transcript(
            transcript_id, request.cleaned_text, request.language
        )
        if not result:
            raise HTTPException(status_code=404, detail="Transcript not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.delete("/transcripts/{transcript_id}", response_model=DeleteResponse)
async def delete_transcript(transcript_id: str, hard_delete: bool = False):
    """Delete a transcript (soft or hard delete)"""
    try:
        if hard_delete:
            await db_service.hard_delete_transcript(transcript_id)
            return DeleteResponse(message="Transcript permanently deleted", deleted_at=None)
        else:
            result = await db_service.soft_delete_transcript(transcript_id)
            if not result:
                raise HTTPException(status_code=404, detail="Transcript not found")
            return DeleteResponse(message="Transcript deleted", deleted_at=result.get("deleted_at"))
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


# ============================================================================
# CHUNKS ENDPOINTS
# ============================================================================


@router.post("/transcripts/{transcript_id}/chunks", response_model=TranscriptChunkResponse)
async def create_chunk(
    transcript_id: str,
    request: CreateChunkRequest,
):
    """Create a new chunk for a transcript"""
    try:
        result = await db_service.insert_chunk(
            transcript_id, request.chunk_index, request.content, request.token_estimate, request.metadata
        )
        if not result:
            raise HTTPException(status_code=500, detail="Failed to create chunk")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/transcripts/{transcript_id}/chunks", response_model=List[TranscriptChunkResponse])
async def list_chunks(transcript_id: str):
    """Get all chunks for a transcript"""
    try:
        results = await db_service.select_all_chunks(transcript_id)
        return results
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/chunks/{chunk_id}", response_model=TranscriptChunkResponse)
async def get_chunk(chunk_id: str):
    """Get a specific chunk"""
    try:
        result = await db_service.select_chunk_by_id(chunk_id)
        if not result:
            raise HTTPException(status_code=404, detail="Chunk not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.put("/chunks/{chunk_id}", response_model=TranscriptChunkResponse)
async def update_chunk(
    chunk_id: str,
    request: UpdateChunkRequest,
):
    """Update a chunk"""
    try:
        result = await db_service.update_chunk(
            chunk_id, request.content, request.token_estimate, request.metadata
        )
        if not result:
            raise HTTPException(status_code=404, detail="Chunk not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.delete("/chunks/{chunk_id}", response_model=DeleteResponse)
async def delete_chunk(chunk_id: str):
    """Soft delete a chunk"""
    try:
        existing = await db_service.select_chunk_by_id(chunk_id)
        if not existing:
            raise HTTPException(status_code=404, detail="Chunk not found")
        return DeleteResponse(message="Chunk deleted", deleted_at=datetime.now())
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


# ============================================================================
# SUMMARIES ENDPOINTS
# ============================================================================


@router.post("/summaries", response_model=SummaryDetailResponse)
async def create_summary(request: CreateSummaryRequest):
    """Create a new summary"""
    try:
        result = await db_service.insert_summary(request.transcript_id, request.summary_text)
        if not result:
            raise HTTPException(status_code=500, detail="Failed to create summary")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/summaries", response_model=List[SummaryDetailResponse])
async def list_summaries():
    """Get all summaries"""
    try:
        results = await db_service.select_all_summaries()
        return results
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/summaries/{summary_id}", response_model=SummaryDetailResponse)
async def get_summary(summary_id: str):
    """Get a specific summary"""
    try:
        result = await db_service.select_summary_by_id(summary_id)
        if not result:
            raise HTTPException(status_code=404, detail="Summary not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get(
    "/transcripts/{transcript_id}/summary", response_model=SummaryDetailResponse
)
async def get_transcript_summary(transcript_id: str):
    """Get summary for a transcript"""
    try:
        result = await db_service.select_summary_by_transcript(transcript_id)
        if not result:
            raise HTTPException(status_code=404, detail="Summary not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.put("/summaries/{summary_id}", response_model=SummaryDetailResponse)
async def update_summary(summary_id: str, request: UpdateSummaryRequest):
    """Update a summary"""
    try:
        result = await db_service.update_summary(summary_id, request.summary_text)
        if not result:
            raise HTTPException(status_code=404, detail="Summary not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.delete("/summaries/{summary_id}", response_model=DeleteResponse)
async def delete_summary(summary_id: str):
    """Soft delete a summary"""
    try:
        result = await db_service.soft_delete_summary(summary_id)
        if not result:
            raise HTTPException(status_code=404, detail="Summary not found")
        return DeleteResponse(message="Summary deleted", deleted_at=result.get("deleted_at"))
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


# ============================================================================
# BULLETPOINTS ENDPOINTS
# ============================================================================


@router.post("/summaries/{summary_id}/bulletpoints", response_model=BulletPointResponse)
async def create_bulletpoint(summary_id: str, request: CreateBulletpointRequest):
    """Create a new bulletpoint"""
    try:
        result = await db_service.insert_bulletpoint(summary_id, request.title, request.details)
        if not result:
            raise HTTPException(status_code=500, detail="Failed to create bulletpoint")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get(
    "/summaries/{summary_id}/bulletpoints", response_model=List[BulletPointResponse]
)
async def list_bulletpoints(summary_id: str):
    """Get all bulletpoints for a summary"""
    try:
        results = await db_service.select_all_bulletpoints(summary_id)
        return results
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/bulletpoints/{bulletpoint_id}", response_model=BulletPointResponse)
async def get_bulletpoint(bulletpoint_id: str):
    """Get a specific bulletpoint"""
    try:
        result = await db_service.select_bulletpoint_by_id(bulletpoint_id)
        if not result:
            raise HTTPException(status_code=404, detail="Bulletpoint not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.put("/bulletpoints/{bulletpoint_id}", response_model=BulletPointResponse)
async def update_bulletpoint(bulletpoint_id: str, request: UpdateBulletpointRequest):
    """Update a bulletpoint"""
    try:
        result = await db_service.update_bulletpoint(bulletpoint_id, request.title, request.details)
        if not result:
            raise HTTPException(status_code=404, detail="Bulletpoint not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.delete("/bulletpoints/{bulletpoint_id}", response_model=DeleteResponse)
async def delete_bulletpoint(bulletpoint_id: str):
    """Soft delete a bulletpoint"""
    try:
        result = await db_service.soft_delete_bulletpoint(bulletpoint_id)
        if not result:
            raise HTTPException(status_code=404, detail="Bulletpoint not found")
        return DeleteResponse(message="Bulletpoint deleted", deleted_at=result.get("deleted_at"))
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


# ============================================================================
# ADVANCED ENDPOINTS
# ============================================================================


@router.get("/transcripts/{transcript_id}/full", response_model=TranscriptResponse)
async def get_transcript_full(transcript_id: str):
    """Get transcript with all related data (chunks, summary, bulletpoints)"""
    try:
        result = await db_service.get_transcript_with_all_data(transcript_id)
        if not result:
            raise HTTPException(status_code=404, detail="Transcript not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/summaries/{summary_id}/full", response_model=SummaryDetailResponse)
async def get_summary_full(summary_id: str):
    """Get summary with all bulletpoints"""
    try:
        result = await db_service.get_summary_with_bulletpoints(summary_id)
        if not result:
            raise HTTPException(status_code=404, detail="Summary not found")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/search", response_model=SearchResultsResponse)
async def search_database(q: str = Query(..., min_length=1)):
    """Full-text search across all tables"""
    try:
        results = await db_service.search_full_text(q)
        return SearchResultsResponse(total=len(results), results=results)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/statistics", response_model=DatabaseStatisticsResponse)
async def get_database_statistics():
    """Get database statistics"""
    try:
        result = await db_service.get_statistics()
        if not result:
            raise HTTPException(status_code=500, detail="Failed to get statistics")
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))
