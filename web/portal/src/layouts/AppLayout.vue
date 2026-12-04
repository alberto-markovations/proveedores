<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, RouterView, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '@/stores/auth'
import LanguageSwitcher from '@/components/LanguageSwitcher.vue'

const auth = useAuthStore()
const router = useRouter()
const { t } = useI18n()

const links = computed(() => {
  if (auth.mustChangePassword) return []
  return auth.isSuperUser
    ? [
        { to: { name: 'dashboard' }, label: t('nav.dashboard') },
        { to: { name: 'admin-providers' }, label: t('nav.providers') },
        { to: { name: 'admin-review' }, label: t('nav.reviewQueue') },
      ]
    : [
        { to: { name: 'dashboard' }, label: t('nav.dashboard') },
        { to: { name: 'my-company' }, label: t('nav.profile') },
        { to: { name: 'my-documents' }, label: t('nav.documents') },
      ]
})

function logout() {
  auth.logout()
  router.push({ name: 'login' })
}
</script>

<template>
  <div class="shell">
    <header class="topbar">
      <div class="brand">
        <span class="brand-mark" aria-hidden="true">M</span>
        <span class="brand-text">
          <strong>{{ t('app.brand') }}</strong>
          <span>{{ t('app.name') }}</span>
        </span>
      </div>
      <nav>
        <RouterLink v-for="link in links" :key="link.label" :to="link.to" class="nav-link">
          {{ link.label }}
        </RouterLink>
      </nav>
      <div class="user">
        <LanguageSwitcher />
        <span class="user-name">{{ auth.user?.fullName }}</span>
        <RouterLink v-if="!auth.mustChangePassword" :to="{ name: 'change-password' }" class="top-action">
          {{ t('nav.changePassword') }}
        </RouterLink>
        <button type="button" class="top-action" @click="logout">{{ t('nav.logout') }}</button>
      </div>
    </header>
    <main class="content">
      <RouterView />
    </main>
  </div>
</template>

<style scoped>
.shell {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
}
.topbar {
  background: var(--brand-primary);
  color: #fff;
  display: flex;
  align-items: center;
  gap: 1.5rem;
  padding: 0.6rem 1.5rem;
  flex-wrap: wrap;
}
.brand {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}
.brand-mark {
  width: 34px;
  height: 34px;
  border-radius: 8px;
  background: var(--brand-accent);
  display: grid;
  place-items: center;
  font-weight: 800;
  font-size: 1.1rem;
}
.brand-text {
  display: flex;
  flex-direction: column;
  line-height: 1.15;
}
.brand-text span {
  font-size: 0.78rem;
  opacity: 0.8;
}
nav {
  display: flex;
  gap: 0.25rem;
  flex: 1;
  flex-wrap: wrap;
}
.nav-link {
  color: #fff;
  text-decoration: none;
  padding: 0.4rem 0.75rem;
  border-radius: 6px;
  opacity: 0.85;
  font-weight: 500;
}
.nav-link:hover {
  opacity: 1;
  background: rgba(255, 255, 255, 0.08);
}
.nav-link.router-link-exact-active {
  opacity: 1;
  background: rgba(255, 255, 255, 0.15);
}
.user {
  display: flex;
  align-items: center;
  gap: 0.9rem;
  font-size: 0.88rem;
}
.user-name {
  opacity: 0.9;
}
.top-action {
  background: none;
  border: none;
  color: #fff;
  font: inherit;
  cursor: pointer;
  text-decoration: underline;
  text-underline-offset: 3px;
  opacity: 0.85;
  padding: 0;
}
.content {
  width: 100%;
  max-width: 1100px;
  margin: 0 auto;
  padding: 1.75rem 1.5rem 3rem;
}
</style>
