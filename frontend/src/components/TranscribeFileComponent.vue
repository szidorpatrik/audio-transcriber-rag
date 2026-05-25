<script lang="ts" setup>
import { apiFetch } from '@api'
import type { SelectItem, SelectMenuItem } from '@nuxt/ui'
import type { TranscriptionResponse } from '@types'
import { ref } from 'vue'

const file = ref<File | null>(null)
const items = ref([
    { label: 'Auto Detect Language', value: 'auto' },
    { label: 'Hungarian', value: 'hu' },
    { label: 'English', value: 'en' },
    { label: 'German', value: 'de' },
    { label: 'Russian', value: 'ru' },
] satisfies SelectMenuItem[])

const language = ref(items.value[0])

const loading = ref(false)
const transcriptionRaw = ref('')
const transcriptionCleaned = ref('')
const error = ref('')


async function handleUpload() {
    if (!file.value) return

    loading.value = true

    const formData = new FormData()

    formData.append('file', file.value)
    formData.append('language', language.value?.value || 'auto')

    const result = await apiFetch<TranscriptionResponse>(
        '/transcribe',
        {
            method: 'POST',
            body: formData,
        }
    )

    loading.value = false

    if (result.error) {
        if (result.error.type === 'validation') {
            error.value = result.error.detail
                .map((e) => e.msg)
                .join(', ')
        } else {
            error.value = result.error.detail
        }

        return
    }

    transcriptionRaw.value = result.data?.transcript_raw || ''
    transcriptionCleaned.value = result.data?.transcript_cleaned || ''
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
    <UCard class="max-w-sm mx-auto">
        <template #header>
            <h2 class="text-xl font-semibold">
                Audio Transcription
            </h2>
        </template>

        <div class="space-y-4">

            <USelectMenu class="w-full" v-model="language" :items="items" placeholder="Select a language" />

            <UInput class="min-w-full" type="file" accept="audio/*,video/*" @change="onFileChange" />

            <UButton block loading-auto :disabled="!file" @click="handleUpload">
                Transcribe
            </UButton>

            <UAlert v-if="error" color="error" variant="soft" :title="error" />

        </div>
    </UCard>

    <div class="w-full h-full flex flex-col lg:flex-row gap-4 justify-center">
        <UCard v-if="transcriptionRaw" class="w-full h-full flex flex-col">
            <template #header>
                <h2 class="text-xl font-semibold">
                    Raw Transcription
                </h2>
            </template>

            <div class="flex-1">
                <UTextarea :model-value="transcriptionRaw" readonly :autoresize="true" class="w-full h-full overflow-y-auto" />
            </div>
        </UCard>

        <UCard v-if="transcriptionCleaned" class="w-full h-full flex flex-col">
            <template #header>
                <h2 class="text-xl font-semibold">
                    Cleaned Transcription
                </h2>
            </template>

            <div class="flex-1">
                <UTextarea :model-value="transcriptionCleaned" readonly :autoresize="true" class="w-full h-full overflow-y-auto" />
            </div>
        </UCard>
    </div>
</template>
