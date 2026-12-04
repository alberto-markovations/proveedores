<script setup lang="ts">
import { useId } from 'vue'

defineProps<{
  label: string
  error?: string
  hint?: string
  optional?: boolean
}>()

const id = useId()
</script>

<template>
  <div class="field">
    <label :for="id">
      {{ label }}
      <span v-if="optional" class="muted small">({{ $t('common.optional') }})</span>
    </label>
    <slot :id="id" />
    <span v-if="hint && !error" class="hint">{{ hint }}</span>
    <span v-if="error" class="field-error">{{ error }}</span>
  </div>
</template>
