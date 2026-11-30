import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

const sesionDePrueba = (minutos, rol = 'Operador') => ({
  token: 'token-de-prueba',
  expiraEnUtc: new Date(Date.now() + minutos * 60 * 1000).toISOString(),
  nombreUsuario: 'usuario.prueba',
  rol
})

const cargarModulo = async () => {
  vi.resetModules()
  return import('../src/stores/sesion')
}

describe('sesión', () => {
  beforeEach(() => sessionStorage.clear())
  afterEach(() => vi.useRealTimers())

  it('guarda la sesión y entrega el token mientras está vigente', async () => {
    const modulo = await cargarModulo()

    modulo.iniciarSesion(sesionDePrueba(30, 'Administrador'))

    expect(modulo.obtenerToken()).toBe('token-de-prueba')
    expect(modulo.esAdministrador.value).toBe(true)
    expect(JSON.parse(sessionStorage.getItem('consultas.sesion')).nombreUsuario).toBe('usuario.prueba')
  })

  it('no entrega el token cuando la sesión venció', async () => {
    const modulo = await cargarModulo()
    modulo.iniciarSesion(sesionDePrueba(30))

    vi.useFakeTimers()
    vi.setSystemTime(Date.now() + 31 * 60 * 1000)

    expect(modulo.sesionVigente()).toBe(false)
    expect(modulo.obtenerToken()).toBeNull()
  })

  it('descarta una sesión guardada que ya venció', async () => {
    sessionStorage.setItem('consultas.sesion', JSON.stringify(sesionDePrueba(-1)))

    const modulo = await cargarModulo()

    expect(modulo.estaAutenticado.value).toBe(false)
  })

  it('expira sola al llegar el vencimiento del token', async () => {
    vi.useFakeTimers()
    const modulo = await cargarModulo()
    const suscriptor = vi.fn()
    modulo.alExpirarSesion(suscriptor)
    modulo.iniciarSesion(sesionDePrueba(30))

    vi.advanceTimersByTime(30 * 60 * 1000 + 1)

    expect(modulo.estaAutenticado.value).toBe(false)
    expect(suscriptor).toHaveBeenCalledOnce()
  })

  it('al expirar limpia la sesión y avisa a los suscriptores', async () => {
    const modulo = await cargarModulo()
    const suscriptor = vi.fn()
    modulo.alExpirarSesion(suscriptor)
    modulo.iniciarSesion(sesionDePrueba(30))

    modulo.expirarSesion()

    expect(suscriptor).toHaveBeenCalledOnce()
    expect(sessionStorage.getItem('consultas.sesion')).toBeNull()
  })
})
