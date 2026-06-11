"""
SQL Queries for Audio Transcriber Database
All queries are parameterized for safe execution with asyncpg
"""

# ============================================================================
# TRANSCRIPTS TABLE QUERIES
# ============================================================================

TRANSCRIPT_INSERT = """
INSERT INTO transcripts (title, description, filename, raw_text, cleaned_text, language, status)
VALUES ($1, $2, $3, $4, $5, $6, $7)
RETURNING *;
"""

TRANSCRIPT_INSERT_PENDING = """
INSERT INTO transcripts (title, filename, language, status)
VALUES ($1, $2, $3, 'PENDING'::transcript_status)
RETURNING *;
"""

TRANSCRIPT_UPDATE_STATUS = """
UPDATE transcripts
SET status = $2::transcript_status, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING *;
"""

TRANSCRIPT_UPDATE_COMPLETED = """
UPDATE transcripts
SET status = 'COMPLETED'::transcript_status, raw_text = $2, cleaned_text = $3, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING *;
"""

TRANSCRIPT_UPDATE_FAILED = """
UPDATE transcripts
SET status = 'FAILED'::transcript_status, error_message = $2, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING *;
"""

TRANSCRIPT_SELECT_PENDING = """
SELECT *
FROM transcripts
WHERE status = 'PENDING'::transcript_status AND deleted_at IS NULL
ORDER BY created_at ASC
LIMIT $1;
"""

TRANSCRIPT_SELECT_ALL = """
SELECT *
FROM transcripts
WHERE deleted_at IS NULL
ORDER BY created_at DESC;
"""

TRANSCRIPT_SELECT_BY_ID = """
SELECT *
FROM transcripts
WHERE id = $1 AND deleted_at IS NULL;
"""

TRANSCRIPT_SELECT_BY_FILENAME = """
SELECT *
FROM transcripts
WHERE filename ILIKE $1 AND deleted_at IS NULL
ORDER BY created_at DESC;
"""

TRANSCRIPT_UPDATE = """
UPDATE transcripts
SET cleaned_text = $2, language = $3, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING *;
"""

TRANSCRIPT_SOFT_DELETE = """
UPDATE transcripts
SET deleted_at = CURRENT_TIMESTAMP
WHERE id = $1
RETURNING *;
"""

TRANSCRIPT_HARD_DELETE = """
DELETE FROM transcripts
WHERE id = $1;
"""

# ============================================================================
# TRANSCRIPT_CHUNKS TABLE QUERIES
# ============================================================================

CHUNK_INSERT = """
INSERT INTO transcript_chunks (transcript_id, chunk_index, content, token_estimate, metadata)
VALUES ($1, $2, $3, $4, $5)
RETURNING *;
"""

CHUNK_INSERT_BULK = """
INSERT INTO transcript_chunks (transcript_id, chunk_index, content, token_estimate, metadata)
VALUES ($1, $2, $3, $4, $5)
ON CONFLICT (transcript_id, chunk_index) DO UPDATE
SET content = $3, token_estimate = $4, metadata = $5, deleted_at = NULL
RETURNING *;
"""

CHUNK_SELECT_ALL = """
SELECT *
FROM transcript_chunks
WHERE transcript_id = $1 AND deleted_at IS NULL
ORDER BY chunk_index ASC;
"""

CHUNK_SELECT_BY_ID = """
SELECT *
FROM transcript_chunks
WHERE id = $1 AND deleted_at IS NULL;
"""

CHUNK_SELECT_BY_INDEX = """
SELECT id, content, char_length, token_estimate, metadata
FROM transcript_chunks
WHERE transcript_id = $1 AND chunk_index = $2 AND deleted_at IS NULL;
"""

CHUNK_SELECT_BY_METADATA = """
SELECT id, chunk_index, content, metadata
FROM transcript_chunks
WHERE transcript_id = $1 AND metadata->>'speaker' = $2 AND deleted_at IS NULL
ORDER BY chunk_index;
"""

