<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { providersApi } from '@/api'
import type { Provider, UpdateProfileRequest } from '@/api/types'
import { useApiError } from '@/composables/useApiError'
import FormField from '@/components/FormField.vue'
import StatusBadge from '@/components/StatusBadge.vue'

const { t } = useI18n()
const { message, fieldErrors } = useApiError()

const provider = ref<Provider | null>(null)
const form = reactive<UpdateProfileRequest>({
  tradeName: null,
  address: null,
  city: null,
  contactName: '',
  contactEmail: '',
  contactPhone: null,
  website: null,
  bankName: null,
  bankAccountNumber: null,
  bankInterbankCode: null,
  bankAccountCurrency: null,
})
const loading = ref(true)
const saving = ref(false)
const error = ref<string | null>(null)
const errors = ref<Record<string, string>>({})
const saved = ref(false)

function fill(p: Provider) {
  provider.value = p
  Object.assign(form, {
    tradeName: p.tradeName,
    address: p.address,
    city: p.city,
    contactName: p.contactName,
    contactEmail: p.contactEmail,
    contactPhone: p.contactPhone,
    website: p.website,
    bankName: p.bankName,
    bankAccountNumber: p.bankAccountNumber,
    bankInterbankCode: p.bankInterbankCode,
    bankAccountCurrency: p.bankAccountCurrency,
  })
}

onMounted(async () => {
  try {
    fill(await providersApi.mine())
  } catch (e) {
    error.value = message(e)
  } finally {
    loading.value = false
  }
})

async function save() {
  saving.value = true
  saved.value = false
  error.value = null
  errors.value = {}
  try {
    fill(await providersApi.updateMine({ ...form }))
    saved.value = true
  } catch (e) {
    errors.value = fieldErrors(e)
    error.value = message(e)
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div>
    <div class="page-header">
      <h1>{{ t('nav.profile') }}</h1>
      <StatusBadge v-if="provider" :status="provider.status" />
    </div>

    <p v-if="loading" class="muted">{{ t('common.loading') }}</p>
    <p v-else-if="!provider && error" class="alert alert-error">{{ error }}</p>

    <form v-else-if="provider" @submit.prevent="save">
      <section class="card">
        <h2>{{ t('provider.sections.company') }}</h2>
        <p class="muted small">{{ t('provider.companyReadOnly') }}</p>
        <div class="grid-2">
          <FormField v-slot="{ id }" :label="t('provider.legalName')">
            <input :id="id" :value="provider.legalName" readonly />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.taxId')">
            <input :id="id" :value="provider.taxId" readonly />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.tradeName')" optional :error="errors.tradeName">
            <input :id="id" v-model="form.tradeName" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.website')" optional :error="errors.website">
            <input :id="id" v-model="form.website" type="url" placeholder="https://" />
          </FormField>
        </div>
      </section>

      <section class="card">
        <h2>{{ t('provider.sections.contact') }}</h2>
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
          <FormField v-slot="{ id }" :label="t('provider.city')" optional>
            <input :id="id" v-model="form.city" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.address')" optional>
            <input :id="id" v-model="form.address" />
          </FormField>
        </div>
      </section>

      <section class="card">
        <h2>{{ t('provider.sections.bank') }}</h2>
        <div class="grid-2">
          <FormField v-slot="{ id }" :label="t('provider.bankName')" optional>
            <input :id="id" v-model="form.bankName" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.bankAccountCurrency')" optional :error="errors.bankAccountCurrency">
            <select :id="id" v-model="form.bankAccountCurrency">
              <option :value="null">{{ t('common.none') }}</option>
              <option value="PEN">PEN</option>
              <option value="USD">USD</option>
              <option value="EUR">EUR</option>
            </select>
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.bankAccountNumber')" optional>
            <input :id="id" v-model="form.bankAccountNumber" inputmode="numeric" />
          </FormField>
          <FormField v-slot="{ id }" :label="t('provider.bankInterbankCode')" optional>
            <input :id="id" v-model="form.bankInterbankCode" inputmode="numeric" />
          </FormField>
        </div>
      </section>

      <p v-if="error" class="alert alert-error spaced" role="alert">{{ error }}</p>
      <p v-if="saved" class="alert alert-success spaced" role="status">{{ t('common.saved') }}</p>

      <div class="form-actions">
        <button class="btn btn-primary" type="submit" :disabled="saving">
          {{ saving ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </form>
  </div>
</template>

<style scoped>
.spaced {
  margin-top: 1rem;
}
</style>
