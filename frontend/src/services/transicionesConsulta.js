import { ESTADOS } from '../constants/dominio'
import { consultasApi } from './api'

const ACCIONES = Object.freeze({
  [ESTADOS.CANCELADO]: consultasApi.cancelar,
  [ESTADOS.ATENDIDO]: consultasApi.registrarAtencion,
  [ESTADOS.INASISTENCIA]: consultasApi.marcarInasistencia,
  [ESTADOS.CONFIRMADO]: (consultaId) => consultasApi.actualizarEstado(consultaId, { estado: ESTADOS.CONFIRMADO })
})

export const aplicarTransicion = (consultaId, estadoDestino) => ACCIONES[estadoDestino](consultaId)

export const accionesDisponibles = (consulta) =>
  (consulta?.transicionesPermitidas ?? []).filter((estado) => ACCIONES[estado])
