<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { documentsApi, providersApi } from '@/api'
import type { DocumentStatus, Provider, ProviderDocument } from '@/api/types'
import { useAuthStore } from '@/stores/auth'
import { useApiError } from '@/composables/useApiError'
import StatusBadge from '@/components/StatusBadge.vue'

const { t } = useI18n()
const auth = useAuthStore()
const { message } = useApiError()

const loading = ref(true)
const error = ref<string | null>(null)

// Provider user
const provider = ref<Provider | null>(null)
const documents = ref<ProviderDocument[]>([])
const counts = computed(() => {
  const result: Record<DocumentStatus, number> = { PendingReview: 0, Approved: 0, Rejected: 0 }
  for (const doc of documents.value) result[doc.status]++
  return result
})

// Super user
const pendingReviews = ref(0)
const pendingProviders = ref(0)

onMounted(async () => {
  try {
    if (auth.isSuperUser) {
      const [pending, providers] = await Promise.all([
        documentsApi.pending(),
        providersApi.list({ status: 'Pending', pageSize: 1 }),
      ])
      pendingReviews.value = pending.length
      pendingProviders.value = providers.total
    } else if (auth.user?.providerId) {
      const [p, docs] = await Promise.all([providersApi.mine(), documentsApi.list(auth.user.providerId)])
      provider.value = p
      documents.value = docs
    }
  } catch (e) {
    error.value = message(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div>
    <div class="page-header">
      <h1>{{ t('dashboard.welcome', { name: auth.user?.fullName ?? '' }) }}</h1>
    </div>

    <p v-if="loading" class="muted">{{ t('common.loading') }}</p>
    <p v-else-if="error" class="alert alert-error">{{ error }}</p>

    <!-- Markovations super user -->
    <div v-else-if="auth.isSuperUser" class="grid-2">
      <section class="card">
        <h2>{{ t('dashboard.pendingReviews') }}</h2>
        <p class="stat">{{ pendingReviews }}</p>
        <RouterLink :to="{ name: 'admin-review' }" class="btn btn-secondary">{{ t('dashboard.goToQueue') }}</RouterLink>
      </section>
      <section class="card">
        <h2>{{ t('dashboard.providersPending') }}</h2>
        <p class="stat">{{ pendingProviders }}</p>
        <RouterLink :to="{ name: 'admin-providers' }" class="btn btn-secondary">{{ t('dashboard.goToProviders') }}</RouterLink>
      </section>
    </div>

    <!-- Provider user -->
    <div v-else-if="provider" class="grid-2">
      <section class="card">
        <div class="row between">
          <h2>{{ t('dashboard.statusTitle') }}</h2>
          <StatusBadge :status="provider.status" />
        </div>
        <p class="company">{{ provider.legalName }} <span class="muted">· {{ provider.taxId }}</span></p>
        <p class="muted">{{ t(`dashboard.statusHelp.${provider.status}`) }}</p>
        <RouterLink :to="{ name: 'my-company' }" class="btn btn-secondary">{{ t('dashboard.completeProfile') }}</RouterLink>
      </section>
      <section class="card">
        <h2>{{ t('dashboard.documentsTitle') }}</h2>
        <ul class="counts">
          <li v-for="(n, status) in counts" :key="status">
            <span class="stat">{{ n }}</span>
            <span class="muted">{{ t(`documents.counts.${status}`) }}</span>
          </li>
        </ul>
        <RouterLink :to="{ name: 'my-documents' }" class="btn btn-secondary">{{ t('dashboard.manageDocuments') }}</RouterLink>
      </section>
    </div>
  </div>
</template>

<style scoped>
.between {
  justify-content: space-between;
}
.company {
  font-weight: 600;
  margin: 0.25rem 0;
}
.counts {
  list-style: none;
  padding: 0;
  margin: 0.5rem 0 1rem;
  display: flex;
  gap: 1.75rem;
}
.counts li {
  display: flex;
  flex-direction: column;
}
.card .stat {
  margin: 0.25rem 0 0.75rem;
}
.counts .stat {
  margin: 0;
}
</style>
