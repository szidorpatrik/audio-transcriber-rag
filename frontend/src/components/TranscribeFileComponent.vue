<script lang="ts" setup>
import type { SelectMenuItem } from '@nuxt/ui'
import { transcriptService } from '@services/transcriptService'
import { ref } from 'vue'
import type { CreateTranscriptRequest, TranscriptListItemResponse } from '@types'

const rawText = defineModel<string>("rawText")
const cleanedText = defineModel<string>("cleanedText")
const filename = defineModel<string>("filename")
const createTranscriptRequest = defineModel<CreateTranscriptRequest>("createTranscriptRequest")

const file = ref<File | null>(null)
const items = ref([
    { label: 'Auto Detect Language', value: 'auto' },
    { label: 'Hungarian', value: 'hu' },
    { label: 'English', value: 'en' },
    { label: 'German', value: 'de' },
    { label: 'Russian', value: 'ru' },
] satisfies SelectMenuItem[])

const language = ref(items.value[0])
const error = ref('')


async function handleUpload() {
    if (!file.value) return
    if (!language.value) {
        error.value = 'Please select a language'
        return
    }

    const result = await transcriptService.getFileTranscription(file.value, language.value?.value || 'auto')

    if (!result.data) {
        error.value = 'Failed to transcribe the file'
        return
    }

    filename.value = file.value.name
    rawText.value = result.data?.transcript_raw || ''
    cleanedText.value = result.data?.transcript_cleaned || ''

    createTranscriptRequest.value = {
        title: '',
        description: null,
        filename: file.value.name,
        language: language.value?.value || 'auto',
        raw_text: result.data.transcript_raw,
        cleaned_text: result.data.transcript_cleaned
    }
}

function onFileChange(event: Event) {
    const target = event.target as HTMLInputElement

    if (!target.files?.length) return

    const selectedFile = target.files[0]

    const isValid =
        selectedFile.type.startsWith('audio/') ||
        selectedFile.type.startsWith('video/')

    if (!isValid) {
        error.value = 'Only audio and video files are allowed'
        return
    }

    error.value = ''
    file.value = selectedFile
}
</script>

<template>
    <UCard class="max-w-sm mx-auto min-w-xs">
        <template #header>
            <h2 class="text-xl font-semibold">
                Audio Transcription
            </h2>
        </template>

        <div class="space-y-4">
            <USelectMenu class="w-full" v-model="language" :items="items" placeholder="Select a language" />

            <!-- <UFileUpload v-model="file" :accept="'audio/*,video/*'" @change="(e) => onFileChange(e)" label="Drop your audio/video files here" class="w-full h-full" /> -->
            <UInput class="min-w-full" type="file" accept="audio/*,video/*" @change="onFileChange" />

            <UButton block loading-auto :disabled="!file" @click="handleUpload">
                Transcribe
            </UButton>

            <UAlert v-if="error" color="error" variant="soft" :title="error" />
        </div>
    </UCard>
</template>
