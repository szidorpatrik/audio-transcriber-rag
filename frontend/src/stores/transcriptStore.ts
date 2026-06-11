import type {
    CreateTranscriptRequest,
    TranscriptListItemResponse,
    TranscriptResponse,
} from "@types";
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

    const pollingIds = ref(new Set<string>());
    const pollTimers = new Map<string, ReturnType<typeof setInterval>>();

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

    const getQueuedTranscripts = computed(() =>
        transcriptListItems.value.filter(
            t => t.status === "PENDING" || t.status === "PROCESSING"
        )
    );

    // Polling

    const isPolling = (id: string) => pollingIds.value.has(id);

    const stopPolling = (id: string) => {
        const timer = pollTimers.get(id);

        if (timer) {
            clearInterval(timer);
            pollTimers.delete(id);
        }

        pollingIds.value.delete(id);
    };

    const updateTranscriptLocal = (
        id: string,
        data: TranscriptResponse
    ) => {
        const transcript = transcripts.value.find(t => t.id === id);

        if (transcript) {
            Object.assign(transcript, data);
        } else {
            transcripts.value.push(data);
        }

        const listItem = transcriptListItems.value.find(t => t.id === id);

        if (listItem) {
            Object.assign(listItem, data);
        } else {
            transcriptListItems.value.push(data);
        }
    };

    const pollTranscript = async (id: string) => {
        const res = await transcriptService.getTranscriptById(id);

        if (!res.data) {
            return;
        }

        updateTranscriptLocal(id, res.data);

        if (
            res.data.status === "COMPLETED" ||
            res.data.status === "FAILED"
        ) {
            stopPolling(id);
        }
    };

    const startPolling = (id: string, interval = 2000) => {
        if (isPolling(id)) {
            return;
        }

        pollingIds.value.add(id);

        pollTranscript(id);

        const timer = setInterval(() => {
            pollTranscript(id);
        }, interval);

        pollTimers.set(id, timer);
    };

    // Actions

    const loadTranscripts = async (): Promise<boolean> => {
        const res = await transcriptService.getTranscripts();

        if (!res.data) {
            return false;
        }

        transcriptListItems.value = [...res.data].sort(compareDate);

        getQueuedTranscripts.value.forEach(t => {
            startPolling(t.id);
        });

        return true;
    };

    const loadTranscriptById = async (id: string) => {
        const res = await transcriptService.getTranscriptById(id);

        if (!res.data) {
            return null;
        }

        updateTranscriptLocal(id, res.data);

        if (
            res.data.status === "PENDING" ||
            res.data.status === "PROCESSING"
        ) {
            startPolling(id);
        }

        return res.data;
    };

    const createTranscript = async (
        req: CreateTranscriptRequest
    ): Promise<TranscriptResponse | null> => {
        const res = await transcriptService.createTranscript(req);

        if (!res.data) {
            return null;
        }

        transcripts.value.push(res.data);
        transcriptListItems.value.unshift(res.data);

        if (
            res.data.status === "PENDING" ||
            res.data.status === "PROCESSING"
        ) {
            startPolling(res.data.id);
        }

        return res.data;
    };

    const updateTranscript = (
        id: string,
        data: TranscriptResponse
    ) => {
        updateTranscriptLocal(id, data);

        if (
            data.status === "PENDING" ||
            data.status === "PROCESSING"
        ) {
            startPolling(id);
        } else {
            stopPolling(id);
        }
    };

    return {
        transcriptListItems,
        transcripts,

        pollingIds,

        transcriptCount,
        recentTranscripts,
        getTranscriptById,
        getTranscriptsByLanguage,
        getTranscriptsSortedByDate,
        getTranscriptsSortedByName,
        getQueuedTranscripts,

        loadTranscripts,
        loadTranscriptById,
        createTranscript,
        updateTranscript,
        
        pollTranscript,
    };

});
