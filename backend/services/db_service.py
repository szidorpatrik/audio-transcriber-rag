"""
Database service with async functions for executing SQL queries.
All functions are async and use the connection pool for optimal performance.
"""

import logging
from typing import List, Dict, Any, Optional
from uuid import UUID
from core.db import get_db_pool
from models import CreateTranscriptRequest
from services import queries

logger = logging.getLogger(__name__)


def _convert_uuids_to_str(data: Dict[str, Any]) -> Dict[str, Any]:
    """Convert UUID objects to strings for Pydantic model compatibility"""
    if data is None:
        return None
    return {k: str(v) if isinstance(v, UUID) else v for k, v in data.items()}


def _convert_list_uuids_to_str(data: List[Dict[str, Any]]) -> List[Dict[str, Any]]:
    """Convert UUIDs in a list of dicts to strings"""
    return [_convert_uuids_to_str(row) for row in data]


# ============================================================================
# TRANSCRIPTS SERVICE
# ============================================================================


async def insert_transcript(request: CreateTranscriptRequest) -> Dict[str, Any] | None:
    """Insert a new transcript and return all fields as strings"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        status = getattr(request, 'status', 'PENDING')
        result = await conn.fetchrow(
            queries.TRANSCRIPT_INSERT,
            request.title,
            request.description,
            request.filename,
            request.raw_text,
            request.cleaned_text,
            request.language,
            status,
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_all_transcripts() -> List[Dict[str, Any]]:
    """Get all non-deleted transcripts ordered by creation date"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.TRANSCRIPT_SELECT_ALL)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def select_transcript_by_id(transcript_id: str) -> Optional[Dict[str, Any]]:
    """Get a specific transcript by ID"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.TRANSCRIPT_SELECT_BY_ID, transcript_id)
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_transcript_by_filename(filename_pattern: str) -> List[Dict[str, Any]]:
    """Search transcripts by filename (case-insensitive wildcard)"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(
            queries.TRANSCRIPT_SELECT_BY_FILENAME, f"%{filename_pattern}%"
        )
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def update_transcript(
    transcript_id: str, cleaned_text: Optional[str] = None, language: str = "auto"
) -> Optional[Dict[str, Any]]:
    """Update transcript's cleaned_text and language"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.TRANSCRIPT_UPDATE, transcript_id, cleaned_text, language
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def soft_delete_transcript(transcript_id: str) -> Optional[Dict[str, Any]]:
    """Soft delete a transcript (sets deleted_at timestamp)"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.TRANSCRIPT_SOFT_DELETE, transcript_id)
        return _convert_uuids_to_str(dict(result)) if result else None


async def hard_delete_transcript(transcript_id: str) -> bool:
    """Hard delete a transcript (use with caution)"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        await conn.execute(queries.TRANSCRIPT_HARD_DELETE, transcript_id)
        return True


async def insert_transcript_pending(
    title: str, filename: str, language: str = "auto"
) -> Dict[str, Any] | None:
    """Create a new transcript with PENDING status"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.TRANSCRIPT_INSERT_PENDING, title, filename, language
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def update_transcript_status(
    transcript_id: str, status: str
) -> Optional[Dict[str, Any]]:
    """Update transcript status"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.TRANSCRIPT_UPDATE_STATUS, transcript_id, status
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def update_transcript_completed(
    transcript_id: str, raw_text: str, cleaned_text: str
) -> Optional[Dict[str, Any]]:
    """Mark transcript as completed with transcription results"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.TRANSCRIPT_UPDATE_COMPLETED, transcript_id, raw_text, cleaned_text
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def update_transcript_failed(
    transcript_id: str, error_message: str
) -> Optional[Dict[str, Any]]:
    """Mark transcript as failed with error message"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.TRANSCRIPT_UPDATE_FAILED, transcript_id, error_message
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_pending_transcripts(limit: int = 10) -> List[Dict[str, Any]]:
    """Get pending transcripts for processing"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.TRANSCRIPT_SELECT_PENDING, limit)
        return _convert_list_uuids_to_str([dict(row) for row in results])


