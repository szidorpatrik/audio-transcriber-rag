<script lang="ts" setup>
import type { SelectMenuItem } from '@nuxt/ui'
import { transcriptService } from '@services/transcriptService'
import { ref, computed } from 'vue'
import type { CreateTranscriptRequest } from '@types'
import { useTranscriptStore } from '@stores/transcriptStore'
import { useRouter } from 'vue-router'

const transcriptStore = useTranscriptStore()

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
const pendingTranscriptId = ref<string | null>(null)
const isPolling = ref(false)
const pollMessage = ref('')

const isLoading = computed(() => isPolling.value || pendingTranscriptId.value !== null)
const toast = useToast();
const router = useRouter();

async function handleUpload() {
    if (!file.value) return
    if (!language.value) {
        error.value = 'Please select a language'
        return
    }

    error.value = ''
    const result = await transcriptService.getFileTranscription(file.value, language.value?.value || 'auto')

    if (!result.data) {
        error.value = result.error?.message || 'Failed to transcribe the file'
        return
    }
    transcriptStore.pollTranscript(result.data.id)
    toast.add({
        title: 'Transcription Started',
        description: 'This may take a few moments.',
        color: 'info'
    });
    router.push('/transcripts')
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
            <USelectMenu class="w-full" v-model="language" :items="items" placeholder="Select a language" :disabled="isLoading" />

            <UInput class="min-w-full" type="file" accept="audio/*,video/*" @change="onFileChange" :disabled="isLoading" />

            <UButton block loading-auto :disabled="!file || isLoading" @click="handleUpload" :loading="isLoading">
                {{ isLoading ? pollMessage : 'Transcribe' }}
            </UButton>

            <UAlert v-if="error" color="error" variant="soft" :title="error" />
            <UAlert v-if="pollMessage && !error" color="info" variant="soft" :title="pollMessage" />
        </div>
    </UCard>
</template>
