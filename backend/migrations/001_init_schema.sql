CREATE EXTENSION IF NOT EXISTS "pgcrypto";

CREATE TABLE IF NOT EXISTS transcripts (
    id uuid NOT NULL DEFAULT uuidv7() PRIMARY KEY,
    title VARCHAR(255) NOT NULL DEFAULT 'Untitled Transcript',
    description VARCHAR(255),
    filename VARCHAR(255) NOT NULL,
    raw_text TEXT NOT NULL,
    cleaned_text TEXT,
    language VARCHAR(50) DEFAULT 'auto',
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    deleted_at TIMESTAMP WITH TIME ZONE
);

CREATE TABLE IF NOT EXISTS summaries (
    id uuid NOT NULL DEFAULT uuidv7() PRIMARY KEY,
    transcript_id uuid NOT NULL UNIQUE,
    summary_text TEXT NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    deleted_at TIMESTAMP WITH TIME ZONE,
    CONSTRAINT fk_transcript_summary FOREIGN KEY (transcript_id) REFERENCES transcripts (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS summary_bulletpoints (
    id uuid NOT NULL DEFAULT uuidv7() PRIMARY KEY,
    summary_id uuid NOT NULL,
    title VARCHAR(255) NOT NULL,
    details TEXT NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    deleted_at TIMESTAMP WITH TIME ZONE,
    CONSTRAINT fk_summary FOREIGN KEY (summary_id) REFERENCES summaries (id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX IF NOT EXISTS idx_summaries_transcript_id ON summaries (transcript_id);
CREATE INDEX IF NOT EXISTS idx_bulletpoints_summary_id ON summary_bulletpoints (summary_id);
