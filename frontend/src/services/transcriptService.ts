import { apiFetch } from '@utils/api'
import type { TranscriptionResponse } from '@types'

export const transcriptService = {
    async getFileTranscription(file: File, language: string = 'auto') {
        const formData = new FormData()
        formData.append('file', file)
        formData.append('language', language)

        return apiFetch<TranscriptionResponse>('/transcribe', {
            method: 'POST',
            body: formData,
        })
    }
}
