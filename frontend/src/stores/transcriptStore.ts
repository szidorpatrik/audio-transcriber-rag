import type { SummarizeResponse, CreateTranscriptRequest, TranscriptListItemResponse, TranscriptSummary, TranscriptResponse } from "@types";
import { defineStore } from "pinia";
import { computed, ref } from "vue";
import { transcriptService } from "@services/transcriptService";

// Compare functions
const compareDate = (
    a: TranscriptListItemResponse,
    b: TranscriptListItemResponse,
    isDesc = true
) => {
    const diff =
        new Date(a.created_at).getTime() -
        new Date(b.created_at).getTime();

    return isDesc ? -diff : diff;
};

const compareName = (
    a: TranscriptListItemResponse,
    b: TranscriptListItemResponse,
    isDesc = false
) => {
    const diff = a.filename.localeCompare(b.filename);

    return isDesc ? -diff : diff;
};

export const useTranscriptStore = defineStore("transcript", () => {
    const transcriptListItems = ref<TranscriptListItemResponse[]>([]);
    const transcripts = ref<TranscriptResponse[]>([]);

    // Getters
    const transcriptCount = computed(() => transcriptListItems.value.length);

    const recentTranscripts = computed(() => (count: number = 5) =>
        transcriptListItems.value.slice(0, count)
    );

    const getTranscriptById = computed(() => (id: string) =>
        transcripts.value.find(t => t.id === id)
    );

    const getTranscriptsByLanguage = computed(() => (language: string) =>
        transcriptListItems.value.filter(t => t.language === language)
    );

    const getTranscriptsSortedByDate = computed(() => (isDesc = false) =>
        [...transcriptListItems.value].sort((a, b) => compareDate(a, b, isDesc))
    );

    const getTranscriptsSortedByName = computed(() => (isDesc = false) =>
        [...transcriptListItems.value].sort((a, b) => compareName(a, b, isDesc))
    );

    // Actions
    const loadTranscripts = async (): Promise<boolean> => {
        const res = await transcriptService.getTranscripts();

        if (res.data) {
            transcriptListItems.value = [...res.data].sort(compareDate);
            return true;
        }

        return false;
    };

    const loadTranscriptById = async (id: string) => {
        const res = await transcriptService.getTranscriptById(id);

        if (res.data) {
            const existing = transcripts.value.find(t => t.id === id);

            if (!existing) {
                transcripts.value.push(res.data);
            }

            return res.data;
        }

        return null;
    };

    const createTranscript = async (req: CreateTranscriptRequest): Promise<TranscriptResponse | null> => {
        const res = await transcriptService.createTranscript(req);

        if (!res.data) {
            return null;
        }

        transcripts.value.push(res.data);
        return res.data;
    }

    return {
        transcripts,
        transcriptCount,
        transcriptListItems,
        recentTranscripts,
        getTranscriptById,
        getTranscriptsByLanguage,
        getTranscriptsSortedByDate,
        getTranscriptsSortedByName,
        loadTranscripts,
        loadTranscriptById,
        createTranscript,
    };
});
