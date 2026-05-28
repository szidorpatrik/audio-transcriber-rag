<script setup lang="ts">
import { useTranscriptStore } from '@stores/transcriptStore';
import { onMounted, ref } from 'vue';
import type { TranscriptResponse } from '@types';

const props = defineProps({
    id: String,
});
const transcriptStore = useTranscriptStore();
const transcript = ref<TranscriptResponse>();

onMounted(async () => {
    if (!props.id) {
        console.error('Transcript ID is required');
        return;
    }
    const result = await transcriptStore.loadTranscriptById(props.id);
    if (!result) {
        console.error('Failed to load the transcript');
        return;
    }
    transcript.value = transcriptStore.getTranscriptById(props.id);
});

</script>

<template>
    <h1 class="text-4xl font-bold">
        {{ transcript?.title }}
    </h1>
    <p class="text-muted">
        {{ transcript?.description || "No description available." }}
    </p>
    <div class="space-y-4">
        <div>
            <h2 class="text-2xl font-semibold">
                Language
            </h2>
            <p>{{ transcript?.language }}</p>
        </div>

        <div>
            <h2 class="text-2xl font-semibold">
                Created At
            </h2>
            <p>{{ transcript?.created_at }}</p>
        </div>

        <div>
            <h2 class="text-2xl font-semibold">
                Updated At
            </h2>
            <p>{{ transcript?.updated_at }}</p>
        </div>

        <div v-if="transcript?.cleaned_text">
            <h2 class="text-2xl font-semibold">
                Cleaned Text
            </h2>
            <p>{{ transcript.cleaned_text }}</p>
        </div>

        <div v-if="transcript?.raw_text">
            <h2 class="text-2xl font-semibold">
                Raw Text
            </h2>
            <p>{{ transcript.raw_text }}</p>
        </div>
    </div>
</template>