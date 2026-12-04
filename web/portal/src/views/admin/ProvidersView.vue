<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { providersApi } from '@/api'
import { providerStatuses, type PagedResult, type ProviderStatus, type ProviderSummary } from '@/api/types'
import { useApiError } from '@/composables/useApiError'
import StatusBadge from '@/components/StatusBadge.vue'

const { t, d } = useI18n()
const { message } = useApiError()

const search = ref('')
const status = ref<ProviderStatus | ''>('')
const page = ref(1)
const result = ref<PagedResult<ProviderSummary> | null>(null)
const loading = ref(false)
const error = ref<string | null>(null)

const pages = computed(() => (result.value ? Math.max(1, Math.ceil(result.value.total / result.value.pageSize)) : 1))

async function load() {
  loading.value = true
  error.value = null
  try {
    result.value = await providersApi.list({ search: search.value.trim(), status: status.value, page: page.value })
  } catch (e) {
    error.value = message(e)
  } finally {
    loading.value = false
  }
}

function applyFilters() {
  page.value = 1
  load()
}

watch(status, applyFilters)
watch(page, load)
onMounted(load)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>{{ t('admin.providers.title') }}</h1>
      <RouterLink :to="{ name: 'admin-provider-new' }" class="btn btn-primary">+ {{ t('admin.providers.new') }}</RouterLink>
    </div>

    <form class="toolbar" @submit.prevent="applyFilters">
      <div class="field grow">
        <label for="search">{{ t('common.search') }}</label>
        <input id="search" v-model="search" type="search" :placeholder="t('admin.providers.searchPlaceholder')" />
      </div>
      <div class="field">
        <label for="status">{{ t('provider.status') }}</label>
        <select id="status" v-model="status">
          <option value="">{{ t('common.all') }}</option>
          <option v-for="s in providerStatuses" :key="s" :value="s">{{ t(`provider.statuses.${s}`) }}</option>
        </select>
      </div>
      <button type="submit" class="btn btn-secondary">{{ t('common.search') }}</button>
    </form>

    <p v-if="error" class="alert alert-error">{{ error }}</p>

    <div class="card">
      <p v-if="loading && !result" class="muted">{{ t('common.loading') }}</p>
      <p v-else-if="result && result.items.length === 0" class="empty">{{ t('admin.providers.empty') }}</p>
      <template v-else-if="result">
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ t('provider.legalName') }}</th>
                <th>{{ t('provider.taxId') }}</th>
                <th>{{ t('provider.country') }}</th>
                <th>{{ t('provider.status') }}</th>
                <th>{{ t('provider.createdUtc') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="p in result.items" :key="p.id">
                <td>
                  <RouterLink :to="{ name: 'admin-provider-detail', params: { id: p.id } }">{{ p.legalName }}</RouterLink>
                  <div v-if="p.tradeName" class="muted small">{{ p.tradeName }}</div>
                </td>
                <td>{{ p.taxId }}</td>
                <td>{{ p.country }}</td>
                <td><StatusBadge :status="p.status" /></td>
                <td class="nowrap">{{ d(new Date(p.createdUtc), 'short') }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        <div class="pager">
          <span class="muted small">{{ t('common.results', result.total) }}</span>
          <div class="row">
            <button class="btn btn-secondary btn-sm" :disabled="page <= 1" @click="page--">{{ t('common.previous') }}</button>
            <span class="small">{{ t('common.pageOf', { page, pages }) }}</span>
            <button class="btn btn-secondary btn-sm" :disabled="page >= pages" @click="page++">{{ t('common.next') }}</button>
          </div>
        </div>
      </template>
    </div>
  </div>
</template>

<style scoped>
.grow {
  flex: 1;
  min-width: 240px;
}
.pager {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-top: 1rem;
}
</style>
