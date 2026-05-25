<script setup lang="ts">
import TranscribeFileComponent from '@components/TranscribeFileComponent.vue';

</script>

<template>
    <div class="h-screen w-screen overflow-y-auto">
        <UContainer class="flex flex-col gap-4 pb-8">
            <h1 class="text-4xl font-bold">
                Audio Transcriber DB
            </h1>

            <TranscribeFileComponent />
        </UContainer>
    </div>
</template>