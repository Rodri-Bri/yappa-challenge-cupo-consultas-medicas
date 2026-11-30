# Consultas de Afiliados

Sistema de gestión de consultas médicas para los afiliados de un plan de salud. Permite registrar afiliados, asignar consultas con profesionales de distintas especialidades y hacer seguimiento del estado de cada consulta. Incluye la política de cupo de consultas de nutrición del plan.

El detalle de los cambios, supuestos y alcance está en [docs/DOCUMENTO-TECNICO.md](docs/DOCUMENTO-TECNICO.md).

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22.12+](https://nodejs.org/) (requerido por Vite 8 y Vitest 5)

---

## Backend

### 1. Configurar los secretos locales (una sola vez)

La API no arranca si falta alguna configuración obligatoria. Los valores sensibles (clave de firma JWT y usuarios iniciales) no están en el repositorio: se guardan con `dotnet user-secrets` en el perfil del usuario.

Windows (PowerShell):

```powershell
cd backend
powershell -ExecutionPolicy Bypass -File .\scripts\configurar-secretos-locales.ps1
```

Linux / macOS:

```bash
cd backend
bash ./scripts/configurar-secretos-locales.sh
```

El script pide el usuario y la contraseña (mínimo 12 caracteres) de un **Administrador** y de un **Operador**, y genera una clave de firma JWT aleatoria.

### 2. Levantar la API

```bash
cd backend
dotnet run
```

El servidor levanta en **http://localhost:5000**.

La base de datos SQLite (`consultas.db`) se crea y migra automáticamente en la primera ejecución. En el ambiente `Development` se cargan los datos de demostración y los usuarios iniciales.

**Swagger:** http://localhost:5000/swagger (solo en `Development`). Para probar los endpoints: `POST /auth/login`, copiar el `token` y usar el botón **Authorize**.

**Health check:** http://localhost:5000/health (público, verifica la conexión a la base).

---

## Frontend

```bash
cd frontend
npm install
npm run dev
```

El cliente levanta en **http://localhost:5173**. La URL de la API se toma de `VITE_API_BASE_URL` (`.env.development`); si falta, la aplicación no inicia.

---

## Tests y calidad

```bash
cd backend
dotnet test
```

```bash
cd frontend
npm run lint
npm test
```

El backend compila con los analizadores de .NET (`8.0-recommended`) y los warnings como errores. El pipeline de `.github/workflows/ci.yml` corre build, tests, lint y la auditoría de dependencias vulnerables en cada push.

---

## Configuración

Toda la configuración está declarada en `backend/appsettings.json`. Los valores sensibles se informan por variables de entorno (`Seccion__Clave`) o user-secrets; si un valor obligatorio falta o es inválido, la aplicación falla al iniciar con un mensaje que indica qué configurar.

| Clave | Descripción |
|---|---|
| `Persistencia:CadenaConexion` | Cadena de conexión SQLite |
| `Persistencia:CargarDatosDemo` | Carga los datos de demostración (solo `true` en Development) |
| `Jwt:SigningKey` | **Secreto.** Clave de firma HMAC-SHA256 (mínimo 32 bytes) |
| `Jwt:Issuer` / `Jwt:Audience` / `Jwt:ExpiracionMinutos` | Emisor, audiencia y vigencia del token |
| `Cors:OrigenesPermitidos` | Orígenes exactos habilitados (sin comodines) |
| `Agenda:ZonaHoraria` | Zona horaria del negocio (`America/Argentina/Buenos_Aires`) |
| `Agenda:HorasMinimasCancelacion` | Anticipación mínima para cancelar (24) |
| `Agenda:DiasMaximosAnticipacion` | Máxima anticipación para agendar (365) |
| `CupoConsultas:Reglas` | Reglas de cupo: especialidad, modalidad, máximo anual y mensual |
| `LimiteLogin:*` | Intentos de login permitidos por IP y ventana |
| `LimitesApi:TamanioMaximoCuerpoBytes` | Tamaño máximo del cuerpo de las solicitudes |
| `AllowedHosts` | Hosts aceptados (`localhost` por defecto; en producción, el dominio real) |
| `UsuariosIniciales:Usuarios` | **Secreto.** Usuarios que se crean si la base no tiene ninguno |

---

## Estructura del proyecto

```
/
├── backend/     # API REST (.NET 8 · EF Core · SQLite · JWT · FluentValidation)
├── tests/       # Tests de backend (xUnit · FluentAssertions · WebApplicationFactory)
├── frontend/    # SPA (Vue 3 · Vite · Vitest · ESLint)
├── docs/        # Documento técnico
└── .github/     # Pipeline de CI
```
