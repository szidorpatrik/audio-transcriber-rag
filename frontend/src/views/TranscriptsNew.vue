<script setup lang="ts">
import TranscribeFileComponent from '@components/TranscribeFileComponent.vue';
import TranscriptionSummaryComponent from '@components/TranscriptionSummaryComponent.vue';
import { ref } from 'vue';
import { useTranscriptStore } from '@stores/transcriptStore';
import type { CreateTranscriptRequest, SummarizeResponse, TranscriptListItemResponse } from '@types';
import { useRouter } from 'vue-router';

const transcriptStore = useTranscriptStore();
const rawText = ref('');
const cleanedText = ref('');
const filename = ref('');
const summary = ref<SummarizeResponse | null>(null);
const transcriptRequest = ref<CreateTranscriptRequest>();
const toast = useToast();
const router = useRouter();

const saveTranscript = async () => {
    if (!transcriptRequest.value) return;

    const result = await transcriptStore.createTranscript(transcriptRequest.value);

    if (!result) {
        console.error('Failed to save the transcript');
        return;
    }

    toast.add({
        title: 'Transcript Saved',
        description: 'The transcript has been saved successfully.',
        color: 'success'
    });

    router.push(`/transcripts/${result.id}`);
};
</script>

<template>
    <h1 class="text-4xl font-bold">
        Create New Transcription
    </h1>

    <TranscribeFileComponent v-model:rawText="rawText"
                             v-model:cleanedText="cleanedText"
                             v-model:filename="filename"
                             v-model:createTranscriptRequest="transcriptRequest" />

    <template v-if="rawText || cleanedText">
        <TranscribeCompareComponent v-model:rawText="rawText"
                                    v-model:cleanedText="cleanedText" />

        <TranscriptionSummaryComponent :text="cleanedText"
                                       v-model:summary="summary"
                                       v-model:createTranscriptRequest="transcriptRequest" />

        <UButton :disabled="!summary"
                 :label="'Save Transcript'" class="w-fit"
                 @click="saveTranscript" />
    </template>
</template>