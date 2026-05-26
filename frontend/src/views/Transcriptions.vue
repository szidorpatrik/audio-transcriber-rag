<script setup lang="ts">
import { transcriptService } from '@services/transcriptService';
import type { TranscriptResponse } from '@types';
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';

const transcripts = ref<TranscriptResponse[]>([]);
const router = useRouter();

const actions = ref<{
    title: string,
    language: string,
    filename: string,
    description: string,
    icon: string,
    to: string
}[]>([]);

onMounted(async () => {
    const response = await transcriptService.getTranscripts();
    
    if (!response.data) {
        console.warn('No transcriptions found');
        return;
    }

    transcripts.value.push(...response.data);

    transcripts.value.forEach(x => {
        const createdAt = new Date(x.created_at);
        actions.value.push({
            title: x.title,
            language: x.language,
            filename: x.filename,
            description: `Created at ${createdAt.toLocaleDateString()} ${createdAt.toLocaleTimeString()}`,
            icon: 'i-lucide-file-text',
            to: `/transcriptions/${x.id}`
        })
    })
});
const navigate = (path: string) => {
    router.push(path)
}
</script>

<template>
    <section class="space-y-6">
        <header>
            <h1 class="text-4xl font-bold">
                Transcriptions
            </h1>
        </header>

        <div
             v-if="transcripts.length === 0"
             class="text-muted">
            No transcriptions found.
        </div>

        <div
             v-else
             class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-6">
            <UCard
                   v-for="transcript in transcripts"
                   :key="transcript.id"
                   class="cursor-pointer transition-all duration-200 hover:scale-[1.01] hover:shadow-xl"
                   @click="navigate(transcript.id)">
                <div class="flex gap-4">
                    <div
                         class="flex size-12 items-center justify-center rounded-xl bg-primary/10 shrink-0">
                        <UIcon
                               name="i-lucide-file-text"
                               class="text-2xl text-primary" />
                    </div>

                    <div class="min-w-0 space-y-2">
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
                    </div>
                </div>
            </UCard>
        </div>
    </section>
</template>