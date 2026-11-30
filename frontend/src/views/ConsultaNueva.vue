<template>
  <div class="card formulario">
    <h2>Nueva consulta</h2>
    <MensajeAlerta :mensaje="errorGeneral" />
    <form novalidate @submit.prevent="guardar">
      <CampoFormulario id="afiliadoId" v-slot="{ campoId, invalido, idError }" etiqueta="Afiliado" :error="errores.afiliadoId">
        <select :id="campoId" v-model="formulario.afiliadoId" :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined">
          <option value="">Seleccioná un afiliado</option>
          <option v-for="a in afiliados" :key="a.id" :value="a.id" :disabled="a.bloqueado">
            {{ a.nombreCompleto }} — DNI {{ a.dni }}{{ a.bloqueado ? ' (bloqueado)' : '' }}
          </option>
        </select>
      </CampoFormulario>
      <CampoFormulario id="profesionalId" v-slot="{ campoId, invalido, idError }" etiqueta="Profesional" :error="errores.profesionalId">
        <select :id="campoId" v-model="formulario.profesionalId" :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined">
          <option value="">Seleccioná un profesional</option>
          <option v-for="p in profesionales" :key="p.id" :value="p.id">
            {{ p.nombreCompleto }} — {{ p.especialidad }} ({{ p.sede }})
          </option>
        </select>
      </CampoFormulario>
      <CampoFormulario id="modalidad" v-slot="{ campoId, invalido, idError }" etiqueta="Modalidad" :error="errores.modalidad">
        <select :id="campoId" v-model="formulario.modalidad" :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined">
          <option v-for="modalidad in Object.values(MODALIDADES)" :key="modalidad" :value="modalidad">{{ modalidad }}</option>
        </select>
      </CampoFormulario>
      <CampoFormulario id="fechaHora" v-slot="{ campoId, invalido, idError }" etiqueta="Fecha y hora" :error="errores.fechaHora">
        <input
          :id="campoId" v-model="formulario.fechaHora" type="datetime-local" :min="fechaMinima"
          :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
        />
      </CampoFormulario>
      <CampoFormulario id="motivo" v-slot="{ campoId, invalido, idError }" etiqueta="Motivo" :error="errores.motivo">
        <input
          :id="campoId" v-model="formulario.motivo" type="text" placeholder="Motivo de la consulta"
          :maxlength="REGLAS_CAMPOS.MOTIVO_MAX" :aria-invalid="invalido" :aria-describedby="invalido ? idError : undefined"
        />
        <small class="contador">{{ formulario.motivo.length }}/{{ REGLAS_CAMPOS.MOTIVO_MAX }}</small>
      </CampoFormulario>

      <div v-if="cupoAplicable" :class="['aviso-cupo', { advertencia: avisoCupo }]" aria-live="polite">
        <ResumenCupos :cupos="[cupoAplicable]" />
        <p v-if="avisoCupo">{{ avisoCupo }}</p>
      </div>

      <button type="submit" :disabled="enviando">{{ enviando ? 'Guardando...' : 'Confirmar consulta' }}</button>
    </form>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import CampoFormulario from '../components/CampoFormulario.vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import ResumenCupos from '../components/ResumenCupos.vue'
import { useEnvio } from '../composables/useEnvio'
import { MODALIDADES } from '../constants/dominio'
import { RUTAS } from '../constants/rutas'
import { afiliadosApi, agendaApi, consultasApi, profesionalesApi } from '../services/api'
import { aValorDatetimeLocal, nombreDeMes, normalizarTexto } from '../utils/formato'
import { REGLAS_CAMPOS, validarConsulta } from '../utils/validaciones'

const router = useRouter()
const { enviando, errorGeneral, errores, validar, ejecutar } = useEnvio()

const formulario = reactive({
  afiliadoId: '',
  profesionalId: '',
  modalidad: MODALIDADES.PRESENCIAL,
  fechaHora: '',
  motivo: ''
})
const afiliados = ref([])
const profesionales = ref([])
const cupos = ref([])
const parametrosAgenda = ref(null)
const fechaMinima = aValorDatetimeLocal(new Date())

const profesionalSeleccionado = computed(() => profesionales.value.find((p) => p.id === formulario.profesionalId))
const fechaSeleccionada = computed(() => (formulario.fechaHora ? new Date(formulario.fechaHora) : null))
const anioConsulta = computed(() => fechaSeleccionada.value?.getFullYear() ?? new Date().getFullYear())

const cupoAplicable = computed(() =>
  cupos.value.find((cupo) =>
    cupo.modalidad === formulario.modalidad &&
    normalizarTexto(cupo.especialidad) === normalizarTexto(profesionalSeleccionado.value?.especialidad)))

const avisoCupo = computed(() => {
  const cupo = cupoAplicable.value
  if (!cupo) return ''
  if (cupo.disponibles === 0) return `El afiliado ya no tiene consultas disponibles en ${cupo.anio}.`
  const mes = fechaSeleccionada.value ? fechaSeleccionada.value.getMonth() + 1 : null
  return mes && cupo.mesesCompletos.includes(mes)
    ? `El afiliado ya tiene una consulta en ${nombreDeMes(mes)}: el plan permite ${cupo.maximoMensual} por mes.`
    : ''
})

watch([() => formulario.afiliadoId, anioConsulta], async ([afiliadoId, anio], _anteriores, alInvalidar) => {
  let vigente = true
  alInvalidar(() => { vigente = false })
  cupos.value = []
  if (!afiliadoId) return
  const resultado = await afiliadosApi.getCupos(afiliadoId, anio).catch(() => [])
  if (vigente) {
    cupos.value = resultado
  }
})

const guardar = async () => {
  if (!validar(validarConsulta(formulario, { diasMaximos: parametrosAgenda.value?.diasMaximosAnticipacion }))) return

  const creada = await ejecutar(() => consultasApi.create({
    afiliadoId: Number(formulario.afiliadoId),
    profesionalId: Number(formulario.profesionalId),
    modalidad: formulario.modalidad,
    fechaHora: formulario.fechaHora,
    motivo: formulario.motivo.trim()
  }))
  if (creada) {
    await router.push({ name: RUTAS.CONSULTA_DETALLE, params: { id: creada.id } })
  }
}

onMounted(async () => {
  const [listaAfiliados, listaProfesionales, parametros] = (await ejecutar(() =>
    Promise.all([afiliadosApi.getAll(), profesionalesApi.getAll(), agendaApi.getParametros()]))) ?? [[], [], null]
  afiliados.value = listaAfiliados
  profesionales.value = listaProfesionales
  parametrosAgenda.value = parametros
})
</script>

<style scoped>
.formulario { max-width: 560px; }
.contador { display: block; text-align: right; font-size: 12px; color: #777; margin-top: 4px; }
.aviso-cupo { background: #eef4fd; border-radius: 4px; padding: 10px 12px; margin-bottom: 18px; font-size: 13px; }
.aviso-cupo.advertencia { background: #fdecea; color: #8a1c1c; }
</style>
