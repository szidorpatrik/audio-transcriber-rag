<script setup lang="ts">
import TranscribeFileComponent from '@components/TranscribeFileComponent.vue';
import TranscriptionSummaryComponent from '@components/TranscriptionSummaryComponent.vue';
import { ref } from 'vue';
import type { SummaryResponse } from '@types';

const rawText = ref('');
const cleanedText = ref('');
const filename = ref('');
const summary = ref<SummaryResponse | null>(null);
</script>

<template>
    <h1 class="text-4xl font-bold">
        Create New Transcription
    </h1>

    <TranscribeFileComponent v-model:rawText="rawText"
                             v-model:cleanedText="cleanedText"
                             v-model:filename="filename" />

    <template v-if="rawText || cleanedText">
        <TranscribeCompareComponent v-model:rawText="rawText"
                                    v-model:cleanedText="cleanedText" />

        <TranscriptionSummaryComponent :text="cleanedText"
                                       v-model:summary="summary" />

    </template>
</template>