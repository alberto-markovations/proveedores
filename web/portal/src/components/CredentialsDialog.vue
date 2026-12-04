<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'

const props = defineProps<{ email: string; temporaryPassword: string }>()
const emit = defineEmits<{ close: [] }>()
const { t } = useI18n()

const dialog = ref<HTMLDialogElement | null>(null)
const copied = ref(false)

onMounted(() => dialog.value?.showModal())

async function copy() {
  try {
    await navigator.clipboard.writeText(`${props.email}\n${props.temporaryPassword}`)
    copied.value = true
  } catch {
    // Clipboard blocked: the user can still select the text.
  }
}
</script>

<template>
  <dialog ref="dialog" class="dialog" @cancel.prevent>
    <h2>{{ t('admin.credentials.title') }}</h2>
    <p class="alert alert-warning">{{ t('admin.credentials.intro') }}</p>
    <dl>
      <dt>{{ t('admin.credentials.email') }}</dt>
      <dd><code>{{ email }}</code></dd>
      <dt>{{ t('admin.credentials.temporaryPassword') }}</dt>
      <dd><code class="secret">{{ temporaryPassword }}</code></dd>
    </dl>
    <div class="form-actions">
      <button type="button" class="btn btn-secondary" @click="copy">
        {{ copied ? t('common.copied') : t('common.copy') }}
      </button>
      <button type="button" class="btn btn-primary" @click="emit('close')">{{ t('admin.credentials.done') }}</button>
    </div>
  </dialog>
</template>

<style scoped>
.dialog {
  border: none;
  border-radius: var(--radius);
  padding: 1.5rem;
  max-width: 460px;
  width: calc(100% - 2rem);
  box-shadow: 0 10px 40px rgba(20, 33, 61, 0.25);
}
.dialog::backdrop {
  background: rgba(20, 33, 61, 0.45);
}
dl {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.5rem 1rem;
  margin: 1rem 0 0;
}
dt {
  font-weight: 600;
  font-size: 0.88rem;
}
dd {
  margin: 0;
}
code {
  font-size: 0.95rem;
  background: var(--bg);
  padding: 0.15rem 0.4rem;
  border-radius: 4px;
  word-break: break-all;
}
.secret {
  font-weight: 700;
  letter-spacing: 0.04em;
}
</style>
