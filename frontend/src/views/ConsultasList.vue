<template>
  <div>
    <div class="encabezado">
      <h2>Consultas</h2>
      <router-link class="boton" :to="{ name: RUTAS.CONSULTA_NUEVA }">Nueva consulta</router-link>
    </div>
    <MensajeAlerta :mensaje="errorGeneral" />
    <p v-if="cargando">{{ MENSAJES.CARGANDO }}</p>
    <table v-else-if="consultas.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Afiliado</th>
          <th>Profesional</th>
          <th>Especialidad</th>
          <th>Fecha y hora</th>
          <th>Modalidad</th>
          <th>Estado</th>
          <th>Motivo</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="consulta in consultas" :key="consulta.id">
          <td>{{ consulta.id }}</td>
          <td>{{ consulta.afiliadoNombre }}</td>
          <td>{{ consulta.profesionalNombre }}</td>
          <td>{{ consulta.especialidad }}</td>
          <td>{{ formatearFechaHora(consulta.fechaHora) }}</td>
          <td>{{ consulta.modalidad }}</td>
          <td>
            <span :class="['badge', `badge-${consulta.estado.toLowerCase()}`]">{{ consulta.estado }}</span>
          </td>
          <td>{{ consulta.motivo }}</td>
          <td class="acciones">
            <router-link :to="{ name: RUTAS.CONSULTA_DETALLE, params: { id: consulta.id } }">Ver</router-link>
            <button v-if="puedeCancelarse(consulta)" class="btn-danger" :disabled="enviando" @click="cancelar(consulta)">
              Cancelar
            </button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else-if="!errorGeneral">{{ MENSAJES.SIN_CONSULTAS }}</p>
  </div>
</template>

<script setup>
import { onMounted, ref } from 'vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import { aplicarTransicion } from '../services/transicionesConsulta'
import { useEnvio } from '../composables/useEnvio'
import { ACCIONES_POR_ESTADO, ESTADOS } from '../constants/dominio'
import { MENSAJES } from '../constants/mensajes'
import { RUTAS } from '../constants/rutas'
import { consultasApi } from '../services/api'
import { formatearFechaHora } from '../utils/formato'

const consultas = ref([])
const cargando = ref(true)
const { enviando, errorGeneral, ejecutar } = useEnvio()

const puedeCancelarse = (consulta) => consulta.transicionesPermitidas.includes(ESTADOS.CANCELADO)

const cancelar = async (consulta) => {
  if (!window.confirm(ACCIONES_POR_ESTADO[ESTADOS.CANCELADO].confirmacion)) return
  const actualizada = await ejecutar(() => aplicarTransicion(consulta.id, ESTADOS.CANCELADO))
  if (actualizada) {
    Object.assign(consulta, { estado: actualizada.estado, transicionesPermitidas: actualizada.transicionesPermitidas })
  }
}

onMounted(async () => {
  consultas.value = (await ejecutar(consultasApi.getAll)) ?? []
  cargando.value = false
})
</script>

<style scoped>
.acciones { white-space: nowrap; }
.acciones button { margin-left: 8px; }
.badge {
  padding: 3px 10px;
  border-radius: 12px;
  font-size: 12px;
  font-weight: 600;
}
.badge-pendiente    { background: #fff3cd; color: #856404; }
.badge-confirmado   { background: #d4edda; color: #155724; }
.badge-cancelado    { background: #f8d7da; color: #721c24; }
.badge-atendido     { background: #d1ecf1; color: #0c5460; }
.badge-inasistencia { background: #e2e3e5; color: #383d41; }
</style>
