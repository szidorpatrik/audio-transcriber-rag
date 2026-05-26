<script setup lang="ts">

const rawText = defineModel<string>("rawText")
const cleanedText = defineModel<string>("cleanedText")
</script>

<template>
    <div class="w-full h-full flex flex-col lg:flex-row gap-4 justify-center">
        <UCard v-if="rawText" class="w-full h-full flex flex-col">
            <template #header>
                <h2 class="text-xl font-semibold">
                    Raw Transcript
                </h2>
            </template>

            <div class="flex-1">
                <UTextarea :model-value="rawText" readonly :autoresize="true" class="w-full h-full overflow-y-auto" />
            </div>
        </UCard>

        <UCard v-if="cleanedText" class="w-full h-full flex flex-col">
            <template #header>
                <h2 class="text-xl font-semibold">
                    Cleaned Transcript
                </h2>
            </template>

            <div class="flex-1">
                <UTextarea :model-value="cleanedText" readonly :autoresize="true" class="w-full h-full overflow-y-auto" />
            </div>
        </UCard>
    </div>
</template>