CHUNK_UPDATE = """
UPDATE transcript_chunks
SET content = $2, token_estimate = $3, metadata = $4, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING *;
"""

CHUNK_UPDATE_METADATA = """
UPDATE transcript_chunks
SET metadata = metadata || $2::jsonb
WHERE transcript_id = $1 AND deleted_at IS NULL
RETURNING *;
"""

CHUNK_SOFT_DELETE = """
UPDATE transcript_chunks
SET deleted_at = CURRENT_TIMESTAMP
WHERE transcript_id = $1
RETURNING *;
"""

# ============================================================================
# SUMMARIES TABLE QUERIES
# ============================================================================

SUMMARY_INSERT = """
INSERT INTO summaries (transcript_id, summary_text)
VALUES ($1, $2)
RETURNING *;
"""

SUMMARY_SELECT_ALL = """
SELECT *
FROM summaries
WHERE deleted_at IS NULL
ORDER BY created_at DESC;
"""

SUMMARY_SELECT_BY_ID = """
SELECT s.id, s.transcript_id, s.summary_text, s.created_at, s.updated_at, s.deleted_at
FROM summaries s
WHERE s.id = $1 AND s.deleted_at IS NULL;
"""

SUMMARY_SELECT_BY_TRANSCRIPT = """
SELECT *
FROM summaries
WHERE transcript_id = $1 AND deleted_at IS NULL;
"""

SUMMARY_SELECT_WITH_TRANSCRIPT = """
SELECT 
  s.id,
  s.transcript_id,
  t.filename,
  t.language,
  s.summary_text,
  s.created_at
FROM summaries s
JOIN transcripts t ON s.transcript_id = t.id
WHERE s.deleted_at IS NULL
ORDER BY s.created_at DESC;
"""

SUMMARY_UPDATE = """
UPDATE summaries
SET summary_text = $2, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING id, transcript_id, summary_text, created_at, updated_at, deleted_at;
"""

SUMMARY_SOFT_DELETE = """
UPDATE summaries
SET deleted_at = CURRENT_TIMESTAMP
WHERE id = $1
RETURNING *;
"""

# ============================================================================
# SUMMARY_BULLETPOINTS TABLE QUERIES
# ============================================================================

BULLETPOINT_INSERT = """
INSERT INTO summary_bulletpoints (summary_id, title, details)
VALUES ($1, $2, $3)
RETURNING id, summary_id, title, details, created_at, updated_at, deleted_at;
"""

BULLETPOINT_INSERT_BULK = """
INSERT INTO summary_bulletpoints (summary_id, title, details)
VALUES ($1, $2, $3)
RETURNING *;
"""

BULLETPOINT_SELECT_ALL = """
SELECT *
FROM summary_bulletpoints
WHERE summary_id = $1 AND deleted_at IS NULL
ORDER BY created_at ASC;
"""

BULLETPOINT_SELECT_BY_ID = """
SELECT *
FROM summary_bulletpoints
WHERE id = $1 AND deleted_at IS NULL;
"""

BULLETPOINT_SELECT_WITH_SUMMARY = """
SELECT 
  bp.id,
  bp.summary_id,
  bp.title,
  bp.details,
  s.transcript_id,
  t.filename,
  bp.created_at
FROM summary_bulletpoints bp
JOIN summaries s ON bp.summary_id = s.id
JOIN transcripts t ON s.transcript_id = t.id
WHERE bp.deleted_at IS NULL
ORDER BY bp.created_at;
"""

BULLETPOINT_UPDATE = """
UPDATE summary_bulletpoints
SET title = $2, details = $3, updated_at = CURRENT_TIMESTAMP
WHERE id = $1 AND deleted_at IS NULL
RETURNING *;
"""

BULLETPOINT_SOFT_DELETE = """
UPDATE summary_bulletpoints
SET deleted_at = CURRENT_TIMESTAMP
WHERE id = $1
RETURNING *;
"""

# ============================================================================
# ADVANCED / COMPOSITE QUERIES
# ============================================================================

