<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '@/stores/auth'
import { useApiError } from '@/composables/useApiError'
import FormField from '@/components/FormField.vue'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const { message, fieldErrors } = useApiError()

const mustChange = auth.mustChangePassword
const current = ref('')
const next = ref('')
const confirm = ref('')
const error = ref<string | null>(null)
const errors = ref<Record<string, string>>({})
const busy = ref(false)
const done = ref(false)

async function submit() {
  error.value = null
  errors.value = {}
  if (next.value !== confirm.value) {
    errors.value = { confirm: t('password.mismatch') }
    return
  }
  busy.value = true
  try {
    await auth.changePassword(current.value, next.value)
    if (mustChange) {
      await router.replace({ name: 'dashboard' })
    } else {
      done.value = true
      current.value = next.value = confirm.value = ''
    }
  } catch (e) {
    errors.value = fieldErrors(e)
    error.value = Object.keys(errors.value).length ? null : message(e)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="narrow">
    <h1>{{ t('password.title') }}</h1>
    <p v-if="mustChange" class="alert alert-warning">{{ t('password.mustChange') }}</p>

    <form class="card stack" @submit.prevent="submit">
      <FormField v-slot="{ id }" :label="t('password.current')">
        <input :id="id" v-model="current" type="password" autocomplete="current-password" required />
      </FormField>
      <FormField v-slot="{ id }" :label="t('password.new')" :hint="t('password.rules')" :error="errors.newPassword">
        <input :id="id" v-model="next" type="password" autocomplete="new-password" required minlength="10" />
      </FormField>
      <FormField v-slot="{ id }" :label="t('password.confirm')" :error="errors.confirm">
        <input :id="id" v-model="confirm" type="password" autocomplete="new-password" required />
      </FormField>

      <p v-if="error" class="alert alert-error" role="alert">{{ error }}</p>
      <p v-if="done" class="alert alert-success" role="status">{{ t('password.success') }}</p>

      <div class="form-actions">
        <button class="btn btn-primary" type="submit" :disabled="busy">
          {{ busy ? t('common.saving') : t('common.save') }}
        </button>
      </div>
    </form>
  </div>
</template>

<style scoped>
.narrow {
  max-width: 480px;
  margin: 0 auto;
}
.narrow > .alert {
  margin-bottom: 1rem;
}
</style>