# ============================================================================
# TRANSCRIPT_CHUNKS SERVICE
# ============================================================================


async def insert_chunk(
    transcript_id: str,
    chunk_index: int,
    content: str,
    token_estimate: Optional[int] = None,
    metadata: Optional[Dict[str, Any]] = None,
) -> Dict[str, Any] | None:
    """Insert a single transcript chunk"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        import json

        metadata_json = json.dumps(metadata) if metadata else "{}"
        result = await conn.fetchrow(
            queries.CHUNK_INSERT,
            transcript_id,
            chunk_index,
            content,
            token_estimate,
            metadata_json,
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def insert_chunks_bulk(
    transcript_id: str,
    chunks: List[Dict[str, Any]],
) -> List[Dict[str, Any]]:
    """Bulk insert multiple chunks for a transcript"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        import json

        results = []
        for chunk in chunks:
            metadata_json = json.dumps(chunk.get("metadata", {}))
            result = await conn.fetchrow(
                queries.CHUNK_INSERT_BULK,
                transcript_id,
                chunk.get("chunk_index"),
                chunk.get("content"),
                chunk.get("token_estimate"),
                metadata_json,
            )
            if result:
                results.append(_convert_uuids_to_str(dict(result)))
        return results


async def select_all_chunks(transcript_id: str) -> List[Dict[str, Any]]:
    """Get all chunks for a transcript ordered by chunk_index"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.CHUNK_SELECT_ALL, transcript_id)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def select_chunk_by_id(chunk_id: str) -> Optional[Dict[str, Any]]:
    """Get a specific chunk by ID"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.CHUNK_SELECT_BY_ID, chunk_id)
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_chunk_by_index(
    transcript_id: str, chunk_index: int
) -> Optional[Dict[str, Any]]:
    """Get a specific chunk by transcript and chunk_index"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.CHUNK_SELECT_BY_INDEX, transcript_id, chunk_index
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_chunks_by_metadata_speaker(
    transcript_id: str, speaker: str
) -> List[Dict[str, Any]]:
    """Get all chunks for a transcript by speaker"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(
            queries.CHUNK_SELECT_BY_METADATA, transcript_id, speaker
        )
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def update_chunk(
    chunk_id: str,
    content: str,
    token_estimate: Optional[int] = None,
    metadata: Optional[Dict[str, Any]] = None,
) -> Optional[Dict[str, Any]]:
    """Update chunk content, token estimate, and metadata"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        import json

        metadata_json = json.dumps(metadata) if metadata else "{}"
        result = await conn.fetchrow(
            queries.CHUNK_UPDATE, chunk_id, content, token_estimate, metadata_json
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def update_chunk_metadata(
    transcript_id: str, metadata_update: Dict[str, Any]
) -> List[Dict[str, Any]]:
    """Update metadata for all chunks in a transcript"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        import json

        metadata_json = json.dumps(metadata_update)
        results = await conn.fetch(
            queries.CHUNK_UPDATE_METADATA, transcript_id, metadata_json
        )
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def soft_delete_chunks(transcript_id: str) -> List[str]:
    """Soft delete all chunks for a transcript"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.CHUNK_SOFT_DELETE, transcript_id)
        return [row["id"] for row in results]


# ============================================================================
# SUMMARIES SERVICE
# ============================================================================


async def insert_summary(
    transcript_id: str, summary_text: str
) -> Dict[str, Any] | None:
    """Insert a new summary for a transcript"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.SUMMARY_INSERT, transcript_id, summary_text
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_all_summaries() -> List[Dict[str, Any]]:
    """Get all non-deleted summaries ordered by creation date"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.SUMMARY_SELECT_ALL)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def select_summary_by_id(summary_id: str) -> Optional[Dict[str, Any]]:
    """Get a specific summary with transcript filename"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.SUMMARY_SELECT_BY_ID, summary_id)
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_summary_by_transcript(
    transcript_id: str,
) -> Optional[Dict[str, Any]]:
    """Get summary for a specific transcript"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.SUMMARY_SELECT_BY_TRANSCRIPT, transcript_id
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_all_summaries_with_transcripts() -> List[Dict[str, Any]]:
    """Get all summaries with their transcript information"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.SUMMARY_SELECT_WITH_TRANSCRIPT)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def update_summary(
    summary_id: str, summary_text: str
) -> Optional[Dict[str, Any]]:
    """Update a summary's text"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.SUMMARY_UPDATE, summary_id, summary_text)
        return _convert_uuids_to_str(dict(result)) if result else None


async def soft_delete_summary(summary_id: str) -> Optional[Dict[str, Any]]:
    """Soft delete a summary"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.SUMMARY_SOFT_DELETE, summary_id)
        return _convert_uuids_to_str(dict(result)) if result else None


