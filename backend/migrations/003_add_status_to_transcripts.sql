-- Add status enum type
CREATE TYPE transcript_status AS ENUM ('PENDING', 'PROCESSING', 'COMPLETED', 'FAILED');

-- Add status column to transcripts table
ALTER TABLE transcripts 
ADD COLUMN IF NOT EXISTS status transcript_status DEFAULT 'PENDING';

-- Create index for efficient filtering by status
CREATE INDEX IF NOT EXISTS idx_transcripts_status ON transcripts (status);

-- Add optional error_message column for failed transcriptions
ALTER TABLE transcripts 
ADD COLUMN IF NOT EXISTS error_message TEXT;

ALTER TABLE transcripts
ALTER COLUMN raw_text DROP NOT NULL;
