import axios from 'axios'
import { env } from '../config/env'
import { expirarSesion, obtenerToken, sesion } from '../stores/sesion'

const TIEMPO_MAXIMO_MS = 15000
const ESTADO_NO_AUTENTICADO = 401
const RUTA_LOGIN = '/auth/login'

export const http = axios.create({
  baseURL: env.apiBaseUrl,
  timeout: TIEMPO_MAXIMO_MS,
  headers: { Accept: 'application/json' }
})

http.interceptors.request.use((config) => {
  const token = obtenerToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  } else if (sesion.actual) {
    expirarSesion()
  }
  return config
})

http.interceptors.response.use(
  (respuesta) => respuesta,
  (error) => {
    if (error.response?.status === ESTADO_NO_AUTENTICADO && error.config?.url !== RUTA_LOGIN) {
      expirarSesion()
    }
    return Promise.reject(error)
  }
)
