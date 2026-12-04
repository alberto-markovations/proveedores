<template>
  <div class="not-found">
    <h1>{{ $t('notFound.title') }}</h1>
    <RouterLink to="/" class="btn btn-primary">{{ $t('notFound.back') }}</RouterLink>
  </div>
</template>

<style scoped>
.not-found {
  min-height: 70vh;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 1rem;
}
</style>
