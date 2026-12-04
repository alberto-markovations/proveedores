import { createI18n } from 'vue-i18n'
import es from './locales/es'
import en from './locales/en'
import type { Language } from '@/api/types'

export const supportedLanguages: Language[] = ['es', 'en']
const storageKey = 'portal.language'

function initialLanguage(): Language {
  try {
    const stored = localStorage.getItem(storageKey)
    if (stored === 'es' || stored === 'en') return stored
  } catch {
    // Storage unavailable (private mode, sandbox)
  }
  return navigator.language?.toLowerCase().startsWith('en') ? 'en' : 'es'
}

export const i18n = createI18n({
  legacy: false,
  locale: initialLanguage(),
  fallbackLocale: 'es',
  messages: { es, en },
  datetimeFormats: {
    es: {
      short: { year: 'numeric', month: 'short', day: 'numeric' },
      long: { year: 'numeric', month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' },
    },
    en: {
      short: { year: 'numeric', month: 'short', day: 'numeric' },
      long: { year: 'numeric', month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' },
    },
  },
})

export function setLanguage(language: Language) {
  i18n.global.locale.value = language
  document.documentElement.lang = language
  try {
    localStorage.setItem(storageKey, language)
  } catch {
    // ignore
  }
}

document.documentElement.lang = i18n.global.locale.value
