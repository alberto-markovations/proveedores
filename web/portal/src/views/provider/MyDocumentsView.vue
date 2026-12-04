<script setup lang="ts">
import { useAuthStore } from '@/stores/auth'
import DocumentsPanel from '@/components/DocumentsPanel.vue'

const auth = useAuthStore()
</script>

<template>
  <div>
    <div class="page-header">
      <h1>{{ $t('documents.title') }}</h1>
    </div>
    <DocumentsPanel v-if="auth.user?.providerId" :provider-id="auth.user.providerId" />
  </div>
</template>
