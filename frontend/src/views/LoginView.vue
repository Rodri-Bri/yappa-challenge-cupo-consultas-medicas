<template>
  <div class="card login">
    <h2>Iniciar sesión</h2>
    <MensajeAlerta :mensaje="mensajeInicial" tipo="info" />
    <MensajeAlerta :mensaje="errorGeneral" />
    <form novalidate @submit.prevent="ingresar">
      <CampoFormulario id="nombreUsuario" v-slot="{ campoId, invalido, idError }" etiqueta="Usuario" :error="errores.nombreUsuario">
        <input
          :id="campoId" v-model.trim="formulario.nombreUsuario" type="text" autocomplete="username" maxlength="50"
          :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
        />
      </CampoFormulario>
      <CampoFormulario id="password" v-slot="{ campoId, invalido, idError }" etiqueta="Contraseña" :error="errores.password">
        <input
          :id="campoId" v-model="formulario.password" type="password" autocomplete="current-password" maxlength="128"
          :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
        />
      </CampoFormulario>
      <button type="submit" :disabled="enviando">{{ enviando ? 'Ingresando...' : 'Ingresar' }}</button>
    </form>
  </div>
</template>

<script setup>
import { computed, reactive } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import CampoFormulario from '../components/CampoFormulario.vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import { useEnvio } from '../composables/useEnvio'
import { MENSAJES } from '../constants/mensajes'
import { RUTAS } from '../constants/rutas'
import { destinoSeguro } from '../router/destino'
import { authApi } from '../services/api'
import { iniciarSesion } from '../stores/sesion'
import { validarLogin } from '../utils/validaciones'

const route = useRoute()
const router = useRouter()
const { enviando, errorGeneral, errores, validar, ejecutar } = useEnvio()

const formulario = reactive({ nombreUsuario: '', password: '' })
const mensajeInicial = computed(() => (route.query.expirada ? MENSAJES.SESION_EXPIRADA : ''))

const ingresar = async () => {
  if (!validar(validarLogin(formulario))) return

  const sesion = await ejecutar(() => authApi.login({ ...formulario }))
  formulario.password = ''
  if (!sesion) return

  iniciarSesion(sesion)
  await router.replace(destinoSeguro(route.query.redirect) ?? { name: RUTAS.CONSULTAS })
}
</script>

<style scoped>
.login { max-width: 380px; margin: 40px auto; }
</style>
