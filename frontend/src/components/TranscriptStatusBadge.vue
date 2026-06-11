<script lang="ts" setup>
import type { TranscriptStatus } from '@types'

interface Props {
    status: TranscriptStatus
    errorMessage?: string | null
}

withDefaults(defineProps<Props>(), {
    errorMessage: null
})

type BadgeColor = 'error' | 'primary' | 'secondary' | 'success' | 'info' | 'warning' | 'neutral' | undefined

const getStatusColor = (status: TranscriptStatus): BadgeColor => {
    const colors: Record<TranscriptStatus, BadgeColor> = {
        PENDING: 'warning',
        PROCESSING: 'info',
        COMPLETED: 'success',
        FAILED: 'error',
    }
    return colors[status]
}

const getStatusIcon = (status: TranscriptStatus): string => {
    const icons: Record<TranscriptStatus, string> = {
        PENDING: 'i-lucide-clock',
        PROCESSING: 'i-lucide-loader-circle',
        COMPLETED: 'i-lucide-check-circle',
        FAILED: 'i-lucide-x-circle',
    }
    return icons[status]
}

const getStatusLabel = (status: TranscriptStatus): string => {
    const labels: Record<TranscriptStatus, string> = {
        PENDING: 'Queued',
        PROCESSING: 'Processing',
        COMPLETED: 'Complete',
        FAILED: 'Failed',
    }
    return labels[status]
}
</script>

<template>
    <div class="space-y-2">
        <div class="flex items-center gap-2">
            <UBadge :color="getStatusColor(status)" variant="subtle" class="flex items-center gap-1">
                <UIcon :name="getStatusIcon(status)" :class="`w-3 h-3 ${status === 'PROCESSING' ? 'animate-spin' : ''}`" />
                {{ getStatusLabel(status) }}
            </UBadge>
        </div>
        <UAlert v-if="errorMessage && status === 'FAILED'" color="error" variant="soft" :title="'Error: ' + errorMessage" />
    </div>
</template>
