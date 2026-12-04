<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { DocumentStatus, ProviderStatus } from '@/api/types'

const props = defineProps<{ status: ProviderStatus | DocumentStatus }>()
const { t } = useI18n()

const variants: Record<ProviderStatus | DocumentStatus, string> = {
  Pending: 'badge-warning',
  Active: 'badge-success',
  Suspended: 'badge-danger',
  Inactive: '',
  PendingReview: 'badge-info',
  Approved: 'badge-success',
  Rejected: 'badge-danger',
}

const label = computed(() =>
  props.status in { PendingReview: 1, Approved: 1, Rejected: 1 }
    ? t(`documents.statuses.${props.status}`)
    : t(`provider.statuses.${props.status}`),
)
</script>

<template>
  <span class="badge" :class="variants[status]">{{ label }}</span>
</template>
