<template>
  <div v-if="mensaje" :class="['alerta', `alerta-${tipo}`]" :role="tipo === 'error' ? 'alert' : 'status'">
    {{ mensaje }}
  </div>
</template>

<script setup>
defineProps({
  mensaje: { type: String, default: '' },
  tipo: { type: String, default: 'error', validator: (valor) => ['error', 'exito', 'info'].includes(valor) }
})
</script>
