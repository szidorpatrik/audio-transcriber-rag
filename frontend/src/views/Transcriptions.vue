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
    description: string,
    icon: string,
    to: string
}[]>([]);

onMounted(async () => {
    const response = await transcriptService.getTranscriptions();
    
    if (!response.data) {
        console.warn('No transcriptions found');
        return;
    }

    transcripts.value.push(...response.data);

    transcripts.value.forEach(x => {
        const createdAt = new Date(x.created_at);
        actions.value.push({
            title: x.filename,
            language: x.language,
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
    <h1 class="text-4xl font-bold">
        Transcriptions
    </h1>

    <template v-if="transcripts.length === 0">
        <div class="text-muted mt-4">
            No transcriptions found.
        </div>
    </template>

    <template v-else>
        <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-6 w-full">
            <UCard
                   v-for="action in actions"
                   :key="action.title"
                   class="cursor-pointer hover:scale-101 hover:shadow-xl transition-all duration-200"
                   @click="navigate(action.to)">
                <div class="flex items-center gap-4">
                    <div
                         class="w-12 h-12 rounded-xl bg-primary/10 flex items-center justify-center">
                        <UIcon
                               :name="action.icon"
                               class="text-2xl text-primary" />
                    </div>

                    <div>
                        <h2 class="text-xl font-semibold">
                            {{ action.title }}
                        </h2>

                        <p class="text-sm text-muted">
                            Language: {{ action.language }}
                        </p>

                        <p class="text-sm text-muted">
                            {{ action.description }}
                        </p>
                    </div>
                </div>
            </UCard>
        </div>
    </template>


</template>