import type { UUID } from "crypto";

export interface TranscriptionResponse{
    transcript_raw: string;
    transcript_cleaned: string;
}