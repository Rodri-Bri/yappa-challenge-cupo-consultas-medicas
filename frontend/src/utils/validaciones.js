export const REGLAS_CAMPOS = Object.freeze({
  NOMBRE_MIN: 3,
  NOMBRE_MAX: 120,
  PATRON_NOMBRE: /^\p{L}[\p{L}\p{M} '.-]*[\p{L}.]$/u,
  PATRON_DNI: /^\d{7,8}$/,
  EMAIL_MIN: 6,
  EMAIL_MAX: 254,
  PATRON_EMAIL: /^[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}$/,
  PATRON_TELEFONO: /^\+?\d{8,15}$/,
  MOTIVO_MIN: 3,
  MOTIVO_MAX: 500,
  PATRON_USUARIO: /^[a-zA-Z0-9._-]{3,50}$/,
  PASSWORD_MAX: 128
})

const MENSAJES = Object.freeze({
  OBLIGATORIO: 'El campo es obligatorio.',
  NOMBRE_LARGO: `El nombre debe tener entre ${REGLAS_CAMPOS.NOMBRE_MIN} y ${REGLAS_CAMPOS.NOMBRE_MAX} caracteres.`,
  NOMBRE_FORMATO: 'El nombre solo puede contener letras, espacios, apóstrofos, puntos y guiones.',
  DNI_FORMATO: 'El DNI debe tener 7 u 8 dígitos, sin puntos ni espacios.',
  EMAIL_LARGO: `El email debe tener entre ${REGLAS_CAMPOS.EMAIL_MIN} y ${REGLAS_CAMPOS.EMAIL_MAX} caracteres.`,
  EMAIL_FORMATO: 'El email no tiene un formato válido.',
  TELEFONO_FORMATO: 'El teléfono debe tener entre 8 y 15 dígitos (puede empezar con +), sin espacios ni guiones.',
  SELECCION_OBLIGATORIA: 'Seleccioná una opción.',
  FECHA_INVALIDA: 'La fecha y hora no es válida.',
  FECHA_PASADA: 'La fecha y hora debe ser posterior al momento actual.',
  MOTIVO_LARGO: `El motivo debe tener entre ${REGLAS_CAMPOS.MOTIVO_MIN} y ${REGLAS_CAMPOS.MOTIVO_MAX} caracteres.`,
  CARACTERES_NO_PERMITIDOS: 'El texto contiene caracteres no permitidos.',
  USUARIO_FORMATO: 'El usuario solo puede contener letras, números, puntos, guiones y guiones bajos (3 a 50).',
  PASSWORD_LARGO: `La contraseña no puede superar los ${REGLAS_CAMPOS.PASSWORD_MAX} caracteres.`
})

const MILISEGUNDOS_POR_DIA = 24 * 60 * 60 * 1000
const PRIMER_CARACTER_IMPRIMIBLE = 32
const CARACTER_DELETE = 127

const esCaracterDeControl = (caracter) => {
  const codigo = caracter.charCodeAt(0)
  return codigo < PRIMER_CARACTER_IMPRIMIBLE || codigo === CARACTER_DELETE
}

const texto = (valor) => (typeof valor === 'string' ? valor.trim() : '')

const primeraFalla = (valor, reglas) => {
  for (const regla of reglas) {
    const mensaje = regla(valor)
    if (mensaje) return mensaje
  }
  return null
}

const obligatorio = (valor) => (texto(valor) === '' ? MENSAJES.OBLIGATORIO : null)
const largoEntre = (minimo, maximo, mensaje) => (valor) =>
  texto(valor).length < minimo || texto(valor).length > maximo ? mensaje : null
const cumplePatron = (patron, mensaje) => (valor) => (patron.test(texto(valor)) ? null : mensaje)
const sinCaracteresDeControl = (valor) =>
  [...(valor ?? '')].some(esCaracterDeControl) ? MENSAJES.CARACTERES_NO_PERMITIDOS : null
const identificadorSeleccionado = (valor) => (Number.isInteger(Number(valor)) && Number(valor) > 0 ? null : MENSAJES.SELECCION_OBLIGATORIA)

const fechaLejana = (diasMaximos) => `La fecha y hora no puede superar los ${diasMaximos} días de anticipación.`

const fechaFuturaDentroDelLimite = (ahora, diasMaximos) => (valor) => {
  if (texto(valor) === '') return MENSAJES.OBLIGATORIO
  const fecha = new Date(valor)
  if (Number.isNaN(fecha.getTime())) return MENSAJES.FECHA_INVALIDA
  if (fecha <= ahora) return MENSAJES.FECHA_PASADA
  if (diasMaximos && fecha - ahora > diasMaximos * MILISEGUNDOS_POR_DIA) return fechaLejana(diasMaximos)
  return null
}

const validar = (formulario, esquema) =>
  Object.fromEntries(
    Object.entries(esquema)
      .map(([campo, reglas]) => [campo, primeraFalla(formulario[campo], reglas)])
      .filter(([, mensaje]) => mensaje)
  )

export const validarAfiliado = (formulario) =>
  validar(formulario, {
    nombreCompleto: [obligatorio, largoEntre(REGLAS_CAMPOS.NOMBRE_MIN, REGLAS_CAMPOS.NOMBRE_MAX, MENSAJES.NOMBRE_LARGO), cumplePatron(REGLAS_CAMPOS.PATRON_NOMBRE, MENSAJES.NOMBRE_FORMATO)],
    dni: [obligatorio, cumplePatron(REGLAS_CAMPOS.PATRON_DNI, MENSAJES.DNI_FORMATO)],
    email: [obligatorio, largoEntre(REGLAS_CAMPOS.EMAIL_MIN, REGLAS_CAMPOS.EMAIL_MAX, MENSAJES.EMAIL_LARGO), cumplePatron(REGLAS_CAMPOS.PATRON_EMAIL, MENSAJES.EMAIL_FORMATO)],
    telefono: [obligatorio, cumplePatron(REGLAS_CAMPOS.PATRON_TELEFONO, MENSAJES.TELEFONO_FORMATO)]
  })

export const validarConsulta = (formulario, { ahora = new Date(), diasMaximos = null } = {}) =>
  validar(formulario, {
    afiliadoId: [identificadorSeleccionado],
    profesionalId: [identificadorSeleccionado],
    modalidad: [obligatorio],
    fechaHora: [fechaFuturaDentroDelLimite(ahora, diasMaximos)],
    motivo: [obligatorio, largoEntre(REGLAS_CAMPOS.MOTIVO_MIN, REGLAS_CAMPOS.MOTIVO_MAX, MENSAJES.MOTIVO_LARGO), sinCaracteresDeControl]
  })

export const validarLogin = (formulario) =>
  validar(formulario, {
    nombreUsuario: [obligatorio, cumplePatron(REGLAS_CAMPOS.PATRON_USUARIO, MENSAJES.USUARIO_FORMATO)],
    password: [(valor) => (!valor ? MENSAJES.OBLIGATORIO : null), (valor) => (valor.length > REGLAS_CAMPOS.PASSWORD_MAX ? MENSAJES.PASSWORD_LARGO : null)]
  })

export const tieneErrores = (errores) => Object.keys(errores).length > 0
