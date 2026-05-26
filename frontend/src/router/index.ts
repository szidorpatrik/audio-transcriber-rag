import { createRouter, createWebHistory } from 'vue-router'
import AppView from '@views/AppView.vue'
import Transcriptions from '@views/Transcriptions.vue'
import TranscriptionsNew from '@views/TranscriptionsNew.vue'
import TranscriptionDetail from '@views/TranscriptionDetail.vue'


const router = createRouter({
    history: createWebHistory(import.meta.env.BASE_URL),
    routes: [
        {
            path: '/',
            name: 'app',
            component: AppView
        },
        {
            path: '/transcriptions',
            name: 'transcriptions',
            component: Transcriptions
        },
        {
            path: '/transcriptions/new',
            name: 'transcriptions-new',
            component: TranscriptionsNew
        },
        {
            path: '/transcriptions/:id',
            name: 'transcriptions-detail',
            component: TranscriptionDetail,
            props: true
        },
    ]
})

export default router
