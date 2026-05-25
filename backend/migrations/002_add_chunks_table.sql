-- Add cleaned_text column
ALTER TABLE transcripts ADD COLUMN IF NOT EXISTS cleaned_text TEXT;

-- Create chunks table
CREATE TABLE IF NOT EXISTS transcript_chunks (
    id uuid NOT NULL DEFAULT uuidv7() PRIMARY KEY,
    transcript_id uuid NOT NULL,
    chunk_index INT NOT NULL,
    content TEXT NOT NULL,
    char_length INT GENERATED ALWAYS AS (length(content)) STORED,
    token_estimate INT,
    metadata JSONB DEFAULT '{}',
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    deleted_at TIMESTAMP WITH TIME ZONE,
    CONSTRAINT fk_transcript_chunk FOREIGN KEY (transcript_id) REFERENCES transcripts (id) ON DELETE CASCADE,
    UNIQUE (transcript_id, chunk_index)
);

-- Indexes
CREATE INDEX IF NOT EXISTS idx_chunks_transcript ON transcript_chunks (transcript_id);

CREATE INDEX IF NOT EXISTS idx_chunks_transcript_order ON transcript_chunks (transcript_id, chunk_index);

CREATE INDEX IF NOT EXISTS idx_chunks_metadata_gin ON transcript_chunks USING GIN (metadata);

-- Auto update_updated_at trigger function
CREATE OR REPLACE FUNCTION update_updated_at_column()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ language 'plpgsql';

-- Apply triggers
DROP TRIGGER IF EXISTS update_transcripts_updated_at ON transcripts;

CREATE TRIGGER update_transcripts_updated_at 
    BEFORE UPDATE ON transcripts 
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

DROP TRIGGER IF EXISTS update_chunks_updated_at ON transcript_chunks;

CREATE TRIGGER update_chunks_updated_at 
    BEFORE UPDATE ON transcript_chunks 
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();