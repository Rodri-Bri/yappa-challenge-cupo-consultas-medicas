import { ref } from 'vue'
import { extraerError } from '../utils/errores'
import { tieneErrores } from '../utils/validaciones'

export const useEnvio = () => {
  const enviando = ref(false)
  const errorGeneral = ref('')
  const codigoError = ref(null)
  const errores = ref({})

  const limpiar = () => {
    errorGeneral.value = ''
    codigoError.value = null
    errores.value = {}
  }

  const validar = (erroresDetectados) => {
    limpiar()
    errores.value = erroresDetectados
    return !tieneErrores(erroresDetectados)
  }

  const ejecutar = async (accion) => {
    if (enviando.value) return undefined
    limpiar()
    enviando.value = true
    try {
      return await accion()
    } catch (error) {
      const detalle = extraerError(error)
      errores.value = detalle.campos
      errorGeneral.value = detalle.mensaje
      codigoError.value = detalle.codigo
      return undefined
    } finally {
      enviando.value = false
    }
  }

  return { enviando, errorGeneral, codigoError, errores, validar, ejecutar, limpiar }
}
