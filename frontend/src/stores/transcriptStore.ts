import type { TranscriptResponse } from "@types";
import { defineStore } from "pinia";
import { computed, ref } from "vue";
import { transcriptService } from "@services/transcriptService";

// Compare functions
const compareDate = (
    a: TranscriptResponse,
    b: TranscriptResponse,
    isDesc = true
) => {
    const diff =
        new Date(a.created_at).getTime() -
        new Date(b.created_at).getTime();

    return isDesc ? -diff : diff;
};

const compareName = (
    a: TranscriptResponse,
    b: TranscriptResponse,
    isDesc = false
) => {
    const diff = a.filename.localeCompare(b.filename);

    return isDesc ? -diff : diff;
};

export const useTranscriptStore = defineStore("transcript", () => {
    const transcripts = ref<TranscriptResponse[]>([]);

    // Getters
    const transcriptCount = computed(() => transcripts.value.length);

    const recentTranscripts = computed(() => (count: number = 5) =>
        transcripts.value.slice(0, count)
    );

    const getTranscriptById = computed(() => (id: string) =>
        transcripts.value.find(t => t.id === id)
    );

    const getTranscriptsByLanguage = computed(() => (language: string) =>
        transcripts.value.filter(t => t.language === language)
    );

    const getTranscriptsSortedByDate = computed(() => (isDesc = false) =>
        [...transcripts.value].sort((a, b) => compareDate(a, b, isDesc))
    );

    const getTranscriptsSortedByName = computed(() => (isDesc = false) =>
        [...transcripts.value].sort((a, b) => compareName(a, b, isDesc))
    );

    // Actions
    const loadTranscripts = async (): Promise<boolean> => {
        const res = await transcriptService.getTranscripts();

        if (res.data) {
            transcripts.value = [...res.data].sort(compareDate);
            return true;
        }

        return false;
    };

    const createTranscript = (transcript: TranscriptResponse) => {
        transcripts.value.push(transcript);
    }

    return {
        transcripts,
        transcriptCount,
        recentTranscripts,
        getTranscriptById,
        getTranscriptsByLanguage,
        getTranscriptsSortedByDate,
        getTranscriptsSortedByName,
        loadTranscripts,
        createTranscript,
    };
});