# ============================================================================
# SUMMARY_BULLETPOINTS SERVICE
# ============================================================================


async def insert_bulletpoint(
    summary_id: str, title: str, details: str
) -> Dict[str, Any] | None:
    """Insert a new bulletpoint for a summary"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.BULLETPOINT_INSERT, summary_id, title, details
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def insert_bulletpoints_bulk(
    summary_id: str, bulletpoints: List[Dict[str, str]]
) -> List[Dict[str, Any]]:
    """Bulk insert multiple bulletpoints for a summary"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = []
        for bp in bulletpoints:
            result = await conn.fetchrow(
                queries.BULLETPOINT_INSERT_BULK,
                summary_id,
                bp.get("title"),
                bp.get("details"),
            )
            if result:
                results.append(_convert_uuids_to_str(dict(result)))
        return results


async def select_all_bulletpoints(summary_id: str) -> List[Dict[str, Any]]:
    """Get all bulletpoints for a summary"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.BULLETPOINT_SELECT_ALL, summary_id)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def select_bulletpoint_by_id(bulletpoint_id: str) -> Optional[Dict[str, Any]]:
    """Get a specific bulletpoint by ID"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.BULLETPOINT_SELECT_BY_ID, bulletpoint_id)
        return _convert_uuids_to_str(dict(result)) if result else None


async def select_all_bulletpoints_with_summary() -> List[Dict[str, Any]]:
    """Get all bulletpoints with their summary and transcript information"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        results = await conn.fetch(queries.BULLETPOINT_SELECT_WITH_SUMMARY)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def update_bulletpoint(
    bulletpoint_id: str, title: str, details: str
) -> Optional[Dict[str, Any]]:
    """Update a bulletpoint's title and details"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(
            queries.BULLETPOINT_UPDATE, bulletpoint_id, title, details
        )
        return _convert_uuids_to_str(dict(result)) if result else None


async def soft_delete_bulletpoint(bulletpoint_id: str) -> Optional[Dict[str, Any]]:
    """Soft delete a bulletpoint"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.BULLETPOINT_SOFT_DELETE, bulletpoint_id)
        return _convert_uuids_to_str(dict(result)) if result else None


# ============================================================================
# ADVANCED / COMPOSITE QUERIES
# ============================================================================


async def get_summary_with_bulletpoints(summary_id: str) -> Optional[Dict[str, Any]]:
    """Get a summary with all its bulletpoints"""
    summary = await select_summary_by_id(summary_id)
    if not summary:
        return None

    bulletpoints = await select_all_bulletpoints(summary_id)
    summary["bulletpoints"] = bulletpoints
    return summary


async def get_transcript_with_all_data(transcript_id: str) -> Optional[Dict[str, Any]]:
    """Get transcript with all chunks, summary, and bulletpoints"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.TRANSCRIPT_WITH_ALL_DATA, transcript_id)
        return _convert_uuids_to_str(dict(result)) if result else None


async def search_full_text(search_term: str) -> List[Dict[str, Any]]:
    """Search across transcripts, summaries, and bulletpoints"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        search_pattern = f"%{search_term}%"
        results = await conn.fetch(queries.SEARCH_FULL_TEXT, search_pattern)
        return _convert_list_uuids_to_str([dict(row) for row in results])


async def get_statistics() -> Dict[str, Any] | None:
    """Get database statistics"""
    pool = await get_db_pool()
    async with pool.acquire() as conn:
        result = await conn.fetchrow(queries.STATISTICS)
        return dict(result) if result else None
