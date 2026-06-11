<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useDateFormat } from '@vueuse/core'
import { useTranscriptStore } from '@stores/transcriptStore'
import type { TranscriptResponse } from '@types'

const props = defineProps<{
    id?: string
}>()

const transcriptStore = useTranscriptStore()

const transcript = ref<TranscriptResponse | undefined>(undefined)
const loading = ref(true)
const error = ref<string | null>(null)

const search = ref('')
const activeTab = ref('summary')

onMounted(async () => {
    try {
        if (!props.id) {
            error.value = 'Transcript ID is required'
            return
        }

        const result = await transcriptStore.loadTranscriptById(props.id)

        if (!result) {
            error.value = 'Failed to load transcript'
            return
        }

        transcript.value = transcriptStore.getTranscriptById(props.id)
    } catch (err) {
        console.error(err)
        error.value = 'Something went wrong'
    } finally {
        loading.value = false
    }
})

const formattedCreatedAt = computed(() =>
    transcript.value?.created_at
        ? useDateFormat(transcript.value.created_at, 'MMM D, YYYY HH:mm').value
        : '-'
)

const formattedUpdatedAt = computed(() =>
    transcript.value?.updated_at
        ? useDateFormat(transcript.value.updated_at, 'MMM D, YYYY HH:mm').value
        : '-'
)

const transcriptLines = computed(() => {
    if (!transcript.value?.cleaned_text) return []

    return transcript.value.cleaned_text
        .split('\n')
        .filter(Boolean)
        .map((line, index) => ({
            id: index + 1,
            text: line.trim()
        }))
})

const filteredLines = computed(() => {
    if (!search.value) return transcriptLines.value

    return transcriptLines.value.filter(line =>
        line.text.toLowerCase().includes(search.value.toLowerCase())
    )
})

const items = [
    { label: 'Summary', slot: 'summary', value: 'summary', icon: 'i-heroicons-sparkles' },
    { label: 'Transcript', slot: 'transcript', value: 'transcript', icon: 'i-heroicons-document-text' },
    { label: 'Raw Text', slot: 'raw', value: 'raw', icon: 'i-heroicons-code-bracket' }
]
</script>

