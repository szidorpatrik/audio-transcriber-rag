# Audio Transcriber DB - API Endpoints Documentation

Comprehensive OpenAPI-style documentation for all REST API endpoints.

---

## Base URL
```
http://localhost:8000/api
```

---

## Table of Contents
1. [Transcripts](#transcripts)
2. [Chunks](#chunks)
3. [Summaries](#summaries)
4. [Bulletpoints](#bulletpoints)
5. [Advanced Endpoints](#advanced-endpoints)
6. [Data Models](#data-models)

---

## Transcripts

### POST /transcripts
**Create a new transcript**

#### Request
```json
{
  "filename": "meeting_2025-05-25.wav",
  "raw_text": "Full transcribed text from audio...",
  "language": "en"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| filename | string | ✓ | Name of the transcript file |
| raw_text | string | ✓ | Raw transcribed text |
| language | string | ✗ | Language code (default: "auto") |

#### Response (201 Created)
```json
{
  "id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "filename": "meeting_2025-05-25.wav",
  "raw_text": "Full transcribed text from audio...",
  "cleaned_text": null,
  "language": "en",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "chunks": null,
  "summary": null
}
```

#### Error Responses
- `400 Bad Request` - Invalid input
- `500 Internal Server Error` - Server error

---

### GET /transcripts
**Get all transcripts**

#### Query Parameters
None

#### Response (200 OK)
```json
[
  {
    "id": "019e5f58-4f42-7895-8a13-90fadd130919",
    "filename": "meeting_2025-05-25.wav",
    "language": "en",
    "created_at": "2026-05-25T13:34:43.521683+00:00",
    "updated_at": "2026-05-25T13:34:43.521683+00:00",
    "deleted_at": null
  }
]
```

#### Error Responses
- `500 Internal Server Error` - Server error

---

### GET /transcripts/{transcript_id}
**Get a specific transcript by ID**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | Unique transcript identifier |

#### Response (200 OK)
```json
{
  "id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "filename": "meeting_2025-05-25.wav",
  "raw_text": "Full transcribed text...",
  "cleaned_text": "Cleaned version of text...",
  "language": "en",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "chunks": null,
  "summary": null
}
```

#### Error Responses
- `404 Not Found` - Transcript not found
- `500 Internal Server Error` - Server error

---

### GET /transcripts/search/filename?q={query}
**Search transcripts by filename (case-insensitive wildcard)**

#### Query Parameters
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| q | string | ✓ | Search query (minimum 1 character) |

#### Response (200 OK)
```json
[
  {
    "id": "019e5f58-4f42-7895-8a13-90fadd130919",
    "filename": "meeting_2025-05-25.wav",
    "language": "en",
    "created_at": "2026-05-25T13:34:43.521683+00:00",
    "updated_at": "2026-05-25T13:34:43.521683+00:00",
    "deleted_at": null
  }
]
```

#### Error Responses
- `422 Unprocessable Entity` - Invalid query parameter
- `500 Internal Server Error` - Server error

---

### PUT /transcripts/{transcript_id}
**Update a transcript**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | Unique transcript identifier |

#### Request
```json
{
  "cleaned_text": "Cleaned/processed transcript text",
  "language": "en"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| cleaned_text | string | ✗ | Cleaned/processed transcript text |
| language | string | ✗ | Language code (default: "auto") |

#### Response (200 OK)
```json
{
  "id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "filename": "meeting_2025-05-25.wav",
  "raw_text": "Full transcribed text...",
  "cleaned_text": "Cleaned/processed transcript text",
  "language": "en",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:35:12.120193+00:00",
  "deleted_at": null,
  "chunks": null,
  "summary": null
}
```

#### Error Responses
- `404 Not Found` - Transcript not found
- `500 Internal Server Error` - Server error

---

### DELETE /transcripts/{transcript_id}
**Delete a transcript (soft or hard delete)**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | Unique transcript identifier |

#### Query Parameters
| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| hard_delete | boolean | false | If true, permanently delete; if false, soft delete |

#### Response (200 OK)
```json
{
  "message": "Transcript deleted",
  "deleted_at": "2026-05-25T13:35:50.123456+00:00"
}
```

Or for hard delete:
```json
{
  "message": "Transcript permanently deleted",
  "deleted_at": null
}
```

#### Error Responses
- `404 Not Found` - Transcript not found
- `500 Internal Server Error` - Server error

---

## Chunks

### POST /transcripts/{transcript_id}/chunks
**Create a new chunk for a transcript**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | ID of the parent transcript |

#### Request
```json
{
  "chunk_index": 0,
  "content": "This is the chunk content...",
  "token_estimate": 150,
  "metadata": {
    "speaker": "John",
    "timestamp": "00:00:10"
  }
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| chunk_index | integer | ✓ | Index of the chunk |
| content | string | ✓ | Content of the chunk |
| token_estimate | integer | ✗ | Estimated token count |
| metadata | object | ✗ | Additional metadata (key-value pairs) |

#### Response (201 Created)
```json
{
  "id": "019e5f60-1234-5678-abcd-ef0123456789",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "chunk_index": 0,
  "content": "This is the chunk content...",
  "char_length": 34,
  "token_estimate": 150,
  "metadata": {
    "speaker": "John",
    "timestamp": "00:00:10"
  },
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null
}
```

#### Error Responses
- `400 Bad Request` - Invalid input
- `500 Internal Server Error` - Server error

---

### GET /transcripts/{transcript_id}/chunks
**Get all chunks for a transcript**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | ID of the parent transcript |

#### Response (200 OK)
```json
[
  {
    "id": "019e5f60-1234-5678-abcd-ef0123456789",
    "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
    "chunk_index": 0,
    "content": "This is the chunk content...",
    "char_length": 34,
    "token_estimate": 150,
    "metadata": {
      "speaker": "John",
      "timestamp": "00:00:10"
    },
    "created_at": "2026-05-25T13:34:43.521683+00:00",
    "updated_at": "2026-05-25T13:34:43.521683+00:00",
    "deleted_at": null
  }
]
```

#### Error Responses
- `500 Internal Server Error` - Server error

---

### GET /chunks/{chunk_id}
**Get a specific chunk by ID**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| chunk_id | string (UUID) | Unique chunk identifier |

#### Response (200 OK)
```json
{
  "id": "019e5f60-1234-5678-abcd-ef0123456789",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "chunk_index": 0,
  "content": "This is the chunk content...",
  "char_length": 34,
  "token_estimate": 150,
  "metadata": {
    "speaker": "John",
    "timestamp": "00:00:10"
  },
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null
}
```

#### Error Responses
- `404 Not Found` - Chunk not found
- `500 Internal Server Error` - Server error

---

### PUT /chunks/{chunk_id}
**Update a chunk**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| chunk_id | string (UUID) | Unique chunk identifier |

#### Request
```json
{
  "content": "Updated chunk content...",
  "token_estimate": 160,
  "metadata": {
    "speaker": "Jane",
    "timestamp": "00:00:15"
  }
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| content | string | ✓ | Updated chunk content |
| token_estimate | integer | ✗ | Updated token estimate |
| metadata | object | ✗ | Updated metadata |

#### Response (200 OK)
```json
{
  "id": "019e5f60-1234-5678-abcd-ef0123456789",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "chunk_index": 0,
  "content": "Updated chunk content...",
  "char_length": 37,
  "token_estimate": 160,
  "metadata": {
    "speaker": "Jane",
    "timestamp": "00:00:15"
  },
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:35:20.987654+00:00",
  "deleted_at": null
}
```

#### Error Responses
- `404 Not Found` - Chunk not found
- `500 Internal Server Error` - Server error

---

### DELETE /chunks/{chunk_id}
**Soft delete a chunk**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| chunk_id | string (UUID) | Unique chunk identifier |

#### Response (200 OK)
```json
{
  "message": "Chunk deleted",
  "deleted_at": "2026-05-25T13:35:50.123456+00:00"
}
```

#### Error Responses
- `404 Not Found` - Chunk not found
- `500 Internal Server Error` - Server error

---

## Summaries

### POST /summaries
**Create a new summary**

#### Request
```json
{
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "summary_text": "This meeting discussed project deadlines and budget allocation..."
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| transcript_id | string (UUID) | ✓ | ID of the transcript being summarized |
| summary_text | string | ✓ | Summary text content |

#### Response (201 Created)
```json
{
  "id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "summary_text": "This meeting discussed project deadlines and budget allocation...",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "bulletpoints": null
}
```

#### Error Responses
- `400 Bad Request` - Invalid input
- `500 Internal Server Error` - Server error

---

### GET /summaries
**Get all summaries**

#### Response (200 OK)
```json
[
  {
    "id": "019e5f61-9876-5432-dcba-0fedcba98765",
    "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
    "summary_text": "This meeting discussed project deadlines and budget allocation...",
    "created_at": "2026-05-25T13:34:43.521683+00:00",
    "updated_at": "2026-05-25T13:34:43.521683+00:00",
    "deleted_at": null,
    "bulletpoints": null
  }
]
```

#### Error Responses
- `500 Internal Server Error` - Server error

---

### GET /summaries/{summary_id}
**Get a specific summary by ID**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| summary_id | string (UUID) | Unique summary identifier |

#### Response (200 OK)
```json
{
  "id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "summary_text": "This meeting discussed project deadlines and budget allocation...",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "bulletpoints": null
}
```

#### Error Responses
- `404 Not Found` - Summary not found
- `500 Internal Server Error` - Server error

---

### GET /transcripts/{transcript_id}/summary
**Get summary for a specific transcript**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | ID of the transcript |

#### Response (200 OK)
```json
{
  "id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "summary_text": "This meeting discussed project deadlines and budget allocation...",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "bulletpoints": null
}
```

#### Error Responses
- `404 Not Found` - Summary not found
- `500 Internal Server Error` - Server error

---

### PUT /summaries/{summary_id}
**Update a summary**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| summary_id | string (UUID) | Unique summary identifier |

#### Request
```json
{
  "summary_text": "Updated summary text..."
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| summary_text | string | ✓ | Updated summary text |

#### Response (200 OK)
```json
{
  "id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "summary_text": "Updated summary text...",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:35:20.987654+00:00",
  "deleted_at": null,
  "bulletpoints": null
}
```

#### Error Responses
- `404 Not Found` - Summary not found
- `500 Internal Server Error` - Server error

---

### DELETE /summaries/{summary_id}
**Soft delete a summary**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| summary_id | string (UUID) | Unique summary identifier |

#### Response (200 OK)
```json
{
  "message": "Summary deleted",
  "deleted_at": "2026-05-25T13:35:50.123456+00:00"
}
```

#### Error Responses
- `404 Not Found` - Summary not found
- `500 Internal Server Error` - Server error

---

## Bulletpoints

### POST /summaries/{summary_id}/bulletpoints
**Create a new bulletpoint**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| summary_id | string (UUID) | ID of the parent summary |

#### Request
```json
{
  "title": "Action Items",
  "details": "1. Schedule follow-up meeting\n2. Review budget allocations\n3. Update project timeline"
}
```

| Field | Type | Required | Max Length | Description |
|-------|------|----------|-----------|-------------|
| title | string | ✓ | 100 | Bulletpoint title |
| details | string | ✓ | 2000 | Bulletpoint details |

#### Response (201 Created)
```json
{
  "id": "019e5f62-abcd-ef01-2345-6789abcdef01",
  "summary_id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "title": "Action Items",
  "details": "1. Schedule follow-up meeting\n2. Review budget allocations\n3. Update project timeline",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null
}
```

#### Error Responses
- `400 Bad Request` - Invalid input or exceeded max length
- `500 Internal Server Error` - Server error

---

### GET /summaries/{summary_id}/bulletpoints
**Get all bulletpoints for a summary**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| summary_id | string (UUID) | ID of the summary |

#### Response (200 OK)
```json
[
  {
    "id": "019e5f62-abcd-ef01-2345-6789abcdef01",
    "summary_id": "019e5f61-9876-5432-dcba-0fedcba98765",
    "title": "Action Items",
    "details": "1. Schedule follow-up meeting\n2. Review budget allocations\n3. Update project timeline",
    "created_at": "2026-05-25T13:34:43.521683+00:00",
    "updated_at": "2026-05-25T13:34:43.521683+00:00",
    "deleted_at": null
  }
]
```

#### Error Responses
- `500 Internal Server Error` - Server error

---

### GET /bulletpoints/{bulletpoint_id}
**Get a specific bulletpoint by ID**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| bulletpoint_id | string (UUID) | Unique bulletpoint identifier |

#### Response (200 OK)
```json
{
  "id": "019e5f62-abcd-ef01-2345-6789abcdef01",
  "summary_id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "title": "Action Items",
  "details": "1. Schedule follow-up meeting\n2. Review budget allocations\n3. Update project timeline",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null
}
```

#### Error Responses
- `404 Not Found` - Bulletpoint not found
- `500 Internal Server Error` - Server error

---

### PUT /bulletpoints/{bulletpoint_id}
**Update a bulletpoint**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| bulletpoint_id | string (UUID) | Unique bulletpoint identifier |

#### Request
```json
{
  "title": "Updated Action Items",
  "details": "Updated details..."
}
```

| Field | Type | Required | Max Length | Description |
|-------|------|----------|-----------|-------------|
| title | string | ✓ | 100 | Updated title |
| details | string | ✓ | 2000 | Updated details |

#### Response (200 OK)
```json
{
  "id": "019e5f62-abcd-ef01-2345-6789abcdef01",
  "summary_id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "title": "Updated Action Items",
  "details": "Updated details...",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:35:20.987654+00:00",
  "deleted_at": null
}
```

#### Error Responses
- `404 Not Found` - Bulletpoint not found
- `400 Bad Request` - Invalid input or exceeded max length
- `500 Internal Server Error` - Server error

---

### DELETE /bulletpoints/{bulletpoint_id}
**Soft delete a bulletpoint**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| bulletpoint_id | string (UUID) | Unique bulletpoint identifier |

#### Response (200 OK)
```json
{
  "message": "Bulletpoint deleted",
  "deleted_at": "2026-05-25T13:35:50.123456+00:00"
}
```

#### Error Responses
- `404 Not Found` - Bulletpoint not found
- `500 Internal Server Error` - Server error

---

## Advanced Endpoints

### GET /transcripts/{transcript_id}/full
**Get transcript with all related data (chunks, summary, bulletpoints)**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| transcript_id | string (UUID) | Unique transcript identifier |

#### Response (200 OK)
```json
{
  "id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "filename": "meeting_2025-05-25.wav",
  "raw_text": "Full transcribed text...",
  "cleaned_text": "Cleaned version...",
  "language": "en",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "chunks": [
    {
      "id": "019e5f60-1234-5678-abcd-ef0123456789",
      "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
      "chunk_index": 0,
      "content": "Chunk content...",
      "char_length": 34,
      "token_estimate": 150,
      "metadata": {},
      "created_at": "2026-05-25T13:34:43.521683+00:00",
      "updated_at": "2026-05-25T13:34:43.521683+00:00",
      "deleted_at": null
    }
  ],
  "summary": {
    "id": "019e5f61-9876-5432-dcba-0fedcba98765",
    "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
    "summary_text": "Summary text...",
    "created_at": "2026-05-25T13:34:43.521683+00:00",
    "updated_at": "2026-05-25T13:34:43.521683+00:00",
    "deleted_at": null,
    "bulletpoints": [
      {
        "id": "019e5f62-abcd-ef01-2345-6789abcdef01",
        "summary_id": "019e5f61-9876-5432-dcba-0fedcba98765",
        "title": "Action Items",
        "details": "Details...",
        "created_at": "2026-05-25T13:34:43.521683+00:00",
        "updated_at": "2026-05-25T13:34:43.521683+00:00",
        "deleted_at": null
      }
    ]
  }
}
```

#### Error Responses
- `404 Not Found` - Transcript not found
- `500 Internal Server Error` - Server error

---

### GET /summaries/{summary_id}/full
**Get summary with all bulletpoints**

#### Path Parameters
| Parameter | Type | Description |
|-----------|------|-------------|
| summary_id | string (UUID) | Unique summary identifier |

#### Response (200 OK)
```json
{
  "id": "019e5f61-9876-5432-dcba-0fedcba98765",
  "transcript_id": "019e5f58-4f42-7895-8a13-90fadd130919",
  "summary_text": "Summary text...",
  "created_at": "2026-05-25T13:34:43.521683+00:00",
  "updated_at": "2026-05-25T13:34:43.521683+00:00",
  "deleted_at": null,
  "bulletpoints": [
    {
      "id": "019e5f62-abcd-ef01-2345-6789abcdef01",
      "summary_id": "019e5f61-9876-5432-dcba-0fedcba98765",
      "title": "Action Items",
      "details": "Details...",
      "created_at": "2026-05-25T13:34:43.521683+00:00",
      "updated_at": "2026-05-25T13:34:43.521683+00:00",
      "deleted_at": null
    }
  ]
}
```

#### Error Responses
- `404 Not Found` - Summary not found
- `500 Internal Server Error` - Server error

---

### GET /search?q={query}
**Full-text search across all tables**

#### Query Parameters
| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| q | string | ✓ | Search query (searches transcripts, summaries, bulletpoints) |

#### Response (200 OK)
```json
{
  "total": 5,
  "results": [
    {
      "id": "019e5f58-4f42-7895-8a13-90fadd130919",
      "type": "transcript",
      "filename": "meeting_2025-05-25.wav",
      "content": "Matching content snippet..."
    }
  ]
}
```

#### Error Responses
- `422 Unprocessable Entity` - Invalid query parameter
- `500 Internal Server Error` - Server error

---

### GET /statistics
**Get database statistics**

#### Response (200 OK)
```json
{
  "total_transcripts": 15,
  "total_chunks": 342,
  "total_summaries": 12,
  "total_bulletpoints": 48,
  "avg_chunks_per_transcript": 22.8,
  "avg_bulletpoints_per_summary": 4.0
}
```

#### Error Responses
- `500 Internal Server Error` - Server error or unable to fetch statistics

---

## Data Models

### TranscriptResponse
```json
{
  "id": "string (UUID)",
  "filename": "string",
  "raw_text": "string | null",
  "cleaned_text": "string | null",
  "language": "string",
  "created_at": "datetime",
  "updated_at": "datetime",
  "deleted_at": "datetime | null",
  "chunks": ["TranscriptChunkResponse"] | null,
  "summary": "SummaryDetailResponse | null"
}
```

### TranscriptListItemResponse
```json
{
  "id": "string (UUID)",
  "filename": "string",
  "language": "string",
  "created_at": "datetime",
  "updated_at": "datetime",
  "deleted_at": "datetime | null"
}
```

### TranscriptChunkResponse
```json
{
  "id": "string (UUID)",
  "transcript_id": "string (UUID)",
  "chunk_index": "integer",
  "content": "string",
  "char_length": "integer",
  "token_estimate": "integer | null",
  "metadata": "object",
  "created_at": "datetime",
  "updated_at": "datetime",
  "deleted_at": "datetime | null"
}
```

### SummaryDetailResponse
```json
{
  "id": "string (UUID)",
  "transcript_id": "string (UUID)",
  "summary_text": "string",
  "created_at": "datetime",
  "updated_at": "datetime",
  "deleted_at": "datetime | null",
  "bulletpoints": ["BulletPointResponse"] | null
}
```

### BulletPointResponse
```json
{
  "id": "string (UUID)",
  "summary_id": "string (UUID)",
  "title": "string (max 100)",
  "details": "string (max 2000)",
  "created_at": "datetime",
  "updated_at": "datetime",
  "deleted_at": "datetime | null"
}
```

### DeleteResponse
```json
{
  "message": "string",
  "deleted_at": "datetime | null"
}
```

### DatabaseStatisticsResponse
```json
{
  "total_transcripts": "integer",
  "total_chunks": "integer",
  "total_summaries": "integer",
  "total_bulletpoints": "integer",
  "avg_chunks_per_transcript": "float",
  "avg_bulletpoints_per_summary": "float"
}
```

### SearchResultsResponse
```json
{
  "total": "integer",
  "results": ["object"]
}
```

---

## HTTP Status Codes

| Code | Meaning |
|------|---------|
| 200 | OK - Request successful |
| 201 | Created - Resource created successfully |
| 400 | Bad Request - Invalid input data |
| 404 | Not Found - Resource not found |
| 422 | Unprocessable Entity - Validation error |
| 500 | Internal Server Error - Server error |

---

## Error Response Format

All errors follow this format:

```json
{
  "detail": "Error description"
}
```

---

## Notes

- All IDs are UUIDs (Universally Unique Identifiers)
- All timestamps are in ISO 8601 format with timezone information
- Soft deletes set `deleted_at` timestamp but keep the record in the database
- Hard deletes permanently remove records from the database
- Metadata fields accept arbitrary JSON objects
- Search queries use case-insensitive wildcard matching (ILIKE in PostgreSQL)

---

## Rate Limiting

No rate limiting currently implemented. Subject to change based on deployment requirements.

---

## Authentication

Currently no authentication implemented. Endpoints are publicly accessible. Authentication should be added before production deployment.
