import { apiFetch } from '@utils/api'
import type { SummaryRequest, SummaryResponse } from '@types'

export const summaryService = {
    async SummarizeTranscript(payload: SummaryRequest) {
        return apiFetch<SummaryResponse>('/summarize', {
            method: 'POST',
            body: JSON.stringify(payload),
        })
    }
}
