<script setup lang="ts">
import type { CreateTranscriptRequest, SummarizeRequest, SummarizeResponse } from '@types'
import { summaryService } from '@services/summaryService'
import { onMounted } from 'vue';

const props = defineProps({
    text: String,
})

const summary = defineModel<SummarizeResponse | null>("summary")
const createTranscriptRequest = defineModel<CreateTranscriptRequest>("createTranscriptRequest")


onMounted(async () => {
    const payload: SummarizeRequest = {
        audio_text: props.text || '',
    }

    const result = await summaryService.SummarizeTranscript(payload)

    if (!result.data) {
        console.error('Failed to summarize the transcript');
        return;
    }

    summary.value = result.data;
    createTranscriptRequest.value!.title = result.data.summary_title
    createTranscriptRequest.value!.description = result.data.summary
})
</script>

<template>
    <div v-if="summary" class="space-y-4">
        <h1 class="text-4xl font-bold">
            Transcription Summary
        </h1>

        <h2 class="text-2xl font-semibold">
            Title
        </h2>
        <p>{{ summary.summary_title }}</p>

        <h2 class="text-2xl font-semibold">
            Description
        </h2>
        <p>{{ summary.summary }}</p>

        <h2 class="text-2xl font-semibold">
            Bulletpoints
        </h2>
        <template v-for="(bullet, index) in summary.bulletpoints" :key="index">
            <div>
                <h2 class="text-lg font-semibold">{{ bullet.title }}</h2>
                <p>{{ bullet.details }}</p>
            </div>
        </template>
    </div>
</template>