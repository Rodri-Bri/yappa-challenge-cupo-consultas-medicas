import { http } from './http'

const datos = (promesa) => promesa.then((respuesta) => respuesta.data)
const id = (valor) => encodeURIComponent(valor)

export const authApi = {
  login: (credenciales) => datos(http.post('/auth/login', credenciales))
}

export const consultasApi = {
  getAll:             ()          => datos(http.get('/consultas')),
  getById:            (consultaId) => datos(http.get(`/consultas/${id(consultaId)}`)),
  create:             (data)      => datos(http.post('/consultas', data)),
  cancelar:           (consultaId) => datos(http.post(`/consultas/${id(consultaId)}/cancelacion`)),
  marcarInasistencia: (consultaId) => datos(http.post(`/consultas/${id(consultaId)}/inasistencia`)),
  registrarAtencion:  (consultaId) => datos(http.post(`/consultas/${id(consultaId)}/atencion`)),
  actualizarEstado:   (consultaId, data) => datos(http.put(`/consultas/${id(consultaId)}/estado`, data))
}

export const afiliadosApi = {
  getAll:    ()                  => datos(http.get('/afiliados')),
  getById:   (afiliadoId)        => datos(http.get(`/afiliados/${id(afiliadoId)}`)),
  getCupos:  (afiliadoId, anio)  => datos(http.get(`/afiliados/${id(afiliadoId)}/cupos`, { params: { anio } })),
  reactivar: (dni)               => datos(http.post('/afiliados/reactivacion', { dni })),
  create:    (data)              => datos(http.post('/afiliados', data)),
  update:    (afiliadoId, data)  => datos(http.put(`/afiliados/${id(afiliadoId)}`, data)),
  delete:    (afiliadoId)        => datos(http.delete(`/afiliados/${id(afiliadoId)}`))
}

export const profesionalesApi = {
  getAll: () => datos(http.get('/profesionales'))
}

export const agendaApi = {
  getParametros: () => datos(http.get('/agenda/parametros'))
}

export const sedesApi = {
  getAll: () => datos(http.get('/sedes'))
}
