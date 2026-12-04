<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { identityApi, providersApi } from '@/api'
import {
  providerStatuses,
  type AdminUpdateProviderRequest,
  type CreatedUserResponse,
  type Language,
  type Provider,
  type ProviderStatus,
  type User,
} from '@/api/types'
import { useApiError } from '@/composables/useApiError'
import FormField from '@/components/FormField.vue'
import StatusBadge from '@/components/StatusBadge.vue'
import DocumentsPanel from '@/components/DocumentsPanel.vue'
import CredentialsDialog from '@/components/CredentialsDialog.vue'

const props = defineProps<{ id: string }>()
const { t, d } = useI18n()
const { message, fieldErrors } = useApiError()

const provider = ref<Provider | null>(null)
const users = ref<User[]>([])
const loading = ref(true)
const error = ref<string | null>(null)
const notice = ref<string | null>(null)

// Company edit
const editing = ref(false)
const form = reactive<AdminUpdateProviderRequest>({
  legalName: '',
  tradeName: null,
  taxId: '',
  country: 'PE',
  category: null,
  internalNotes: null,
})
const formErrors = ref<Record<string, string>>({})
const saving = ref(false)

// Status
const status = ref<ProviderStatus>('Pending')

// Users
const showAddUser = ref(false)
const newUser = reactive({ fullName: '', email: '', language: 'es' as Language })
const userErrors = ref<Record<string, string>>({})
const credentials = ref<CreatedUserResponse | null>(null)
const busyUserId = ref<string | null>(null)

async function load() {
  loading.value = true
  error.value = null
  try {
    const [p, u] = await Promise.all([providersApi.get(props.id), identityApi.listUsers(props.id)])
    provider.value = p
    status.value = p.status
    users.value = u
  } catch (e) {
    error.value = message(e)
  } finally {
    loading.value = false
  }
}

function startEdit() {
  const p = provider.value!
  Object.assign(form, {
    legalName: p.legalName,
    tradeName: p.tradeName,
    taxId: p.taxId,
    country: p.country,
    category: p.category,
    internalNotes: p.internalNotes,
  })
  formErrors.value = {}
  editing.value = true
}

async function saveCompany() {
  saving.value = true
  error.value = null
  formErrors.value = {}
  try {
    provider.value = await providersApi.update(props.id, { ...form })
    editing.value = false
    notice.value = t('common.saved')
  } catch (e) {
    formErrors.value = fieldErrors(e)
    error.value = message(e)
  } finally {
    saving.value = false
  }
}

async function changeStatus() {
  error.value = null
  try {
    provider.value = await providersApi.changeStatus(props.id, status.value)
    notice.value = t('admin.detail.statusChanged')
  } catch (e) {
    error.value = message(e)
    status.value = provider.value!.status
  }
}

async function addUser() {
  userErrors.value = {}
  error.value = null
  try {
    credentials.value = await identityApi.createProviderUser({ ...newUser, providerId: props.id })
    users.value = [...users.value, credentials.value.user]
    Object.assign(newUser, { fullName: '', email: '', language: 'es' })
    showAddUser.value = false
  } catch (e) {
    userErrors.value = fieldErrors(e)
    error.value = message(e)
  }
}

async function resetPassword(user: User) {
  if (!confirm(t('admin.detail.confirmReset'))) return
  busyUserId.value = user.id
  try {
    credentials.value = await identityApi.resetPassword(user.id)
    users.value = users.value.map((u) => (u.id === user.id ? credentials.value!.user : u))
  } catch (e) {
    error.value = message(e)
  } finally {
    busyUserId.value = null
  }
}

async function toggleActive(user: User) {
  busyUserId.value = user.id
  try {
    const updated = await identityApi.setUserActive(user.id, !user.isActive)
    users.value = users.value.map((u) => (u.id === user.id ? updated : u))
  } catch (e) {
    error.value = message(e)
  } finally {
    busyUserId.value = null
  }
}

onMounted(load)
</script>

