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


      <button type="submit" :disabled="enviando">{{ enviando ? 'Guardando...' : 'Confirmar consulta' }}</button>
    </form>
  </div>
</template>

<script setup>
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import CampoFormulario from '../components/CampoFormulario.vue'
import MensajeAlerta from '../components/MensajeAlerta.vue'
import { useEnvio } from '../composables/useEnvio'
import { MODALIDADES } from '../constants/dominio'
import { RUTAS } from '../constants/rutas'
import { afiliadosApi, agendaApi, consultasApi, profesionalesApi } from '../services/api'
import { aValorDatetimeLocal } from '../utils/formato'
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
const parametrosAgenda = ref(null)
const fechaMinima = aValorDatetimeLocal(new Date())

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
</style>
