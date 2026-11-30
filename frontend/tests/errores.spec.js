import { describe, expect, it } from 'vitest'
import { MENSAJES } from '../src/constants/mensajes'
import { extraerError } from '../src/utils/errores'

describe('extraerError', () => {
  it('traduce un problem details de validación a errores por campo', () => {
    const error = {
      response: {
        status: 400,
        data: {
          detail: 'La solicitud tiene errores de validación.',
          codigo: 'SOLICITUD_INVALIDA',
          errors: { motivo: ['El campo es obligatorio.'], fechaHora: ['La fecha y hora debe ser posterior al momento actual.'] }
        }
      }
    }

    expect(extraerError(error)).toEqual({
      status: 400,
      codigo: 'SOLICITUD_INVALIDA',
      mensaje: 'La solicitud tiene errores de validación.',
      campos: { motivo: 'El campo es obligatorio.', fechaHora: 'La fecha y hora debe ser posterior al momento actual.' }
    })
  })

  it('muestra el detalle de una regla de negocio', () => {
    const error = { response: { status: 422, data: { detail: 'Cupo agotado.', codigo: 'CUPO_ANUAL_AGOTADO' } } }

    expect(extraerError(error)).toMatchObject({ status: 422, codigo: 'CUPO_ANUAL_AGOTADO', mensaje: 'Cupo agotado.' })
  })

  it('usa un mensaje genérico si la respuesta no trae detalle', () => {
    expect(extraerError({ response: { status: 500, data: '<html>' } }).mensaje).toBe(MENSAJES.ERROR_GENERICO)
  })

  it('informa falta de conexión cuando no hay respuesta', () => {
    expect(extraerError(new Error('Network Error')).mensaje).toBe(MENSAJES.SIN_CONEXION)
  })
})
