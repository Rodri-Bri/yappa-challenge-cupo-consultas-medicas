import { computed, reactive, readonly } from 'vue'
import { ROLES } from '../constants/dominio'

const CLAVE_ALMACENAMIENTO = 'consultas.sesion'
const MAXIMO_TEMPORIZADOR_MS = 2_147_483_647

const esVigente = (datos) => Boolean(datos) && new Date(datos.expiraEnUtc) > new Date()

const leerSesionGuardada = () => {
  try {
    const guardada = JSON.parse(sessionStorage.getItem(CLAVE_ALMACENAMIENTO) ?? 'null')
    return esVigente(guardada) ? guardada : null
  } catch {
    return null
  }
}

const estado = reactive({ actual: leerSesionGuardada() })
const suscriptoresDeExpiracion = new Set()
let temporizadorDeVencimiento = null

const persistir = (sesion) => {
  try {
    if (sesion) {
      sessionStorage.setItem(CLAVE_ALMACENAMIENTO, JSON.stringify(sesion))
    } else {
      sessionStorage.removeItem(CLAVE_ALMACENAMIENTO)
    }
    return true
  } catch {
    return false
  }
}

const programarVencimiento = (sesion) => {
  clearTimeout(temporizadorDeVencimiento)
  temporizadorDeVencimiento = null
  if (!sesion) return
  const restanteMs = Math.max(new Date(sesion.expiraEnUtc) - Date.now(), 0)
  temporizadorDeVencimiento = setTimeout(() => expirarSesion(), Math.min(restanteMs, MAXIMO_TEMPORIZADOR_MS))
}

const guardar = (sesion) => {
  estado.actual = sesion
  persistir(sesion)
  programarVencimiento(sesion)
}

export const sesion = readonly(estado)

export const estaAutenticado = computed(() => Boolean(estado.actual))

export const esAdministrador = computed(() => estado.actual?.rol === ROLES.ADMINISTRADOR)

export const sesionVigente = () => esVigente(estado.actual)

export const obtenerToken = () => (sesionVigente() ? estado.actual.token : null)

export const iniciarSesion = ({ token, expiraEnUtc, nombreUsuario, rol }) =>
  guardar({ token, expiraEnUtc, nombreUsuario, rol })

export const cerrarSesion = () => guardar(null)

export const expirarSesion = () => {
  cerrarSesion()
  suscriptoresDeExpiracion.forEach((suscriptor) => suscriptor())
}

export const alExpirarSesion = (suscriptor) => {
  suscriptoresDeExpiracion.add(suscriptor)
  return () => suscriptoresDeExpiracion.delete(suscriptor)
}

programarVencimiento(estado.actual)
