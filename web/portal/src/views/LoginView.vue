<script setup lang="ts">
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '@/stores/auth'
import { useApiError } from '@/composables/useApiError'
import LanguageSwitcher from '@/components/LanguageSwitcher.vue'

const { t } = useI18n()
const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const { message } = useApiError()

const email = ref('')
const password = ref('')
const error = ref<string | null>(null)
const busy = ref(false)

async function submit() {
  error.value = null
  busy.value = true
  try {
    await auth.login(email.value, password.value)
    const redirect = typeof route.query.redirect === 'string' && route.query.redirect.startsWith('/') ? route.query.redirect : '/'
    await router.replace(auth.mustChangePassword ? { name: 'change-password' } : redirect)
  } catch (e) {
    error.value = message(e)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="login">
    <aside class="panel">
      <div class="brand">
        <span class="brand-mark" aria-hidden="true">M</span>
        <strong>{{ t('app.brand') }}</strong>
      </div>
      <h1>{{ t('app.name') }}</h1>
      <p>{{ t('auth.subtitle') }}</p>
    </aside>

    <section class="form-side">
      <div class="lang"><LanguageSwitcher variant="light" /></div>
      <form class="card form" @submit.prevent="submit">
        <h2>{{ t('auth.title') }}</h2>
        <div class="field">
          <label for="email">{{ t('auth.email') }}</label>
          <input id="email" v-model="email" type="email" autocomplete="username" required autofocus />
        </div>
        <div class="field">
          <label for="password">{{ t('auth.password') }}</label>
          <input id="password" v-model="password" type="password" autocomplete="current-password" required />
        </div>
        <p v-if="error" class="alert alert-error" role="alert">{{ error }}</p>
        <button class="btn btn-primary submit" type="submit" :disabled="busy">
          {{ busy ? t('auth.signingIn') : t('auth.submit') }}
        </button>
        <p class="muted small">{{ t('auth.noAccount') }}</p>
      </form>
    </section>
  </div>
</template>

<style scoped>
.login {
  min-height: 100vh;
  display: grid;
  grid-template-columns: minmax(280px, 2fr) 3fr;
}
.panel {
  background: linear-gradient(160deg, var(--brand-primary), var(--brand-ink));
  color: #fff;
  padding: 3rem;
  display: flex;
  flex-direction: column;
  justify-content: center;
  gap: 0.75rem;
}
.panel h1 {
  color: #fff;
  font-size: 2rem;
}
.panel p {
  opacity: 0.85;
  max-width: 30ch;
}
.brand {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  margin-bottom: 1rem;
}
.brand-mark {
  width: 40px;
  height: 40px;
  border-radius: 9px;
  background: var(--brand-accent);
  display: grid;
  place-items: center;
  font-weight: 800;
  font-size: 1.25rem;
}
.form-side {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 2rem;
  position: relative;
}
.lang {
  position: absolute;
  top: 1.25rem;
  right: 1.5rem;
  color: var(--brand-primary);
}
.form {
  width: 100%;
  max-width: 400px;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}
.submit {
  justify-content: center;
}
@media (max-width: 760px) {
  .login {
    grid-template-columns: 1fr;
  }
  .panel {
    padding: 2rem;
  }
}
</style>
