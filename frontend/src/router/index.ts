import { createRouter, createWebHistory } from 'vue-router'
import AppView from '@views/AppView.vue'
import Transcripts from '@views/Transcripts.vue'
import TranscriptsNew from '@views/TranscriptsNew.vue'
import TranscriptDetails from '@views/TranscriptDetails.vue'


const router = createRouter({
    history: createWebHistory(import.meta.env.BASE_URL),
    routes: [
        {
            path: '/',
            name: 'app',
            component: AppView
        },
        {
            path: '/transcripts',
            name: 'transcripts',
            component: Transcripts
        },
        {
            path: '/transcripts/new',
            name: 'transcripts-new',
            component: TranscriptsNew
        },
        {
            path: '/transcripts/:id',
            name: 'transcripts-detail',
            component: TranscriptDetails,
            props: true
        },
    ]
})

export default router
