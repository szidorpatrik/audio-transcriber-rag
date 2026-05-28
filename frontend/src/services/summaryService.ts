import { apiFetch } from '@utils/api'
import type { SummarizeRequest, SummarizeResponse } from '@types'

export const summaryService = {
    async SummarizeTranscript(payload: SummarizeRequest) {
        return apiFetch<SummarizeResponse>('/summarize', {
            method: 'POST',
            body: JSON.stringify(payload),
        })
    }
}
