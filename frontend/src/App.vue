<script setup lang="ts">
import { en } from '@nuxt/ui/locale'
import { useApiErrorNotifier } from '@composables/useApiErrorNotifier'

useApiErrorNotifier()
</script>

<template>
    <UApp :locale="en">
        <div class="h-screen w-screen overflow-y-auto fixed bg-neutral-50 dark:bg-neutral-950">
            <UContainer class="flex flex-col p-8 gap-8">
                <router-view />
            </UContainer>
        </div>
    </UApp>
</template>