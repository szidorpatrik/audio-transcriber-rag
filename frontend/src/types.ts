import type { UUID } from "crypto";

export interface TranscriptionResponse {
    transcript_raw: string;
    transcript_cleaned: string;
}

export interface CreateTranscriptRequest {
    title: string;
    description: string | null;
    filename: string;
    language: string;
    raw_text: string;
    cleaned_text: string | null;
}

export interface TranscriptChunk {
    id: UUID;
    transcript_id: UUID;
    chunk_index: number;
    content: string;
    char_length: number;
    token_estimate: number;
    metadata: Record<string, unknown>;
    created_at: string;
    updated_at: string;
    deleted_at: string | null;
}

export interface SummaryBulletpoint {
    id: UUID;
    summary_id: UUID;
    title: string;
    details: string;
    created_at: string;
    updated_at: string;
    deleted_at: string | null;
}

export interface TranscriptSummary {
    id: UUID;
    transcript_id: UUID;
    summary_text: string;
    created_at: string;
    updated_at: string;
    deleted_at: string | null;
    bulletpoints: SummaryBulletpoint[];
}

export interface TranscriptResponse {
    id: UUID;
    title: string;
    description: string;
    filename: string;
    raw_text: string;
    cleaned_text: string;
    language: string;
    created_at: string;
    updated_at: string;
    deleted_at: string | null;
    chunks: TranscriptChunk[];
    summary: TranscriptSummary | null;
}

export interface TranscriptListItemResponse {
    id: UUID;
    title: string;
    description: string | null;
    filename: string;
    raw_text: string | null;
    cleaned_text: string | null;
    language: string;
    created_at: string;
    updated_at: string;
    deleted_at: string | null;
    chunks: string[] | null;
    summary: string | null;
}

export interface Bulletpoint {
    title: string;
    details: string;
}

export interface SummarizeResponse {
    summary_title: string;
    summary: string;
    bulletpoints: Bulletpoint[];
}

export interface SummarizeRequest {
    audio_text: string;
}
