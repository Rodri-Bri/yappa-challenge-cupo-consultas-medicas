<template>
  <div>
    <div class="encabezado">
      <h2>Afiliados</h2>
      <router-link class="boton" :to="{ name: RUTAS.AFILIADO_NUEVO }">Nuevo afiliado</router-link>
    </div>
    <MensajeAlerta :mensaje="errorGeneral" />
    <MensajeAlerta :mensaje="mensajeExito" tipo="exito" />
    <p v-if="cargando">{{ MENSAJES.CARGANDO }}</p>
    <table v-else-if="afiliados.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Nombre</th>
          <th>DNI</th>
          <th>Email</th>
          <th>Teléfono</th>
          <th>Plan</th>
          <th>Cupos del año</th>
          <th>Bloqueado</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="a in afiliados" :key="a.id">
          <td>{{ a.id }}</td>
          <td>{{ a.nombreCompleto }}</td>
          <td>{{ a.dni }}</td>
          <td>{{ a.email }}</td>
          <td>{{ a.telefono }}</td>
          <td>{{ a.plan }}</td>
          <td><ResumenCupos :cupos="a.cuposDelAnio" /></td>
          <td>
            <span v-if="a.bloqueado" class="si">Sí</span>
            <span v-else class="no">No</span>
          </td>
          <td class="acciones">
            <router-link :to="{ name: RUTAS.AFILIADO_EDICION, params: { id: a.id } }">Editar</router-link>
            <button v-if="esAdministrador" class="btn-danger" :disabled="enviando" @click="darDeBaja(a)">Dar de baja</button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else-if="!errorGeneral">{{ MENSAJES.SIN_AFILIADOS }}</p>
  </div>
</template>

<script setup>
import { onMounted, ref } from 'vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import ResumenCupos from '../components/ResumenCupos.vue'
import { useEnvio } from '../composables/useEnvio'
import { MENSAJES } from '../constants/mensajes'
import { RUTAS } from '../constants/rutas'
import { afiliadosApi } from '../services/api'
import { esAdministrador } from '../stores/sesion'

const afiliados = ref([])
const cargando = ref(true)
const mensajeExito = ref('')
const { enviando, errorGeneral, ejecutar } = useEnvio()

const darDeBaja = async (afiliado) => {
  mensajeExito.value = ''
  if (!window.confirm(MENSAJES.CONFIRMAR_BAJA_AFILIADO)) return
  const resultado = await ejecutar(async () => {
    await afiliadosApi.delete(afiliado.id)
    return true
  })
  if (resultado) {
    afiliados.value = afiliados.value.filter((a) => a.id !== afiliado.id)
    mensajeExito.value = MENSAJES.AFILIADO_DADO_DE_BAJA
  }
}

onMounted(async () => {
  afiliados.value = (await ejecutar(afiliadosApi.getAll)) ?? []
  cargando.value = false
})
</script>

<style scoped>
.acciones { white-space: nowrap; }
.acciones button { margin-left: 8px; }
.si { color: #d32f2f; font-weight: 600; }
.no { color: #388e3c; }
</style>
