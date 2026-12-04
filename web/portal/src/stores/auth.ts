import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { identityApi } from '@/api'
import type { Language, LoginResponse, User } from '@/api/types'
import { setLanguage } from '@/i18n'

const storageKey = 'portal.session'

interface StoredSession {
  token: string
  expiresAtUtc: string
  user: User
}

function readSession(): StoredSession | null {
  try {
    const raw = localStorage.getItem(storageKey)
    if (!raw) return null
    const session = JSON.parse(raw) as StoredSession
    return new Date(session.expiresAtUtc).getTime() > Date.now() ? session : null
  } catch {
    return null
  }
}

function writeSession(session: StoredSession | null) {
  try {
    if (session) localStorage.setItem(storageKey, JSON.stringify(session))
    else localStorage.removeItem(storageKey)
  } catch {
    // Storage unavailable: the session lives in memory only.
  }
}

export const useAuthStore = defineStore('auth', () => {
  const initial = readSession()
  const token = ref<string | null>(initial?.token ?? null)
  const expiresAtUtc = ref<string | null>(initial?.expiresAtUtc ?? null)
  const user = ref<User | null>(initial?.user ?? null)

  const isAuthenticated = computed(
    () => !!token.value && !!expiresAtUtc.value && new Date(expiresAtUtc.value).getTime() > Date.now(),
  )
  const isSuperUser = computed(() => user.value?.role === 'SuperUser')
  const mustChangePassword = computed(() => user.value?.mustChangePassword ?? false)

  function applySession(response: LoginResponse) {
    token.value = response.accessToken
    expiresAtUtc.value = response.expiresAtUtc
    user.value = response.user
    writeSession({ token: response.accessToken, expiresAtUtc: response.expiresAtUtc, user: response.user })
    setLanguage(response.user.preferredLanguage)
  }

  async function login(email: string, password: string) {
    applySession(await identityApi.login(email, password))
  }

  async function changePassword(currentPassword: string, newPassword: string) {
    applySession(await identityApi.changePassword(currentPassword, newPassword))
  }

  async function changeLanguage(language: Language) {
    setLanguage(language)
    if (!user.value) return
    user.value = { ...user.value, preferredLanguage: language }
    writeSession({ token: token.value!, expiresAtUtc: expiresAtUtc.value!, user: user.value })
    try {
      await identityApi.changeLanguage(language)
    } catch {
      // The UI already switched; the preference will be saved next time.
    }
  }

  function logout() {
    token.value = null
    expiresAtUtc.value = null
    user.value = null
    writeSession(null)
  }

  return {
    token,
    user,
    isAuthenticated,
    isSuperUser,
    mustChangePassword,
    login,
    changePassword,
    changeLanguage,
    logout,
  }
})
