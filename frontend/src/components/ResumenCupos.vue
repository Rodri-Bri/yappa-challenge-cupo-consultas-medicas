<template>
  <ul class="cupos">
    <li v-for="cupo in cupos" :key="`${cupo.especialidad}-${cupo.modalidad}`" :class="{ agotado: cupo.disponibles === 0 }">
      <strong>{{ cupo.especialidad }} ({{ cupo.modalidad }}) {{ cupo.anio }}:</strong>
      {{ cupo.utilizadas }} de {{ cupo.maximoAnual }} utilizadas · {{ cupo.disponibles }} disponible(s)
      <span v-if="cupo.mesesUtilizados.length"> · meses usados: {{ meses(cupo) }}</span>
    </li>
  </ul>
</template>

<script setup>
import { nombreDeMes } from '../utils/formato'

defineProps({
  cupos: { type: Array, required: true }
})

const meses = (cupo) => cupo.mesesUtilizados.map(nombreDeMes).join(', ')
</script>

<style scoped>
.cupos { list-style: none; font-size: 13px; }
.cupos li { padding: 2px 0; }
.agotado { color: #b71c1c; }
</style>
