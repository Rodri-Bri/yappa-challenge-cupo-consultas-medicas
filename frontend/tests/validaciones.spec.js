import { describe, expect, it } from 'vitest'
import { tieneErrores, validarAfiliado, validarConsulta, validarLogin } from '../src/utils/validaciones'

const AHORA = new Date(2026, 5, 15, 12, 0)
const CONTEXTO = { ahora: AHORA, diasMaximos: 365 }

const afiliadoValido = () => ({
  nombreCompleto: "María José O'Connor",
  dni: '30123456',
  email: 'maria.oconnor@example.com',
  telefono: '1145678901'
})

const consultaValida = () => ({
  afiliadoId: 1,
  profesionalId: 4,
  modalidad: 'Presencial',
  fechaHora: '2026-06-20T10:00',
  motivo: 'Control nutricional'
})

describe('validarAfiliado', () => {
  it('acepta un afiliado válido', () => {
    expect(validarAfiliado(afiliadoValido())).toEqual({})
  })

  it('informa todos los campos obligatorios faltantes', () => {
    expect(Object.keys(validarAfiliado({}))).toEqual(['nombreCompleto', 'dni', 'email', 'telefono'])
  })

  it.each(['Al', 'Juan123', '<script>alert(1)</script>', 'Juan; DROP TABLE'])('rechaza el nombre %s', (nombreCompleto) => {
    expect(validarAfiliado({ ...afiliadoValido(), nombreCompleto })).toHaveProperty('nombreCompleto')
  })

  it.each(['123456', '123456789', '30.123.456', '30123A56'])('rechaza el DNI %s', (dni) => {
    expect(validarAfiliado({ ...afiliadoValido(), dni })).toHaveProperty('dni')
  })

  it.each(['sin-arroba.com', 'a@b', 'a@b.c', 'nombre @dominio.com'])('rechaza el email %s', (email) => {
    expect(validarAfiliado({ ...afiliadoValido(), email })).toHaveProperty('email')
  })

  it.each(['1234567', '11-4567-8901', '1234567890123456'])('rechaza el teléfono %s', (telefono) => {
    expect(validarAfiliado({ ...afiliadoValido(), telefono })).toHaveProperty('telefono')
  })
})

describe('validarConsulta', () => {
  it('acepta una consulta válida', () => {
    expect(validarConsulta(consultaValida(), CONTEXTO)).toEqual({})
  })

  it('exige seleccionar afiliado y profesional', () => {
    const errores = validarConsulta({ ...consultaValida(), afiliadoId: '', profesionalId: 0 }, CONTEXTO)
    expect(Object.keys(errores)).toEqual(['afiliadoId', 'profesionalId'])
  })

  it('rechaza fechas pasadas, actuales o con más de un año de anticipación', () => {
    expect(validarConsulta({ ...consultaValida(), fechaHora: '2026-06-15T12:00' }, CONTEXTO)).toHaveProperty('fechaHora')
    expect(validarConsulta({ ...consultaValida(), fechaHora: '2026-06-01T09:00' }, CONTEXTO)).toHaveProperty('fechaHora')
    expect(validarConsulta({ ...consultaValida(), fechaHora: '2027-06-16T09:00' }, CONTEXTO)).toHaveProperty('fechaHora')
    expect(validarConsulta({ ...consultaValida(), fechaHora: 'no-es-fecha' }, CONTEXTO)).toHaveProperty('fechaHora')
  })

  it('usa la anticipación máxima informada por el backend', () => {
    const formulario = { ...consultaValida(), fechaHora: '2026-08-01T10:00' }

    expect(validarConsulta(formulario, { ahora: AHORA, diasMaximos: 30 }).fechaHora).toContain('30 días')
    expect(validarConsulta(formulario, { ahora: AHORA, diasMaximos: 90 })).toEqual({})
  })

  it.each(['', '  ', 'ab', 'x'.repeat(501), 'texto\u0000oculto'])('rechaza el motivo %#', (motivo) => {
    expect(validarConsulta({ ...consultaValida(), motivo }, CONTEXTO)).toHaveProperty('motivo')
  })
})

describe('validarLogin', () => {
  it('exige usuario con formato válido y contraseña', () => {
    expect(validarLogin({ nombreUsuario: 'a b', password: '' })).toEqual({
      nombreUsuario: expect.any(String),
      password: 'El campo es obligatorio.'
    })
  })

  it('acepta credenciales con formato válido', () => {
    expect(tieneErrores(validarLogin({ nombreUsuario: 'admin.pruebas', password: 'cualquier-clave' }))).toBe(false)
  })
})
