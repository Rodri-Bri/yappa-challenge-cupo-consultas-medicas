import { createApp } from 'vue'
import './assets/base.css'
import App from './App.vue'
import router from './router'
import { RUTAS } from './constants/rutas'
import { alExpirarSesion } from './stores/sesion'

alExpirarSesion(() => {
  const actual = router.currentRoute.value
  if (actual.name !== RUTAS.LOGIN) {
    router.replace({ name: RUTAS.LOGIN, query: { redirect: actual.fullPath, expirada: '1' } })
  }
})

createApp(App).use(router).mount('#app')
