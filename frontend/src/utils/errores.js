import { MENSAJES } from '../constants/mensajes'

const primerMensaje = (mensajes) => (Array.isArray(mensajes) ? mensajes[0] : mensajes)

export const extraerError = (error) => {
  const respuesta = error?.response
  if (!respuesta) {
    return { status: null, codigo: null, mensaje: MENSAJES.SIN_CONEXION, campos: {} }
  }

  const problema = respuesta.data && typeof respuesta.data === 'object' ? respuesta.data : {}
  const campos = Object.fromEntries(
    Object.entries(problema.errors ?? {}).map(([campo, mensajes]) => [campo, primerMensaje(mensajes)])
  )

  return {
    status: respuesta.status,
    codigo: problema.codigo ?? null,
    mensaje: problema.detail ?? MENSAJES.ERROR_GENERICO,
    campos
  }
}
