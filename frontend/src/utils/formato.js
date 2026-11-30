import { NOMBRES_MESES } from '../constants/dominio'

const LOCALE = 'es-AR'
const MINUTOS_EN_MILISEGUNDOS = 60 * 1000

export const formatearFechaHora = (valor) => {
  const fecha = new Date(valor)
  return Number.isNaN(fecha.getTime())
    ? ''
    : fecha.toLocaleString(LOCALE, { dateStyle: 'short', timeStyle: 'short' })
}

export const nombreDeMes = (numero) => NOMBRES_MESES[numero - 1] ?? ''

export const aValorDatetimeLocal = (fecha) =>
  new Date(fecha.getTime() - fecha.getTimezoneOffset() * MINUTOS_EN_MILISEGUNDOS).toISOString().slice(0, 16)

export const normalizarTexto = (valor) =>
  (valor ?? '').normalize('NFD').replace(/\p{M}/gu, '').trim().toUpperCase()
