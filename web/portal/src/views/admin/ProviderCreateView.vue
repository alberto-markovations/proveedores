<script setup lang="ts">
import { reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { identityApi, providersApi } from '@/api'
import type { CreatedUserResponse, CreateProviderRequest, Language } from '@/api/types'
import { useApiError } from '@/composables/useApiError'
import FormField from '@/components/FormField.vue'
import CredentialsDialog from '@/components/CredentialsDialog.vue'

const { t } = useI18n()
const router = useRouter()
const { message, fieldErrors } = useApiError()

const form = reactive<CreateProviderRequest>({
  legalName: '',
  tradeName: null,
  taxId: '',
  country: 'PE',
  category: null,
  contactName: '',
  contactEmail: '',
  contactPhone: null,
  internalNotes: null,
})
const user = reactive({ fullName: '', email: '', language: 'es' as Language })
const sameAsContact = ref(true)

watch(
  () => [form.contactName, form.contactEmail, sameAsContact.value] as const,
  ([name, email, same]) => {
    if (same) {
      user.fullName = name
      user.email = email
    }
  },
)

const saving = ref(false)
const error = ref<string | null>(null)
const errors = ref<Record<string, string>>({})
const credentials = ref<CreatedUserResponse | null>(null)
const createdProviderId = ref<string | null>(null)

async function submit() {
  saving.value = true
  error.value = null
  errors.value = {}

  try {
    // 1. Company (Providers service). Skipped on retry if it already succeeded.
    if (!createdProviderId.value) {
      const provider = await providersApi.create({ ...form })
      createdProviderId.value = provider.id
    }
  } catch (e) {
    errors.value = fieldErrors(e)
    error.value = message(e)
    saving.value = false
    return
  }

  try {
    // 2. First user account (Identity service), linked to the provider.
    credentials.value = await identityApi.createProviderUser({
      email: user.email,
      fullName: user.fullName,
      providerId: createdProviderId.value!,
      language: user.language,
    })
  } catch (e) {
    const userErrors = fieldErrors(e)
    errors.value = { userEmail: userErrors.email ?? '', userFullName: userErrors.fullName ?? '' }
    error.value = `${t('admin.create.providerCreatedUserFailed')} ${message(e)}`
  } finally {
    saving.value = false
  }
}

function finish() {
  credentials.value = null
  router.push({ name: 'admin-provider-detail', params: { id: createdProviderId.value! } })
}
</script>

<template>
  <div>
    <div class="page-header">
      <div>
        <h1>{{ t('admin.create.title') }}</h1>
        <p class="muted">{{ t('admin.create.intro') }}</p>
      </div>
      <RouterLink :to="{ name: 'admin-providers' }" class="btn btn-secondary">{{ t('common.back') }}</RouterLink>
    </div>

    <form @submit.prevent="submit">
      <fieldset class="card" :disabled="!!createdProviderId">
        <h2>{{ t('provider.sections.company') }}</h2>
        <div class="grid-2">
          <FormField v-slot="{ id }" :label="t('provider.legalName')" :error="errors.legalName">
            <input :id="id" v-model="form.legalName" required />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.tradeName')" optional>
            <input :id="id" v-model="form.tradeName" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.taxId')" :error="errors.taxId">
            <input :id="id" v-model="form.taxId" required inputmode="numeric" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.country')" :error="errors.country">
            <input :id="id" v-model="form.country" maxlength="2" required />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.category')" optional>
            <input :id="id" v-model="form.category" />
          </FormField>
        </div>

        <h2 class="section">{{ t('provider.sections.contact') }}</h2>
        <div class="grid-2">
          <FormField v-slot="{ id }" :label="t('provider.contactName')" :error="errors.contactName">
            <input :id="id" v-model="form.contactName" required />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.contactEmail')" :error="errors.contactEmail">
            <input :id="id" v-model="form.contactEmail" type="email" required />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.contactPhone')" optional>
            <input :id="id" v-model="form.contactPhone" type="tel" />
          </FormField>
        </div>

        <FormField v-slot="{ id }" class="section" :label="t('provider.internalNotes')" :hint="t('provider.internalNotesHint')" optional>
          <textarea :id="id" v-model="form.internalNotes" rows="3" />
        </FormField>
      </fieldset>

      <section class="card">
        <h2>{{ t('admin.create.userSection') }}</h2>
        <label class="check">
          <input v-model="sameAsContact" type="checkbox" />
          {{ t('admin.create.sameAsContact') }}
        </label>
        <div class="grid-2">
          <FormField v-slot="{ id }" :label="t('admin.create.userFullName')" :error="errors.userFullName">
            <input :id="id" v-model="user.fullName" required :readonly="sameAsContact" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('admin.create.userEmail')" :error="errors.userEmail">
            <input :id="id" v-model="user.email" type="email" required :readonly="sameAsContact" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('admin.create.userLanguage')">
            <select :id="id" v-model="user.language">
              <option value="es">Español</option>
              <option value="en">English</option>
            </select>
          </FormField>
        </div>
      </section>

      <p v-if="error" class="alert alert-error spaced" role="alert">{{ error }}</p>

      <div class="form-actions">
        <button class="btn btn-primary" type="submit" :disabled="saving">
          {{ saving ? t('admin.create.creating') : t('admin.create.submit') }}
        </button>
      </div>
    </form>

    <CredentialsDialog
      v-if="credentials"
      :email="credentials.user.email"
      :temporary-password="credentials.temporaryPassword"
      @close="finish"
    />
  </div>
</template>

<style scoped>
fieldset {
  margin: 0;
  min-width: 0;
}
.section {
  margin-top: 1.5rem;
}
.check {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 1rem;
  font-size: 0.92rem;
}
.check input {
  width: auto;
}
.spaced {
  margin-top: 1rem;
}
</style>
