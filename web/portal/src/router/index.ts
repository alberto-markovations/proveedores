import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AppLayout from '@/layouts/AppLayout.vue'

declare module 'vue-router' {
  interface RouteMeta {
    public?: boolean
    superUser?: boolean
    providerUser?: boolean
  }
}

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/login', name: 'login', component: () => import('@/views/LoginView.vue'), meta: { public: true } },
    {
      path: '/',
      component: AppLayout,
      children: [
        { path: '', name: 'dashboard', component: () => import('@/views/DashboardView.vue') },
        { path: 'password', name: 'change-password', component: () => import('@/views/ChangePasswordView.vue') },

        // Provider users
        {
          path: 'company',
          name: 'my-company',
          component: () => import('@/views/provider/MyCompanyView.vue'),
          meta: { providerUser: true },
        },
        {
          path: 'documents',
          name: 'my-documents',
          component: () => import('@/views/provider/MyDocumentsView.vue'),
          meta: { providerUser: true },
        },

        // Markovations super users
        {
          path: 'admin/providers',
          name: 'admin-providers',
          component: () => import('@/views/admin/ProvidersView.vue'),
          meta: { superUser: true },
        },
        {
          path: 'admin/providers/new',
          name: 'admin-provider-new',
          component: () => import('@/views/admin/ProviderCreateView.vue'),
          meta: { superUser: true },
        },
        {
          path: 'admin/providers/:id',
          name: 'admin-provider-detail',
          component: () => import('@/views/admin/ProviderDetailView.vue'),
          props: true,
          meta: { superUser: true },
        },
        {
          path: 'admin/review',
          name: 'admin-review',
          component: () => import('@/views/admin/ReviewQueueView.vue'),
          meta: { superUser: true },
        },
      ],
    },
    { path: '/:pathMatch(.*)*', name: 'not-found', component: () => import('@/views/NotFoundView.vue'), meta: { public: true } },
  ],
})

router.beforeEach((to) => {
  const auth = useAuthStore()

  if (to.meta.public) {
    return to.name === 'login' && auth.isAuthenticated ? { name: 'dashboard' } : true
  }
  if (!auth.isAuthenticated) {
    auth.logout()
    return { name: 'login', query: { redirect: to.fullPath } }
  }
  // Temporary passwords must be changed before anything else.
  if (auth.mustChangePassword && to.name !== 'change-password') {
    return { name: 'change-password' }
  }
  if (to.meta.superUser && !auth.isSuperUser) return { name: 'dashboard' }
  if (to.meta.providerUser && auth.isSuperUser) return { name: 'dashboard' }
  return true
})

export default router
