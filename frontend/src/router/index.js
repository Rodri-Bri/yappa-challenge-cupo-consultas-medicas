import { createRouter, createWebHashHistory } from 'vue-router'
import { RUTAS } from '../constants/rutas'
import { cerrarSesion, sesionVigente } from '../stores/sesion'
import AfiliadoFormulario from '../views/AfiliadoFormulario.vue'
import AfiliadosList from '../views/AfiliadosList.vue'
import ConsultaDetalle from '../views/ConsultaDetalle.vue'
import ConsultaNueva from '../views/ConsultaNueva.vue'
import ConsultasList from '../views/ConsultasList.vue'
import LoginView from '../views/LoginView.vue'

const routes = [
  { path: '/',                           redirect: '/consultas' },
  { path: '/login',                      name: RUTAS.LOGIN,            component: LoginView, meta: { publica: true } },
  { path: '/consultas',                  name: RUTAS.CONSULTAS,        component: ConsultasList },
  { path: '/consultas/nuevo',            name: RUTAS.CONSULTA_NUEVA,   component: ConsultaNueva },
  { path: '/consultas/:id(\\d+)',        name: RUTAS.CONSULTA_DETALLE, component: ConsultaDetalle, props: true },
  { path: '/afiliados',                  name: RUTAS.AFILIADOS,        component: AfiliadosList },
  { path: '/afiliados/nuevo',            name: RUTAS.AFILIADO_NUEVO,   component: AfiliadoFormulario },
  { path: '/afiliados/:id(\\d+)/editar', name: RUTAS.AFILIADO_EDICION, component: AfiliadoFormulario, props: true },
  { path: '/:pathMatch(.*)*',            redirect: '/consultas' }
]

const router = createRouter({
  history: createWebHashHistory(),
  routes
})

router.beforeEach((destino) => {
  const autenticado = sesionVigente()
  if (!autenticado) {
    cerrarSesion()
  }
  if (destino.meta.publica) {
    return autenticado ? { name: RUTAS.CONSULTAS } : true
  }
  return autenticado ? true : { name: RUTAS.LOGIN, query: { redirect: destino.fullPath } }
})

export default router
