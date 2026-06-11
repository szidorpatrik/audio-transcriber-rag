<script setup lang="ts">
import { onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useTranscriptStore } from '@stores/transcriptStore';

const router = useRouter();
const transcriptStore = useTranscriptStore();

const navigate = (path: string) => {
    router.push(path)
}

onMounted(async () => {
    await transcriptStore.loadTranscripts();
});
</script>

<template>
    <section class="space-y-6">
        <header>
            <h1 class="text-4xl font-bold">
                Transcripts
            </h1>
        </header>

        <div
             v-if="transcriptStore.transcriptListItems.length === 0"
             class="text-muted">
            No transcripts found.
        </div>

        <div
             v-else
             class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-6">
            <UCard
                   v-for="transcript in transcriptStore.transcriptListItems"
                   :key="transcript.id"
                   class="cursor-pointer transition-all duration-200 hover:scale-[1.01] hover:shadow-xl"
                   @click="navigate(`/transcripts/${transcript.id}`)">
                <div class="flex gap-4">
                    <div
                         class="flex size-12 items-center justify-center rounded-xl bg-primary/10 shrink-0">
                        <UIcon
                               name="i-lucide-file-text"
                               class="text-2xl text-primary" />
                    </div>

                    <div class="min-w-0 space-y-2 flex-1">
                        <div>
                            <h2 class="text-xl font-semibold truncate">
                                {{ transcript.title }}
                            </h2>

                            <p class="text-sm text-muted">
                                {{ transcript.description || "No description available." }}
                            </p>
                        </div>

                        <div class="text-sm text-muted space-y-1">
                            <p>
                                <span class="font-medium text-default">
                                    Language:
                                </span>
                                {{ transcript.language }}
                            </p>

                            <p class="truncate">
                                <span class="font-medium text-default">
                                    Filename:
                                </span>
                                {{ transcript.filename }}
                            </p>
                        </div>

                        <div class="pt-2">
                            <TranscriptStatusBadge :status="transcript.status" />
                        </div>
                    </div>
                </div>
            </UCard>
        </div>
    </section>
</template>