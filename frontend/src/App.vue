<template>
  <div>
    <nav class="navbar">
      <span class="brand">Consultas de Afiliados</span>
      <div v-if="estaAutenticado" class="links">
        <router-link :to="{ name: RUTAS.CONSULTAS }">Consultas</router-link>
        <router-link :to="{ name: RUTAS.CONSULTA_NUEVA }">Nueva consulta</router-link>
        <router-link :to="{ name: RUTAS.AFILIADOS }">Afiliados</router-link>
        <span class="usuario">{{ sesion.actual.nombreUsuario }} ({{ sesion.actual.rol }})</span>
        <button class="salir" @click="salir">Salir</button>
      </div>
    </nav>
    <main class="main-content">
      <router-view />
    </main>
  </div>
</template>

<script setup>
import { useRouter } from 'vue-router'
import { RUTAS } from './constants/rutas'
import { cerrarSesion, estaAutenticado, sesion } from './stores/sesion'

const router = useRouter()

const salir = async () => {
  cerrarSesion()
  await router.replace({ name: RUTAS.LOGIN })
}
</script>

<style>
.navbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 24px;
  height: 56px;
  background: #1a73e8;
  color: #fff;
}
.brand {
  font-weight: 600;
  font-size: 18px;
}
.links {
  display: flex;
  align-items: center;
}
.links a {
  color: #fff;
  text-decoration: none;
  margin-left: 24px;
  font-size: 14px;
  opacity: 0.85;
}
.links a.router-link-active {
  opacity: 1;
  font-weight: 600;
  border-bottom: 2px solid #fff;
  padding-bottom: 2px;
}
.usuario {
  margin-left: 32px;
  font-size: 13px;
  opacity: 0.9;
}
.salir {
  margin-left: 12px;
  background: transparent;
  border: 1px solid #fff;
}
.main-content {
  padding: 32px 24px;
  max-width: 1200px;
  margin: 0 auto;
}
.encabezado {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 20px;
}
.encabezado h2 { margin-bottom: 0; }
table {
  width: 100%;
  border-collapse: collapse;
  background: #fff;
  border-radius: 6px;
  overflow: hidden;
  box-shadow: 0 1px 4px rgba(0,0,0,.08);
}
th, td {
  padding: 12px 16px;
  text-align: left;
  font-size: 14px;
  vertical-align: top;
}
th {
  background: #f0f4f8;
  font-weight: 600;
  color: #555;
}
tr:not(:last-child) td {
  border-bottom: 1px solid #eee;
}
button, .boton {
  padding: 6px 14px;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 13px;
  background: #1a73e8;
  color: #fff;
  text-decoration: none;
  display: inline-block;
}
button:hover, .boton:hover { background: #1558b0; }
button:disabled { opacity: 0.6; cursor: not-allowed; }
.btn-danger { background: #d32f2f; }
.btn-danger:hover { background: #b71c1c; }
.form-group {
  margin-bottom: 18px;
}
.form-group label {
  display: block;
  font-size: 13px;
  font-weight: 600;
  margin-bottom: 6px;
  color: #555;
}
.form-group input,
.form-group select {
  width: 100%;
  padding: 9px 12px;
  border: 1px solid #ccc;
  border-radius: 4px;
  font-size: 14px;
}
.form-group.con-error input,
.form-group.con-error select {
  border-color: #d32f2f;
}
.error-campo {
  color: #d32f2f;
  font-size: 12px;
  margin-top: 4px;
}
.alerta {
  padding: 10px 14px;
  border-radius: 4px;
  margin: 12px 0;
  font-size: 14px;
}
.alerta-error  { background: #fdecea; color: #8a1c1c; }
.alerta-exito  { background: #e8f5e9; color: #1b5e20; }
.alerta-info   { background: #eef4fd; color: #0d47a1; }
.card {
  background: #fff;
  border-radius: 6px;
  padding: 24px;
  box-shadow: 0 1px 4px rgba(0,0,0,.08);
}
h2 {
  margin-bottom: 20px;
  font-size: 20px;
}
</style>
