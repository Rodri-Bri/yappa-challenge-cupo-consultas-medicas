const leerVariableObligatoria = (nombre) => {
  const valor = import.meta.env[nombre]
  if (typeof valor !== 'string' || valor.trim() === '') {
    throw new Error(`Falta configurar la variable de entorno ${nombre}.`)
  }
  return valor.trim()
}

const leerUrlObligatoria = (nombre) => {
  const valor = leerVariableObligatoria(nombre)
  let url
  try {
    url = new URL(valor)
  } catch {
    throw new Error(`La variable de entorno ${nombre} no es una URL válida.`)
  }
  if (!['http:', 'https:'].includes(url.protocol)) {
    throw new Error(`La variable de entorno ${nombre} debe usar http o https.`)
  }
  return valor.replace(/\/+$/, '')
}

export const env = Object.freeze({
  apiBaseUrl: leerUrlObligatoria('VITE_API_BASE_URL')
})