<template>
    <div v-if="loading" class="space-y-4 w-full max-w-7xl mx-auto">
        <USkeleton class="h-10 w-1/2" />
        <USkeleton class="h-5 w-2/3" />
        <USkeleton class="h-64 md:h-96 w-full" />
    </div>

    <div v-else-if="error" class="w-full max-w-7xl mx-auto">
        <UAlert
                color="error"
                variant="soft"
                icon="i-heroicons-exclamation-triangle"
                :title="error" />
    </div>

    <div v-else-if="transcript" class="max-w-7xl w-full mx-auto flex flex-col flex-1 min-h-0 gap-4 sm:gap-6">

        <div class="shrink-0">
            <UCard :ui="{ body: 'p-4 sm:p-6' }">
                <div class="flex flex-col sm:flex-row gap-4 sm:items-start sm:justify-between">
                    <div class="space-y-2">
                        <div class="flex items-center gap-3 flex-wrap">
                            <h1 class="text-2xl sm:text-3xl font-bold tracking-tight text-neutral-900 dark:text-neutral-50">
                                {{ transcript.title }}
                            </h1>
                            <UBadge color="primary" variant="subtle" class="shrink-0">
                                {{ transcript.language || 'Unknown language' }}
                            </UBadge>
                        </div>
                        <p class="text-sm sm:text-base text-neutral-500 dark:text-neutral-400">
                            {{ transcript.description || 'No description available.' }}
                        </p>
                    </div>
                </div>

                <USeparator class="my-4 sm:my-6" />

                <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 sm:gap-4">
                    <UCard variant="soft" :ui="{ body: 'p-3 sm:p-4' }">
                        <div class="space-y-0.5">
                            <p class="text-xs text-neutral-500 font-medium uppercase tracking-wider">Filename</p>
                            <p class="text-sm font-semibold break-all text-neutral-800 dark:text-neutral-200">{{ transcript.filename }}</p>
                        </div>
                    </UCard>

                    <UCard variant="soft" :ui="{ body: 'p-3 sm:p-4' }">
                        <div class="space-y-0.5">
                            <p class="text-xs text-neutral-500 font-medium uppercase tracking-wider">Created</p>
                            <p class="text-sm font-semibold text-neutral-800 dark:text-neutral-200">{{ formattedCreatedAt }}</p>
                        </div>
                    </UCard>

                    <UCard variant="soft" :ui="{ body: 'p-3 sm:p-4' }">
                        <div class="space-y-0.5">
                            <p class="text-xs text-neutral-500 font-medium uppercase tracking-wider">Updated</p>
                            <p class="text-sm font-semibold text-neutral-800 dark:text-neutral-200">{{ formattedUpdatedAt }}</p>
                        </div>
                    </UCard>

                    <UCard variant="soft" :ui="{ body: 'p-3 sm:p-4' }">
                        <div class="space-y-0.5">
                            <p class="text-xs text-neutral-500 font-medium uppercase tracking-wider">Lines</p>
                            <p class="text-sm font-semibold text-neutral-800 dark:text-neutral-200">{{ transcriptLines.length }}</p>
                        </div>
                    </UCard>

                    <UCard variant="soft" :ui="{ body: 'p-3 sm:p-4' }">
                        <div class="space-y-0.5">
                            <p class="text-xs text-neutral-500 font-medium uppercase tracking-wider">Status</p>
                            <TranscriptStatusBadge :status="transcript.status" :error-message="transcript.error_message" />
                        </div>
                    </UCard>
                </div>
            </UCard>
        </div>

        <div class="flex-1 flex flex-col min-h-100 md:min-h-0">
            <UTabs
                   v-model="activeTab"
                   :items="items"
                   class="flex-1 flex flex-col min-h-0"
                   :ui="{ content: 'flex-1 flex flex-col min-h-0' }">

                <template #summary>
                    <UCard class="flex-1 flex flex-col min-h-0" :ui="{ root: 'flex-1 flex flex-col min-h-0', body: 'flex-1 flex flex-col min-h-0 p-4 sm:p-6' }">
                        <div class="prose dark:prose-invert max-w-none overflow-y-auto flex-1 text-sm sm:text-base">
                            <p class="leading-relaxed">
                                {{ transcript.summary?.summary_text || 'No summary available.' }}
                            </p>
                        </div>
                    </UCard>
                </template>

                <template #transcript>
                    <UCard class="flex-1 flex flex-col min-h-0" :ui="{ root: 'flex-1 flex flex-col min-h-0', body: 'flex-1 flex flex-col min-h-0 p-3 sm:p-4' }">
                        <div class="flex-1 flex flex-col min-h-0 space-y-3 sm:space-y-4">

                            <div class="shrink-0 flex flex-col sm:flex-row gap-3 sm:items-center sm:justify-between">
                                <UInput
                                        v-model="search"
                                        icon="i-heroicons-magnifying-glass"
                                        placeholder="Search transcript..."
                                        class="w-full sm:max-w-md"
                                        size="md" />

                                <UBadge color="neutral" variant="soft" class="self-start sm:self-auto">
                                    {{ filteredLines.length }} results
                                </UBadge>
                            </div>

                            <div class="flex-1 min-h-0 border border-neutral-200 dark:border-neutral-800 rounded-lg overflow-hidden">
                                <div class="h-full overflow-y-auto divide-y divide-neutral-200 dark:divide-neutral-800">
                                    <div
                                         v-for="line in filteredLines"
                                         :key="line.id"
                                         class="flex gap-3 sm:gap-4 p-3 sm:p-4 hover:bg-neutral-50 dark:hover:bg-neutral-900 transition-colors">
                                        <div class="text-xs text-neutral-400 w-10 sm:w-12 shrink-0 text-right pt-1 font-mono">
                                            {{ line.id }}
                                        </div>
                                        <p class="text-sm sm:text-base text-neutral-800 dark:text-neutral-200 leading-relaxed whitespace-pre-wrap wrap-break-word">
                                            {{ line.text }}
                                        </p>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </UCard>
                </template>

                <template #raw>
                    <UCard class="flex-1 flex flex-col min-h-0" :ui="{ root: 'flex-1 flex flex-col min-h-0', body: 'flex-1 flex flex-col min-h-0 p-0' }">
                        <pre class="flex-1 p-4 sm:p-6 text-xs sm:text-sm whitespace-pre-wrap wrap-break-word overflow-y-auto bg-neutral-50 dark:bg-neutral-900 text-neutral-800 dark:text-neutral-200 font-mono rounded-lg">
{{ transcript.raw_text }}
</pre>
                    </UCard>
                </template>
            </UTabs>
        </div>
    </div>
</template>