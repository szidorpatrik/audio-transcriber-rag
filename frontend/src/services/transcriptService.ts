import { apiFetch } from '@utils/api'
import type { CreateTranscriptRequest, TranscriptionResponse, TranscriptListItemResponse, TranscriptResponse } from '@types'

export const transcriptService = {
    async getFileTranscription(file: File, language: string = 'auto') {
        const formData = new FormData()
        formData.append('file', file)
        formData.append('language', language)

        return apiFetch<TranscriptionResponse>('/transcribe', {
            method: 'POST',
            body: formData,
        })
    },

    async getTranscripts() {
        return apiFetch<TranscriptListItemResponse[]>('/transcripts')
    },

    async getTranscriptById(id: string) {
        return apiFetch<TranscriptResponse>(`/transcripts/${id}`)
    },

    async createTranscript(payload: CreateTranscriptRequest) {
        return apiFetch<TranscriptResponse>('/transcripts', {
            method: 'POST',
            body: JSON.stringify(payload),
        })
    },
}
