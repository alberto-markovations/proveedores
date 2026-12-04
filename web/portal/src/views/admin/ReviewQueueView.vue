<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { documentsApi, providersApi } from '@/api'
import type { ProviderDocument } from '@/api/types'
import { useApiError } from '@/composables/useApiError'
import { formatSize, parseDateOnly, saveBlob } from '@/composables/format'

const { t, d } = useI18n()
const { message } = useApiError()

const documents = ref<ProviderDocument[]>([])
const providerNames = ref<Record<string, string>>({})
const comments = ref<Record<string, string>>({})
const loading = ref(true)
const busyId = ref<string | null>(null)
const error = ref<string | null>(null)
const notice = ref<string | null>(null)

async function load() {
  loading.value = true
  error.value = null
  try {
    documents.value = await documentsApi.pending()
    const ids = [...new Set(documents.value.map((x) => x.providerId))].filter((id) => !providerNames.value[id])
    const providers = await Promise.all(ids.map((id) => providersApi.get(id).catch(() => null)))
    for (const p of providers) if (p) providerNames.value[p.id] = p.legalName
  } catch (e) {
    error.value = message(e)
  } finally {
    loading.value = false
  }
}

async function download(doc: ProviderDocument) {
  try {
    saveBlob(await documentsApi.download(doc.id), doc.fileName)
  } catch (e) {
    error.value = message(e)
  }
}

async function review(doc: ProviderDocument, status: 'Approved' | 'Rejected') {
  busyId.value = doc.id
  error.value = null
  notice.value = null
  try {
    await documentsApi.review(doc.id, status, comments.value[doc.id]?.trim() || null)
    documents.value = documents.value.filter((x) => x.id !== doc.id)
    notice.value = t('admin.review.reviewed')
  } catch (e) {
    error.value = message(e)
  } finally {
    busyId.value = null
  }
}

onMounted(load)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>{{ t('admin.review.title') }}</h1>
    </div>

    <p v-if="error" class="alert alert-error spaced" role="alert">{{ error }}</p>
    <p v-if="notice" class="alert alert-success spaced" role="status">{{ notice }}</p>

    <div class="card">
      <p v-if="loading" class="muted">{{ t('common.loading') }}</p>
      <p v-else-if="documents.length === 0" class="empty">{{ t('admin.review.empty') }}</p>
      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>{{ t('admin.review.provider') }}</th>
              <th>{{ t('documents.type') }}</th>
              <th>{{ t('documents.file') }}</th>
              <th>{{ t('documents.expiresOn') }}</th>
              <th>{{ t('documents.uploadedOn') }}</th>
              <th>{{ t('common.actions') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="doc in documents" :key="doc.id">
              <td>
                <RouterLink :to="{ name: 'admin-provider-detail', params: { id: doc.providerId } }">
                  {{ providerNames[doc.providerId] ?? doc.providerId }}
                </RouterLink>
              </td>
              <td>{{ t(`documents.types.${doc.documentType}`) }}</td>
              <td>
                <button type="button" class="btn-link" @click="download(doc)">{{ doc.fileName }}</button>
                <div class="muted small">{{ formatSize(doc.sizeBytes) }}</div>
              </td>
              <td class="nowrap">{{ doc.expiresOn ? d(parseDateOnly(doc.expiresOn), 'short') : t('common.none') }}</td>
              <td class="nowrap">{{ d(new Date(doc.uploadedUtc), 'short') }}</td>
              <td class="review">
                <input v-model="comments[doc.id]" type="text" :placeholder="t('admin.review.commentPlaceholder')" />
                <div class="row">
                  <button type="button" class="btn btn-success btn-sm" :disabled="busyId === doc.id" @click="review(doc, 'Approved')">
                    {{ t('admin.review.approve') }}
                  </button>
                  <button type="button" class="btn btn-danger btn-sm" :disabled="busyId === doc.id" @click="review(doc, 'Rejected')">
                    {{ t('admin.review.reject') }}
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<style scoped>
.spaced {
  margin-bottom: 1rem;
}
.review {
  min-width: 240px;
}
.review input {
  padding: 0.3rem 0.5rem;
  font-size: 0.85rem;
  margin-bottom: 0.4rem;
}
</style>
