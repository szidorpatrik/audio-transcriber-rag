import type { UUID } from "crypto";

export interface TranscriptionResponse {
    transcript_raw: string;
    transcript_cleaned: string;
}

export interface TranscriptResponse {
    id: UUID
    title: string
    description: string | null
    filename: string
    raw_text: string | null
    cleaned_text: string | null
    language: string
    created_at: string
    updated_at: string
    deleted_at: string | null
    chunks: string[] | null
    summary: string | null
}

export interface TranscriptRequest {

}

export interface Bulletpoint {
    title: string
    details: string
}

export interface SummaryResponse {
    summary_title: string
    summary: string
    bulletpoints: Bulletpoint[]
}

export interface SummaryRequest {
    audio_text: string
}
