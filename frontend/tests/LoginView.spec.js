import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createApp, nextTick } from 'vue'
import { createMemoryHistory, createRouter } from 'vue-router'

vi.mock('../src/services/api', () => ({
  authApi: { login: vi.fn() }
}))

const { authApi } = await import('../src/services/api')
const { default: LoginView } = await import('../src/views/LoginView.vue')
const { RUTAS } = await import('../src/constants/rutas')
const { obtenerToken, cerrarSesion } = await import('../src/stores/sesion')

const esperarPromesas = () => new Promise((resolver) => setTimeout(resolver))

const montar = async (ruta = '/login') => {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/login', name: RUTAS.LOGIN, component: LoginView },
      { path: '/consultas', name: RUTAS.CONSULTAS, component: { template: '<p>consultas</p>' } },
      { path: '/consultas/:id', component: { template: '<p>detalle</p>' } }
    ]
  })
  await router.push(ruta)
  const contenedor = document.createElement('div')
  document.body.appendChild(contenedor)
  const app = createApp({ template: '<router-view />' }).use(router)
  app.mount(contenedor)
  await router.isReady()
  return { contenedor, router, app }
}

const escribir = async (contenedor, selector, valor) => {
  const campo = contenedor.querySelector(selector)
  campo.value = valor
  campo.dispatchEvent(new Event('input'))
  await nextTick()
}

const enviar = async (contenedor) => {
  contenedor.querySelector('form').dispatchEvent(new Event('submit'))
  await esperarPromesas()
  await nextTick()
}

describe('LoginView', () => {
  let montado

  beforeEach(() => {
    sessionStorage.clear()
    cerrarSesion()
    vi.mocked(authApi.login).mockReset()
  })

  afterEach(() => {
    montado?.app.unmount()
    document.body.innerHTML = ''
  })

  it('valida en el cliente y no llama a la API si faltan datos', async () => {
    montado = await montar()

    await enviar(montado.contenedor)

    const errores = [...montado.contenedor.querySelectorAll('.error-campo')].map((nodo) => nodo.textContent)
    expect(errores).toEqual(['El campo es obligatorio.', 'El campo es obligatorio.'])
    expect(montado.contenedor.querySelector('#nombreUsuario').getAttribute('aria-invalid')).toBe('true')
    expect(authApi.login).not.toHaveBeenCalled()
  })

  it('muestra el mensaje del servidor si las credenciales son incorrectas y limpia la contraseña', async () => {
    vi.mocked(authApi.login).mockRejectedValue({
      response: { status: 401, data: { detail: 'Usuario o contraseña incorrectos.', codigo: 'CREDENCIALES_INVALIDAS' } }
    })
    montado = await montar()

    await escribir(montado.contenedor, '#nombreUsuario', 'admin')
    await escribir(montado.contenedor, '#password', 'clave-incorrecta')
    await enviar(montado.contenedor)

    expect(montado.contenedor.querySelector('.alerta-error').textContent).toContain('Usuario o contraseña incorrectos.')
    expect(montado.contenedor.querySelector('#password').value).toBe('')
    expect(obtenerToken()).toBeNull()
  })

  it('inicia sesión y redirige solo a destinos internos', async () => {
    vi.mocked(authApi.login).mockResolvedValue({
      token: 'token', expiraEnUtc: new Date(Date.now() + 60000).toISOString(), nombreUsuario: 'admin', rol: 'Administrador'
    })
    montado = await montar('/login?redirect=//sitio-malicioso.example')

    await escribir(montado.contenedor, '#nombreUsuario', 'admin')
    await escribir(montado.contenedor, '#password', 'una-clave-valida')
    await enviar(montado.contenedor)
    await esperarPromesas()

    expect(obtenerToken()).toBe('token')
    expect(montado.router.currentRoute.value.name).toBe(RUTAS.CONSULTAS)
  })
})