SUMMARY_WITH_BULLETPOINTS = """
SELECT 
  s.id as summary_id,
  s.transcript_id,
  t.filename,
  s.summary_text,
  json_agg(json_build_object(
    'id', bp.id,
    'title', bp.title,
    'details', bp.details
  )) as bulletpoints
FROM summaries s
JOIN transcripts t ON s.transcript_id = t.id
LEFT JOIN summary_bulletpoints bp ON s.id = bp.summary_id AND bp.deleted_at IS NULL
WHERE s.deleted_at IS NULL AND t.deleted_at IS NULL
GROUP BY s.id, s.transcript_id, t.filename, s.summary_text
ORDER BY s.created_at DESC;
"""

TRANSCRIPT_WITH_ALL_DATA = """
SELECT 
  t.id,
  t.title,
  t.filename,
  t.language,
  t.created_at,
  json_agg(DISTINCT jsonb_build_object(
    'chunk_id', tc.id,
    'chunk_index', tc.chunk_index,
    'content', tc.content
  )) as chunks,
  json_build_object(
    'summary_id', s.id,
    'summary_text', s.summary_text,
    'bulletpoints', (
      SELECT json_agg(json_build_object(
        'id', bp.id,
        'title', bp.title,
        'details', bp.details
      ))
      FROM summary_bulletpoints bp
      WHERE bp.summary_id = s.id AND bp.deleted_at IS NULL
    )
  ) as summary
FROM transcripts t
LEFT JOIN transcript_chunks tc ON t.id = tc.transcript_id AND tc.deleted_at IS NULL
LEFT JOIN summaries s ON t.id = s.transcript_id AND s.deleted_at IS NULL
WHERE t.deleted_at IS NULL AND t.id = $1
GROUP BY t.id, s.id, s.summary_text;
"""

SEARCH_FULL_TEXT = """
SELECT 
  t.id,
  t.filename,
  'transcript' as result_type,
  t.raw_text as content,
  t.created_at
FROM transcripts t
WHERE t.raw_text ILIKE $1 AND t.deleted_at IS NULL

UNION ALL

SELECT 
  s.transcript_id,
  t.filename,
  'summary' as result_type,
  s.summary_text as content,
  s.created_at
FROM summaries s
JOIN transcripts t ON s.transcript_id = t.id
WHERE s.summary_text ILIKE $1 AND s.deleted_at IS NULL AND t.deleted_at IS NULL

UNION ALL

SELECT 
  t.id,
  t.filename,
  'bulletpoint' as result_type,
  bp.title || ': ' || bp.details as content,
  bp.created_at
FROM summary_bulletpoints bp
JOIN summaries s ON bp.summary_id = s.id
JOIN transcripts t ON s.transcript_id = t.id
WHERE (bp.title ILIKE $1 OR bp.details ILIKE $1)
  AND bp.deleted_at IS NULL AND s.deleted_at IS NULL AND t.deleted_at IS NULL
ORDER BY created_at DESC;
"""

STATISTICS = """
SELECT 
  COUNT(DISTINCT t.id) as total_transcripts,
  COUNT(DISTINCT s.id) as total_summaries,
  COUNT(DISTINCT tc.id) as total_chunks,
  COUNT(DISTINCT bp.id) as total_bulletpoints,
  ROUND(AVG(LENGTH(tc.content))::numeric, 2) as avg_chunk_length,
  ROUND(AVG(tc.token_estimate)::numeric, 2) as avg_tokens_per_chunk,
  COUNT(DISTINCT t.language) as unique_languages
FROM transcripts t
LEFT JOIN transcript_chunks tc ON t.id = tc.transcript_id AND tc.deleted_at IS NULL
LEFT JOIN summaries s ON t.id = s.transcript_id AND s.deleted_at IS NULL
LEFT JOIN summary_bulletpoints bp ON s.id = bp.summary_id AND bp.deleted_at IS NULL
WHERE t.deleted_at IS NULL;
"""
