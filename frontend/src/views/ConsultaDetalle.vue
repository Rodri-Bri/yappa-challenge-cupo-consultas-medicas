<template>
  <div>
    <router-link :to="{ name: RUTAS.CONSULTAS }" class="volver">← Volver a consultas</router-link>
    <MensajeAlerta :mensaje="errorGeneral" />
    <MensajeAlerta :mensaje="mensajeExito" tipo="exito" />
    <div v-if="consulta" class="card detalle">
      <h2>Consulta #{{ consulta.id }}</h2>
      <div class="detail-row"><span class="label">Afiliado</span><span>{{ consulta.afiliadoNombre }}</span></div>
      <div class="detail-row"><span class="label">DNI</span><span>{{ consulta.afiliadoDni }}</span></div>
      <div class="detail-row"><span class="label">Profesional</span><span>{{ consulta.profesionalNombre }}</span></div>
      <div class="detail-row"><span class="label">Especialidad</span><span>{{ consulta.especialidad }}</span></div>
      <div class="detail-row"><span class="label">Sede</span><span>{{ consulta.sede }}</span></div>
      <div class="detail-row"><span class="label">Fecha y hora</span><span>{{ formatearFechaHora(consulta.fechaHora) }}</span></div>
      <div class="detail-row"><span class="label">Modalidad</span><span>{{ consulta.modalidad }}</span></div>
      <div class="detail-row"><span class="label">Estado</span><span>{{ consulta.estado }}</span></div>
      <div class="detail-row"><span class="label">Motivo</span><span>{{ consulta.motivo }}</span></div>

      <div v-if="acciones.length" class="botonera">
        <button
          v-for="estado in acciones" :key="estado"
          :class="{ 'btn-danger': ACCIONES_POR_ESTADO[estado].peligrosa }"
          :disabled="enviando" @click="cambiarEstado(estado)"
        >
          {{ ACCIONES_POR_ESTADO[estado].etiqueta }}
        </button>
      </div>
      <p v-else class="sin-acciones">La consulta no admite más cambios de estado.</p>
    </div>
    <p v-else-if="!errorGeneral">{{ MENSAJES.CARGANDO }}</p>
  </div>
</template>

<script setup>
import { computed, ref, watch } from 'vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import { accionesDisponibles, aplicarTransicion } from '../services/transicionesConsulta'
import { useEnvio } from '../composables/useEnvio'
import { ACCIONES_POR_ESTADO } from '../constants/dominio'
import { MENSAJES } from '../constants/mensajes'
import { RUTAS } from '../constants/rutas'
import { consultasApi } from '../services/api'
import { formatearFechaHora } from '../utils/formato'

const props = defineProps({
  id: { type: String, required: true }
})

const consulta = ref(null)
const mensajeExito = ref('')
const { enviando, errorGeneral, ejecutar } = useEnvio()
const acciones = computed(() => accionesDisponibles(consulta.value))

const cambiarEstado = async (estado) => {
  mensajeExito.value = ''
  if (!window.confirm(ACCIONES_POR_ESTADO[estado].confirmacion)) return
  const actualizada = await ejecutar(() => aplicarTransicion(consulta.value.id, estado))
  if (actualizada) {
    consulta.value = actualizada
    mensajeExito.value = `La consulta quedó en estado ${actualizada.estado}.`
  }
}

const cargar = async (id) => {
  consulta.value = null
  mensajeExito.value = ''
  consulta.value = (await ejecutar(() => consultasApi.getById(id))) ?? null
}

watch(() => props.id, cargar, { immediate: true })
</script>

<style scoped>
.volver { font-size: 14px; color: #1a73e8; }
.detalle { margin-top: 20px; max-width: 560px; }
.detail-row {
  display: flex;
  padding: 10px 0;
  border-bottom: 1px solid #f0f0f0;
  font-size: 14px;
}
.label {
  width: 130px;
  font-weight: 600;
  color: #666;
  flex-shrink: 0;
}
.botonera { display: flex; gap: 10px; margin-top: 24px; flex-wrap: wrap; }
.sin-acciones { margin-top: 24px; font-size: 14px; color: #666; }
</style>
