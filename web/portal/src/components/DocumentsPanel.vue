<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { documentsApi } from '@/api'
import { documentTypes, type DocumentType, type ProviderDocument } from '@/api/types'
import { useApiError } from '@/composables/useApiError'
import { formatSize, parseDateOnly, saveBlob } from '@/composables/format'
import StatusBadge from './StatusBadge.vue'
import FormField from './FormField.vue'

const props = defineProps<{
  providerId: string
  /** Markovations super user: can approve or reject. */
  canReview?: boolean
}>()

const { t, d } = useI18n()
const { message } = useApiError()

const documents = ref<ProviderDocument[]>([])
const loading = ref(true)
const error = ref<string | null>(null)
const notice = ref<string | null>(null)

// Upload form
const fileInput = ref<HTMLInputElement | null>(null)
const file = ref<File | null>(null)
const documentType = ref<DocumentType>('TaxRegistration')
const expiresOn = ref('')
const uploading = ref(false)

// Review
const comments = ref<Record<string, string>>({})
const busyId = ref<string | null>(null)

async function load() {
  loading.value = true
  error.value = null
  try {
    documents.value = await documentsApi.list(props.providerId)
  } catch (e) {
    error.value = message(e)
  } finally {
    loading.value = false
  }
}

function onFileChange(event: Event) {
  file.value = (event.target as HTMLInputElement).files?.[0] ?? null
}

async function upload() {
  if (!file.value) return
  uploading.value = true
  error.value = null
  notice.value = null
  try {
    const created = await documentsApi.upload(props.providerId, file.value, documentType.value, expiresOn.value || null)
    documents.value = [created, ...documents.value]
    notice.value = t('documents.uploaded')
    file.value = null
    expiresOn.value = ''
    if (fileInput.value) fileInput.value.value = ''
  } catch (e) {
    error.value = message(e)
  } finally {
    uploading.value = false
  }
}

async function download(doc: ProviderDocument) {
  try {
    saveBlob(await documentsApi.download(doc.id), doc.fileName)
  } catch (e) {
    error.value = message(e)
  }
}

async function remove(doc: ProviderDocument) {
  if (!confirm(t('documents.confirmDelete'))) return
  busyId.value = doc.id
  try {
    await documentsApi.remove(doc.id)
    documents.value = documents.value.filter((x) => x.id !== doc.id)
  } catch (e) {
    error.value = message(e)
  } finally {
    busyId.value = null
  }
}

async function review(doc: ProviderDocument, status: 'Approved' | 'Rejected') {
  busyId.value = doc.id
  error.value = null
  try {
    const updated = await documentsApi.review(doc.id, status, comments.value[doc.id]?.trim() || null)
    documents.value = documents.value.map((x) => (x.id === doc.id ? updated : x))
    notice.value = t('admin.review.reviewed')
  } catch (e) {
    error.value = message(e)
  } finally {
    busyId.value = null
  }
}

onMounted(load)
watch(() => props.providerId, load)
</script>

<template>
  <div class="stack">
    <form class="card" @submit.prevent="upload">
      <h2>{{ t('documents.upload') }}</h2>
      <div class="grid-2">
        <FormField v-slot="{ id }" :label="t('documents.type')">
          <select :id="id" v-model="documentType">
            <option v-for="type in documentTypes" :key="type" :value="type">{{ t(`documents.types.${type}`) }}</option>
          </select>
        </FormField>
        <FormField v-slot="{ id }" :label="t('documents.expiresOn')" optional>
          <input :id="id" v-model="expiresOn" type="date" />
        </FormField>
        <FormField v-slot="{ id }" :label="t('documents.file')" :hint="t('documents.fileHelp')">
          <input :id="id" ref="fileInput" type="file" accept=".pdf,.png,.jpg,.jpeg" required @change="onFileChange" />
        </FormField>
      </div>
      <div class="form-actions">
        <button class="btn btn-primary" type="submit" :disabled="!file || uploading">
          {{ uploading ? t('documents.uploading') : t('documents.upload') }}
        </button>
      </div>
    </form>

    <p v-if="error" class="alert alert-error" role="alert">{{ error }}</p>
    <p v-if="notice" class="alert alert-success" role="status">{{ notice }}</p>

    <div class="card">
      <h2>{{ t('documents.title') }}</h2>
      <p v-if="loading" class="muted">{{ t('common.loading') }}</p>
      <p v-else-if="documents.length === 0" class="empty">{{ t('documents.empty') }}</p>
      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>{{ t('documents.type') }}</th>
              <th>{{ t('documents.file') }}</th>
              <th>{{ t('documents.expiresOn') }}</th>
              <th>{{ t('documents.uploadedOn') }}</th>
              <th>{{ t('provider.status') }}</th>
              <th>{{ t('common.actions') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="doc in documents" :key="doc.id">
              <td>{{ t(`documents.types.${doc.documentType}`) }}</td>
              <td>
                <button type="button" class="btn-link" @click="download(doc)">{{ doc.fileName }}</button>
                <div class="muted small">{{ formatSize(doc.sizeBytes) }}</div>
              </td>
              <td class="nowrap">{{ doc.expiresOn ? d(parseDateOnly(doc.expiresOn), 'short') : t('common.none') }}</td>
              <td class="nowrap">{{ d(new Date(doc.uploadedUtc), 'short') }}</td>
              <td>
                <StatusBadge :status="doc.status" />
                <div v-if="doc.reviewComment" class="muted small comment">{{ doc.reviewComment }}</div>
              </td>
              <td>
                <div v-if="canReview && doc.status === 'PendingReview'" class="review">
                  <input
                    v-model="comments[doc.id]"
                    type="text"
                    class="comment-input"
                    :placeholder="t('admin.review.commentPlaceholder')"
                  />
                  <div class="row">
                    <button type="button" class="btn btn-success btn-sm" :disabled="busyId === doc.id" @click="review(doc, 'Approved')">
                      {{ t('admin.review.approve') }}
                    </button>
                    <button type="button" class="btn btn-danger btn-sm" :disabled="busyId === doc.id" @click="review(doc, 'Rejected')">
                      {{ t('admin.review.reject') }}
                    </button>
                  </div>
                </div>
                <button
                  v-if="canReview || doc.status !== 'Approved'"
                  type="button"
                  class="btn btn-danger btn-sm"
                  :disabled="busyId === doc.id"
                  @click="remove(doc)"
                >
                  {{ t('common.delete') }}
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<style scoped>
.review {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
  margin-bottom: 0.4rem;
  min-width: 220px;
}
.comment-input {
  padding: 0.3rem 0.5rem;
  font-size: 0.85rem;
}
.comment {
  max-width: 28ch;
  margin-top: 0.2rem;
}
</style>
