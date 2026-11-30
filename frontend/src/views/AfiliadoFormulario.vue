<template>
  <div>
    <router-link :to="{ name: RUTAS.AFILIADOS }" class="volver">← Volver a afiliados</router-link>
    <div class="card formulario">
      <h2>{{ esEdicion ? 'Editar afiliado' : 'Nuevo afiliado' }}</h2>
      <MensajeAlerta :mensaje="errorGeneral" />
      <div v-if="puedeReactivar" class="reactivacion">
        <button type="button" :disabled="enviando" @click="reactivar">Reactivar afiliado</button>
      </div>
      <p v-if="cargando">{{ MENSAJES.CARGANDO }}</p>
      <form v-else novalidate @submit.prevent="guardar">
        <CampoFormulario id="nombreCompleto" v-slot="{ campoId, invalido, idError }" etiqueta="Nombre completo" :error="errores.nombreCompleto">
          <input
            :id="campoId" v-model="formulario.nombreCompleto" type="text" autocomplete="name" :maxlength="REGLAS_CAMPOS.NOMBRE_MAX"
            :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
          />
        </CampoFormulario>
        <CampoFormulario id="dni" v-slot="{ campoId, invalido, idError }" etiqueta="DNI" :error="errores.dni">
          <input
            :id="campoId" v-model.trim="formulario.dni" type="text" inputmode="numeric" maxlength="8" placeholder="Sin puntos"
            :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
          />
        </CampoFormulario>
        <CampoFormulario id="email" v-slot="{ campoId, invalido, idError }" etiqueta="Email" :error="errores.email">
          <input
            :id="campoId" v-model.trim="formulario.email" type="email" autocomplete="email" :maxlength="REGLAS_CAMPOS.EMAIL_MAX"
            :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
          />
        </CampoFormulario>
        <CampoFormulario id="telefono" v-slot="{ campoId, invalido, idError }" etiqueta="Teléfono" :error="errores.telefono">
          <input
            :id="campoId" v-model.trim="formulario.telefono" type="tel" autocomplete="tel" maxlength="16" placeholder="Ej: 1145678901"
            :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
          />
        </CampoFormulario>
        <button type="submit" :disabled="enviando">{{ enviando ? 'Guardando...' : 'Guardar' }}</button>
      </form>
    </div>
  </div>
</template>

<script setup>
import { computed, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import CampoFormulario from '../components/CampoFormulario.vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import { useEnvio } from '../composables/useEnvio'
import { CODIGOS_ERROR } from '../constants/dominio'
import { MENSAJES } from '../constants/mensajes'
import { RUTAS } from '../constants/rutas'
import { afiliadosApi } from '../services/api'
import { esAdministrador } from '../stores/sesion'
import { REGLAS_CAMPOS, validarAfiliado } from '../utils/validaciones'

const props = defineProps({
  id: { type: String, default: null }
})

const FORMULARIO_VACIO = Object.freeze({ nombreCompleto: '', dni: '', email: '', telefono: '' })

const router = useRouter()
const { enviando, errorGeneral, codigoError, errores, validar, ejecutar, limpiar } = useEnvio()
const esEdicion = computed(() => Boolean(props.id))
const cargando = ref(false)
const formulario = reactive({ ...FORMULARIO_VACIO })
const puedeReactivar = computed(() =>
  esAdministrador.value && codigoError.value === CODIGOS_ERROR.DNI_DE_AFILIADO_DADO_DE_BAJA)

const guardar = async () => {
  if (!validar(validarAfiliado(formulario))) return

  const datos = { ...formulario, nombreCompleto: formulario.nombreCompleto.trim() }
  const guardado = await ejecutar(() =>
    esEdicion.value ? afiliadosApi.update(props.id, datos) : afiliadosApi.create(datos))
  if (guardado) {
    await router.push({ name: RUTAS.AFILIADOS })
  }
}

const reactivar = async () => {
  if (!window.confirm(MENSAJES.CONFIRMAR_REACTIVACION_AFILIADO)) return
  const reactivado = await ejecutar(() => afiliadosApi.reactivar(formulario.dni.trim()))
  if (reactivado) {
    await router.push({ name: RUTAS.AFILIADO_EDICION, params: { id: reactivado.id } })
  }
}

const cargar = async (id) => {
  limpiar()
  Object.assign(formulario, FORMULARIO_VACIO)
  if (!id) return
  cargando.value = true
  const afiliado = await ejecutar(() => afiliadosApi.getById(id))
  if (afiliado && id === props.id) {
    Object.assign(formulario, {
      nombreCompleto: afiliado.nombreCompleto,
      dni: afiliado.dni,
      email: afiliado.email,
      telefono: afiliado.telefono
    })
  }
  cargando.value = false
}

watch(() => props.id, cargar, { immediate: true })
</script>

<style scoped>
.volver { font-size: 14px; color: #1a73e8; }
.formulario { margin-top: 20px; max-width: 560px; }
.reactivacion { margin-bottom: 16px; }
</style>
