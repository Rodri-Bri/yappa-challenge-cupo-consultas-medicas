export const ESTADOS = Object.freeze({
  PENDIENTE: 'Pendiente',
  CONFIRMADO: 'Confirmado',
  CANCELADO: 'Cancelado',
  ATENDIDO: 'Atendido',
  INASISTENCIA: 'Inasistencia'
})

export const MODALIDADES = Object.freeze({
  PRESENCIAL: 'Presencial',
  VIRTUAL: 'Virtual'
})

export const ROLES = Object.freeze({
  ADMINISTRADOR: 'Administrador',
  OPERADOR: 'Operador'
})

export const CODIGOS_ERROR = Object.freeze({
  DNI_DE_AFILIADO_DADO_DE_BAJA: 'DNI_DE_AFILIADO_DADO_DE_BAJA'
})

export const ACCIONES_POR_ESTADO = Object.freeze({
  [ESTADOS.CONFIRMADO]: { etiqueta: 'Confirmar', confirmacion: '¿Confirmar la consulta?', peligrosa: false },
  [ESTADOS.ATENDIDO]: { etiqueta: 'Registrar atención', confirmacion: '¿Registrar la atención de la consulta?', peligrosa: false },
  [ESTADOS.INASISTENCIA]: { etiqueta: 'Marcar inasistencia', confirmacion: '¿Marcar la consulta como inasistencia?', peligrosa: false },
  [ESTADOS.CANCELADO]: { etiqueta: 'Cancelar consulta', confirmacion: '¿Cancelar la consulta? Esta acción no se puede deshacer.', peligrosa: true }
})

export const NOMBRES_MESES = Object.freeze([
  'enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio',
  'julio', 'agosto', 'septiembre', 'octubre', 'noviembre', 'diciembre'
])
