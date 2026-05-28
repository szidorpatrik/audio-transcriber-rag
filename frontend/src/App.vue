<script setup lang="ts">
import { en } from '@nuxt/ui/locale'
import { useApiErrorNotifier } from '@composables/useApiErrorNotifier'

useApiErrorNotifier()
</script>

<<template>
    <UApp :locale="en">
        <div class="min-h-screen md:h-screen w-full md:fixed md:overflow-hidden bg-neutral-50 dark:bg-neutral-950 flex flex-col">
            <UContainer class="flex-1 w-full flex flex-col p-4 sm:p-6 md:p-8 gap-4 sm:gap-6 min-h-0 md:overflow-hidden">
                <router-view />
            </UContainer>
        </div>
    </UApp>
</template>