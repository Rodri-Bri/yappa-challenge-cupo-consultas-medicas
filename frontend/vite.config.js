import { defineConfig, loadEnv } from 'vite'
import vue from '@vitejs/plugin-vue'

const VARIABLE_API = 'VITE_API_BASE_URL'

const politicaDeContenido = (apiBaseUrl) => [
  "default-src 'self'",
  "script-src 'self'",
  "style-src 'self'",
  "img-src 'self' data:",
  `connect-src 'self' ${new URL(apiBaseUrl).origin}`,
  "object-src 'none'",
  "base-uri 'self'",
  "form-action 'self'"
].join('; ')

const politicaDeContenidoEnBuild = (apiBaseUrl) => ({
  name: 'politica-de-contenido',
  apply: 'build',
  transformIndexHtml: () => [{
    tag: 'meta',
    attrs: { 'http-equiv': 'Content-Security-Policy', content: politicaDeContenido(apiBaseUrl) },
    injectTo: 'head-prepend'
  }]
})

export default defineConfig(({ command, mode }) => {
  const apiBaseUrl = loadEnv(mode, process.cwd(), '')[VARIABLE_API]
  if (command === 'build' && !apiBaseUrl) {
    throw new Error(`Falta configurar la variable de entorno ${VARIABLE_API} para generar el build.`)
  }

  return {
    plugins: [vue(), ...(command === 'build' ? [politicaDeContenidoEnBuild(apiBaseUrl)] : [])],
    server: {
      port: 5173,
      strictPort: true
    },
    test: {
      environment: 'jsdom',
      include: ['tests/**/*.spec.js'],
      env: {
        [VARIABLE_API]: 'http://localhost:5000'
      }
    }
  }
})
