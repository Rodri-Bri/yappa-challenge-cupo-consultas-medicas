import { beforeEach, describe, expect, it, vi } from 'vitest'

const sesionVigente = (minutos = 30) => ({
  token: 'token-de-prueba',
  expiraEnUtc: new Date(Date.now() + minutos * 60 * 1000).toISOString(),
  nombreUsuario: 'operador',
  rol: 'Operador'
})

const cargarModulos = async () => {
  vi.resetModules()
  const sesion = await import('../src/stores/sesion')
  const { http } = await import('../src/services/http')
  return { sesion, http }
}

const respuestaCon = (status) => (config) =>
  Promise.reject(Object.assign(new Error(`HTTP ${status}`), { config, response: { status, data: {} } }))

describe('cliente http', () => {
  beforeEach(() => sessionStorage.clear())

  it('agrega el token vigente en la cabecera Authorization', async () => {
    const { sesion, http } = await cargarModulos()
    sesion.iniciarSesion(sesionVigente())
    let cabecera
    http.defaults.adapter = async (config) => {
      cabecera = config.headers.Authorization
      return { data: [], status: 200, statusText: 'OK', headers: {}, config }
    }

    await http.get('/consultas')

    expect(cabecera).toBe('Bearer token-de-prueba')
  })

  it('cierra la sesión y avisa ante un 401 de la API', async () => {
    const { sesion, http } = await cargarModulos()
    const suscriptor = vi.fn()
    sesion.alExpirarSesion(suscriptor)
    sesion.iniciarSesion(sesionVigente())
    http.defaults.adapter = respuestaCon(401)

    await expect(http.get('/consultas')).rejects.toThrow()

    expect(suscriptor).toHaveBeenCalledOnce()
    expect(sesion.estaAutenticado.value).toBe(false)
  })

  it('no cierra la sesión por un 401 del login', async () => {
    const { sesion, http } = await cargarModulos()
    const suscriptor = vi.fn()
    sesion.alExpirarSesion(suscriptor)
    http.defaults.adapter = respuestaCon(401)

    await expect(http.post('/auth/login', {})).rejects.toThrow()

    expect(suscriptor).not.toHaveBeenCalled()
  })

  it('expira la sesión vencida antes de enviar la solicitud', async () => {
    vi.useFakeTimers()
    const { sesion, http } = await cargarModulos()
    const suscriptor = vi.fn()
    sesion.alExpirarSesion(suscriptor)
    sesion.iniciarSesion(sesionVigente(1))
    let cabecera = 'sin enviar'
    http.defaults.adapter = async (config) => {
      cabecera = config.headers.Authorization
      return { data: [], status: 200, statusText: 'OK', headers: {}, config }
    }

    vi.setSystemTime(Date.now() + 2 * 60 * 1000)
    await http.get('/consultas')
    vi.useRealTimers()

    expect(cabecera).toBeUndefined()
    expect(suscriptor).toHaveBeenCalled()
  })
})
