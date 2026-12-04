<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { supportedLanguages, setLanguage } from '@/i18n'
import { useAuthStore } from '@/stores/auth'
import type { Language } from '@/api/types'

/** "dark" for the brand-colored top bar, "light" for light backgrounds. */
withDefaults(defineProps<{ variant?: 'dark' | 'light' }>(), { variant: 'dark' })

const { locale, t } = useI18n()
const auth = useAuthStore()

function select(language: Language) {
  if (auth.isAuthenticated) auth.changeLanguage(language)
  else setLanguage(language)
}
</script>

<template>
  <div class="lang" :class="variant" role="group" :aria-label="t('nav.language')">
    <button
      v-for="lang in supportedLanguages"
      :key="lang"
      type="button"
      :class="{ active: locale === lang }"
      :aria-pressed="locale === lang"
      @click="select(lang)"
    >
      {{ lang.toUpperCase() }}
    </button>
  </div>
</template>

<style scoped>
.lang {
  display: inline-flex;
  border-radius: 6px;
  overflow: hidden;
  border: 1px solid;
}
.dark {
  border-color: rgba(255, 255, 255, 0.6);
  color: #fff;
}
.light {
  border-color: var(--brand-primary);
  color: var(--brand-primary);
}
button {
  background: transparent;
  color: inherit;
  border: none;
  font: inherit;
  font-size: 0.8rem;
  font-weight: 600;
  padding: 0.2rem 0.55rem;
  cursor: pointer;
}
.dark button.active {
  background: #fff;
  color: var(--brand-primary);
}
.light button.active {
  background: var(--brand-primary);
  color: #fff;
}
</style>
