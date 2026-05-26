<script setup lang="ts">
import type { SummaryRequest, SummaryResponse } from '@types'
import { summaryService } from '@services/summaryService'
import { onMounted } from 'vue';

const props = defineProps({
    text: String,
})

const summary = defineModel<SummaryResponse | null>("summary")


onMounted(async () => {
    const payload: SummaryRequest = {
        audio_text: props.text || '',
    }

    const result = await summaryService.SummarizeTranscript(payload)

    if (result.error) {
        console.error('Failed to summarize the transcript');
        return;
    }

    summary.value = result.data;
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