<template>
  <div>
    <p v-if="loading" class="muted">{{ t('common.loading') }}</p>
    <p v-else-if="!provider && error" class="alert alert-error">{{ error }}</p>

    <template v-else-if="provider">
      <div class="page-header">
        <div>
          <h1>{{ provider.legalName }}</h1>
          <p class="muted">{{ provider.taxId }} · {{ provider.country }}</p>
        </div>
        <div class="row">
          <StatusBadge :status="provider.status" />
          <RouterLink :to="{ name: 'admin-providers' }" class="btn btn-secondary">{{ t('common.back') }}</RouterLink>
        </div>
      </div>

      <p v-if="error" class="alert alert-error spaced-bottom" role="alert">{{ error }}</p>
      <p v-if="notice" class="alert alert-success spaced-bottom" role="status">{{ notice }}</p>

      <!-- Company -->
      <section class="card">
        <div class="row between">
          <h2>{{ t('provider.sections.company') }}</h2>
          <button v-if="!editing" type="button" class="btn btn-secondary btn-sm" @click="startEdit">
            {{ t('admin.detail.editCompany') }}
          </button>
        </div>

        <form v-if="editing" @submit.prevent="saveCompany">
          <div class="grid-2">
            <FormField v-slot="{ id }" :label="t('provider.legalName')" :error="formErrors.legalName">
              <input :id="id" v-model="form.legalName" required />
            </FormField>
            <FormField v-slot="{ id }" :label="t('provider.tradeName')" optional>
              <input :id="id" v-model="form.tradeName" />
            </FormField>
            <FormField v-slot="{ id }" :label="t('provider.taxId')" :error="formErrors.taxId">
              <input :id="id" v-model="form.taxId" required />
            </FormField>
            <FormField v-slot="{ id }" :label="t('provider.country')" :error="formErrors.country">
              <input :id="id" v-model="form.country" maxlength="2" required />
            </FormField>
            <FormField v-slot="{ id }" :label="t('provider.category')" optional>
              <input :id="id" v-model="form.category" />
            </FormField>
          </div>
          <FormField v-slot="{ id }" class="section" :label="t('provider.internalNotes')" :hint="t('provider.internalNotesHint')" optional>
            <textarea :id="id" v-model="form.internalNotes" rows="3" />
          </FormField>
          <div class="form-actions">
            <button type="button" class="btn btn-secondary" @click="editing = false">{{ t('common.cancel') }}</button>
            <button type="submit" class="btn btn-primary" :disabled="saving">
              {{ saving ? t('common.saving') : t('common.save') }}
            </button>
          </div>
        </form>

        <dl v-else class="details">
          <div><dt>{{ t('provider.tradeName') }}</dt><dd>{{ provider.tradeName ?? t('common.none') }}</dd></div>
          <div><dt>{{ t('provider.category') }}</dt><dd>{{ provider.category ?? t('common.none') }}</dd></div>
          <div><dt>{{ t('provider.contactName') }}</dt><dd>{{ provider.contactName }}</dd></div>
          <div><dt>{{ t('provider.contactEmail') }}</dt><dd>{{ provider.contactEmail }}</dd></div>
          <div><dt>{{ t('provider.contactPhone') }}</dt><dd>{{ provider.contactPhone ?? t('common.none') }}</dd></div>
          <div><dt>{{ t('provider.address') }}</dt><dd>{{ [provider.address, provider.city].filter(Boolean).join(', ') || t('common.none') }}</dd></div>
          <div><dt>{{ t('provider.bankName') }}</dt><dd>{{ provider.bankName ?? t('common.none') }}</dd></div>
          <div>
            <dt>{{ t('provider.bankAccountNumber') }}</dt>
            <dd>{{ provider.bankAccountNumber ?? t('common.none') }} <span v-if="provider.bankAccountCurrency" class="muted">({{ provider.bankAccountCurrency }})</span></dd>
          </div>
          <div><dt>{{ t('provider.bankInterbankCode') }}</dt><dd>{{ provider.bankInterbankCode ?? t('common.none') }}</dd></div>
          <div class="wide"><dt>{{ t('provider.internalNotes') }}</dt><dd>{{ provider.internalNotes ?? t('common.none') }}</dd></div>
        </dl>
      </section>

      <!-- Status -->
      <section class="card">
        <h2>{{ t('admin.detail.changeStatus') }}</h2>
        <div class="row">
          <select v-model="status" class="status-select" :aria-label="t('provider.status')">
            <option v-for="s in providerStatuses" :key="s" :value="s">{{ t(`provider.statuses.${s}`) }}</option>
          </select>
          <button type="button" class="btn btn-primary" :disabled="status === provider.status" @click="changeStatus">
            {{ t('common.save') }}
          </button>
        </div>
      </section>

      <!-- Users -->
      <section class="card">
        <div class="row between">
          <h2>{{ t('admin.detail.users') }}</h2>
          <button v-if="!showAddUser" type="button" class="btn btn-secondary btn-sm" @click="showAddUser = true">
            + {{ t('admin.detail.addUser') }}
          </button>
        </div>

        <form v-if="showAddUser" class="add-user" @submit.prevent="addUser">
          <div class="grid-2">
            <FormField v-slot="{ id }" :label="t('admin.create.userFullName')" :error="userErrors.fullName">
              <input :id="id" v-model="newUser.fullName" required />
            </FormField>
            <FormField v-slot="{ id }" :label="t('admin.create.userEmail')" :error="userErrors.email">
              <input :id="id" v-model="newUser.email" type="email" required />
            </FormField>
            <FormField v-slot="{ id }" :label="t('admin.create.userLanguage')">
              <select :id="id" v-model="newUser.language">
                <option value="es">Español</option>
                <option value="en">English</option>
              </select>
            </FormField>
          </div>
          <div class="form-actions">
            <button type="button" class="btn btn-secondary" @click="showAddUser = false">{{ t('common.cancel') }}</button>
            <button type="submit" class="btn btn-primary">{{ t('common.create') }}</button>
          </div>
        </form>

        <p v-if="users.length === 0" class="empty">{{ t('admin.detail.noUsers') }}</p>
        <div v-else class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ t('admin.create.userFullName') }}</th>
                <th>{{ t('admin.create.userEmail') }}</th>
                <th>{{ t('admin.detail.lastLogin') }}</th>
                <th>{{ t('provider.status') }}</th>
                <th>{{ t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="u in users" :key="u.id">
                <td>{{ u.fullName }}</td>
                <td>{{ u.email }}</td>
                <td class="nowrap">{{ u.lastLoginUtc ? d(new Date(u.lastLoginUtc), 'long') : t('admin.detail.never') }}</td>
                <td>
                  <span class="badge" :class="u.isActive ? 'badge-success' : ''">
                    {{ u.isActive ? t('admin.detail.active') : t('admin.detail.inactive') }}
                  </span>
                  <div v-if="u.mustChangePassword" class="muted small">{{ t('admin.detail.mustChangePassword') }}</div>
                </td>
                <td class="row">
                  <button type="button" class="btn btn-secondary btn-sm" :disabled="busyUserId === u.id" @click="resetPassword(u)">
                    {{ t('admin.detail.resetPassword') }}
                  </button>
                  <button
                    type="button"
                    class="btn btn-sm"
                    :class="u.isActive ? 'btn-danger' : 'btn-secondary'"
                    :disabled="busyUserId === u.id"
                    @click="toggleActive(u)"
                  >
                    {{ u.isActive ? t('admin.detail.deactivate') : t('admin.detail.activate') }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- Documents -->
      <div class="documents">
        <DocumentsPanel :provider-id="provider.id" can-review />
      </div>
    </template>

    <CredentialsDialog
      v-if="credentials"
      :email="credentials.user.email"
      :temporary-password="credentials.temporaryPassword"
      @close="credentials = null"
    />
  </div>
</template>

<style scoped>
.between {
  justify-content: space-between;
  margin-bottom: 0.75rem;
}
.spaced-bottom {
  margin-bottom: 1rem;
}
.section {
  margin-top: 1rem;
}
.details {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 0.9rem 1.5rem;
  margin: 0;
}
.details .wide {
  grid-column: 1 / -1;
}
.details dt {
  font-size: 0.8rem;
  color: var(--text-muted);
  font-weight: 600;
}
.details dd {
  margin: 0.15rem 0 0;
  white-space: pre-line;
}
.status-select {
  width: auto;
  min-width: 200px;
}
.add-user {
  border: 1px dashed var(--border);
  border-radius: var(--radius);
  padding: 1rem;
  margin-bottom: 1rem;
}
.documents {
  margin-top: 1.25rem;
}
</style>
