<script setup lang="ts">
import { useRouter } from 'vue-router'

const router = useRouter()

const actions = [
    {
        title: 'New Transcription',
        description: 'Create a new transcription',
        icon: 'i-lucide-plus',
        to: '/transcriptions/new'
    },
    {
        title: 'Transcriptions',
        description: 'View all transcriptions',
        icon: 'i-lucide-files',
        to: '/transcriptions'
    }
]

const navigate = (path: string) => {
    router.push(path)
}
</script>

<template>
    <div class="flex items-center justify-center">
        <div class="grid grid-cols-1 md:grid-cols-2 gap-6 w-full max-w-3xl">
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
                            {{ action.description }}
                        </p>
                    </div>
                </div>
            </UCard>
        </div>
    </div>
</template>