<template>
  <div class="form-group" :class="{ 'con-error': error }">
    <label :for="id">{{ etiqueta }}</label>
    <slot :campo-id="id" :invalido="Boolean(error)" :id-error="idError" />
    <p v-if="error" :id="idError" class="error-campo" role="alert">{{ error }}</p>
  </div>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  id: { type: String, required: true },
  etiqueta: { type: String, required: true },
  error: { type: String, default: '' }
})

const idError = computed(() => `${props.id}-error`)
</script>
