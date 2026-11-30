# Challenge Desarrollador .NET — Documento técnico

**Repositorio:** [completar con el link al repositorio]

## 1. Resumen

El trabajo se dividió en las dos partes del enunciado:

- **Parte 1, intervención del código existente.** El código base no compilaba. Además tenía errores de reglas de negocio, problemas de seguridad graves (API sin autenticación que expone datos personales y de salud, CORS abierto, cancelaciones por GET, asignación masiva de campos) y problemas de diseño (entidades expuestas en la API, fechas mezcladas entre hora local y UTC, borrado físico de afiliados). Todos están corregidos y se detallan en la sección 2.
- **Parte 2, nueva funcionalidad.** La política de cupo de consultas de nutrición quedó en una regla de dominio pura, configurable y cubierta por tests. Se aplica al crear consultas y se informa al usuario antes de confirmar.

Se mantuvo el stack del enunciado: .NET 8, EF Core con SQLite, Swagger y Vue 3 con Vite. Los cambios de contrato de la API están listados en la sección 7, porque el enunciado plantea que el sistema está en producción.

## 2. Parte 1: problemas encontrados y cambios

Cada problema indica el archivo y la línea del código original donde se encontró.

### 2.1 Bloqueantes

| Problema | Cambio |
|---|---|
| `backend/Controllers/AfiliadosController.cs:50`: `AfiliadosController.Update` usaba `afiliado.Nombre`, una propiedad que no existe. La solución no compilaba. | Se corrigió dentro del rediseño del alta y la edición (DTO `AfiliadoRequest`). |
| `backend/Controllers/ConsultasController.cs:102`: `ConsultasController` usaba `IsInCurrentYear()` sin el `using` correspondiente. Tampoco compilaba. | La regla pasó al dominio (`Consulta.CambiarEstado`) y usa el reloj de negocio. |

### 2.2 Reglas de negocio

| Problema | Impacto | Cambio |
|---|---|---|
| `backend/Controllers/ConsultasController.cs:74`: La cancelación validaba 23 horas, pero el mensaje decía 24. | Se cancelaban consultas fuera de plazo. | El plazo es configurable (`Agenda:HorasMinimasCancelacion = 24`) y está testeado en el borde exacto. |
| `backend/Controllers/ConsultasController.cs:110-119`: No había control de estados: se podía cancelar una consulta atendida, atender una cancelada y `PUT /estado` aceptaba cualquier valor. | Datos inconsistentes. Reactivar una consulta cancelada permitía **evadir el cupo**. | Máquina de estados en el dominio (`MaquinaEstadosConsulta`): Pendiente → Confirmado / Cancelado / Atendido / Inasistencia; Confirmado → Cancelado / Atendido / Inasistencia; los demás estados son finales. Todos los endpoints pasan por `Consulta.CambiarEstado`. |
| `backend/Controllers/ConsultasController.cs:102`: Se podía registrar la atención de una consulta futura (solo se validaba el año). | Atenciones ficticias. | Atención e inasistencia solo para consultas cuya fecha ya pasó. Se mantiene la regla existente de "solo del año en curso". |
| `backend/Controllers/ConsultasController.cs:41`: Se aceptaban consultas con fecha pasada, sin motivo o con modalidad inválida. | Datos basura. | Validación con FluentValidation: fecha futura (hasta 365 días), motivo de 3 a 500 caracteres sin caracteres de control, ids válidos y modalidad del enum. |
| `backend/Controllers/ConsultasController.cs:43-48`: No se verificaba `isActive` del afiliado. | Afiliados dados de baja podían agendar. | Se valida afiliado existente, activo y no bloqueado. |
| `backend/Controllers/ConsultasController.cs:54-57`: La superposición de horario solo se controlaba para el profesional. | Un afiliado podía tener dos consultas a la misma hora. | Se controla también para el afiliado. Además, un índice único filtrado (`ProfesionalId, FechaHora` en consultas no canceladas) protege ante concurrencia. |
| `backend/Controllers/AfiliadosController.cs:65` y `backend/Data/AppDbContext.cs:29`: `DELETE /afiliados` hacía borrado físico con `ON DELETE SET NULL`. | Se perdía el historial clínico y administrativo. Además, borrar y volver a crear un afiliado **reiniciaba su cupo**. | Baja lógica (`isActive = false`), solo para el rol Administrador. Se rechaza si el afiliado tiene consultas futuras activas; la verificación y la baja corren en la misma transacción para que no se cuele un alta de consulta en el medio. La FK pasa a `RESTRICT`. |
| `backend/Controllers/AfiliadosController.cs:35-42`: No se validaba el DNI duplicado. | Afiliados repetidos. | Validación en el servicio más índice único. Si el DNI pertenece a un afiliado dado de baja, se responde con un código específico y el Administrador puede **reactivarlo** (`POST /afiliados/reactivacion`), con lo que se conserva su historial y su cupo. |
| Dos usuarios podían cambiar el estado de la misma consulta al mismo tiempo. | El último en guardar pisaba al primero sin enterarse. | Concurrencia optimista: el estado funciona como token de concurrencia; el segundo recibe 409 `MODIFICACION_CONCURRENTE`. |
| `backend/Models/Afiliado.cs:11`: `ConsultasUsadas` es un contador desnormalizado que nunca se actualiza. Los datos semilla ya eran inconsistentes: contaba consultas virtuales y del año anterior. | No sirve como fuente de verdad. | El cupo se calcula siempre desde las consultas. El campo se deja de exponer, pero se conserva en la base (ver sección 7). |
| `backend/Controllers/ConsultasController.cs:61`, `:74`, `:88` y `backend/Data/DbSeeder.cs:11`: Se mezclaba `DateTime.Now` (hora del servidor) con `DateTime.UtcNow`. | Comparaciones de plazos que dependen de dónde corre el servidor. | `IRelojNegocio`, basado en `TimeProvider`: la fecha de la consulta es hora local de Argentina (zona configurable) y las fechas de auditoría son UTC. Esto también hace testeables las reglas que dependen de la fecha. |
| `backend/Program.cs:32-37`: Los datos de demostración se cargaban en cualquier ambiente. | Afiliados ficticios en producción. | Se cargan solo si `Persistencia:CargarDatosDemo = true` (Development). |
| `backend/Data/DbSeeder.cs:83-87`: Según el día en que se cargaban, los datos de demostración dejaban consultas "Atendido" con fecha futura. | Estados que el propio dominio prohíbe. | Al sembrar, una consulta futura con estado final se carga como Pendiente: sigue consumiendo cupo y cada escenario conserva su intención. |

### 2.3 Seguridad

| Problema | Cambio |
|---|---|
| `backend/Program.cs:42-43`: API sin autenticación: cualquiera podía leer DNI, email, teléfono y datos de salud, y borrar afiliados. | JWT Bearer (HMAC-SHA256) con validación de emisor, audiencia, vigencia, algoritmo y firma. **Todo endpoint requiere autenticación por defecto** (política *fallback*); solo `POST /auth/login` es anónimo. Roles: Administrador y Operador. La baja de afiliados es solo para el Administrador. |
| Contraseñas | Hash PBKDF2 con `PasswordHasher` de ASP.NET Core Identity. El login responde igual ante un usuario inexistente o una contraseña incorrecta, y verifica un hash ficticio para no revelar por tiempo de respuesta si el usuario existe. |
| Fuerza bruta en el login | Límite de intentos por IP (`LimiteLogin`) y, además, bloqueo temporal por usuario después de 5 intentos fallidos (15 minutos), con respuesta 429. El bloqueo se aplica aunque el usuario no exista, para no revelar cuáles existen. Si la API corre detrás de un proxy, se configuran sus IP en `Proxy:ProxiesConocidos` para que el límite use la IP real del cliente (`X-Forwarded-For` solo se acepta de esos proxies). |
| `backend/Program.cs:20-28`: CORS con `AllowAnyOrigin`, cualquier método y cualquier cabecera. | Lista explícita de orígenes, validada al iniciar (sin `*`, sin rutas, solo http o https), con métodos y cabeceras acotados y sin credenciales. |
| `backend/Controllers/ConsultasController.cs:68`: Cancelación por `GET /consultas/cancelar/{id}`. | Pasa a `POST /consultas/{id}/cancelacion`. Un GET que modifica estado lo puede disparar un link, un prefetch o un crawler. |
| `backend/Controllers/ConsultasController.cs:41` y `backend/Controllers/AfiliadosController.cs:35`, `:45`: Asignación masiva (*over-posting*): los endpoints recibían entidades de EF, así que se podía enviar `bloqueado`, `consultasUsadas`, `id`, `estado` o incluso un afiliado anidado. | DTOs de entrada específicos. La deserialización rechaza campos desconocidos (`UnmappedMemberHandling.Disallow`) y enums numéricos (por ejemplo `"estado": 99`). |
| `backend/Program.cs:11-12`: Exposición de datos: el listado de consultas devolvía el afiliado completo; `ReferenceHandler.IgnoreCycles` ocultaba el problema de serializar entidades. | DTOs de salida: el listado de consultas solo trae nombre del afiliado; el DNI solo aparece en el detalle. |
| Errores sin formato ni control, con riesgo de exponer detalles internos. | Manejador global (`IExceptionHandler`) que responde con *ProblemDetails* (RFC 7807), un `codigo` estable y un `traceId`. Los mensajes de deserialización se reemplazan por textos genéricos, sin nombres de tipos internos. Solo las violaciones de unicidad se informan como 409; cualquier otro error de base se trata como error interno y se registra completo. Las solicitudes que cancela el cliente no se registran como error. |
| `backend/Program.cs:39-40`: Swagger expuesto siempre. | Solo en Development. Incluye el esquema Bearer para probar con token. |
| `backend/Program.cs:7` y `backend/appsettings.json:8`: Cadena de conexión fija en el código y `AllowedHosts: "*"`. | Configuración tipada y validada al iniciar (patrón Options con `ValidateOnStart`). Si falta la clave JWT, CORS, la zona horaria, los hosts permitidos o cualquier valor obligatorio, la aplicación no levanta e indica qué falta. Fuera de Development no se acepta `AllowedHosts: "*"`. No hay valores por defecto en el código. |
| `backend/appsettings.json:4`: Logs | EF Core en nivel `Warning` (no se registran consultas SQL), `EnableSensitiveDataLogging(false)` explícito y mensajes de log centralizados (`LoggerMessage`) que solo registran identificadores y códigos de error, nunca DNI, emails, nombres ni credenciales. |
| Cabeceras HTTP | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Content-Security-Policy` y `Cache-Control: no-store` en respuestas con datos personales. Se quita la cabecera `Server`. HSTS y redirección a HTTPS fuera de Development. Límite de tamaño de cuerpo configurable. |
| Dependencias con vulnerabilidades conocidas: SQLite nativo transitivo de EF Core, axios 1.7 y el servidor de desarrollo de Vite y esbuild. | Paquetes actualizados: `dotnet list package --vulnerable` y `npm audit` sin hallazgos. |

### 2.4 Frontend

| Problema | Cambio |
|---|---|
| `frontend/src/services/api.js:3`: URL de la API fija en el código. | `VITE_API_BASE_URL` obligatoria: la aplicación no inicia si falta o no es una URL válida, y el build de producción falla sin ella. |
| `frontend/src/views/ConsultaDetalle.vue:77-82` y `frontend/src/views/ConsultasList.vue:63-65`: Cancelar y marcar inasistencia no tenían manejo de errores ni actualizaban la pantalla. | Todas las acciones muestran el mensaje del backend y actualizan el estado en pantalla. |
| `frontend/src/views/ConsultaDetalle.vue:18`: Selector de estado libre y botón "Cancelar" en cualquier consulta. | El backend informa las transiciones permitidas de cada consulta y la UI solo ofrece esas acciones, con confirmación. |
| `frontend/src/views/ConsultaNueva.vue:71-84`: Formularios sin validación; errores con `alert()` genérico. | Validación en cliente con las mismas reglas que el backend, errores por campo (accesibles con `aria-invalid` y `aria-describedby`) y mensajes del servidor. |
| Sin login | Pantalla de login, guard de rutas y token en `sessionStorage`. La sesión se cierra sola al vencer el token (temporizador) o ante cualquier 401 de la API, y redirige al login con aviso. La redirección posterior al login solo acepta rutas internas, para evitar *open redirect*. |
| Faltaban alta y edición de afiliados, aunque la API las tenía. | Formulario de alta y edición, con opción de reactivar (Administrador) cuando el DNI es de un afiliado dado de baja. |
| — | Los parámetros de agenda (anticipación máxima) y los meses completos del cupo vienen del backend: el frontend no repite valores configurables. |
| — | CSP en el build de producción (`script-src 'self'`, `connect-src` limitado a la API). |

### 2.5 Estructura

Se mantuvo un único proyecto de API organizado por responsabilidad para no sobredimensionar la solución: `Controllers`, `Contracts` (DTOs), `Services`, `Models` (dominio), `Validators`, `Data`, `Security`, `Configuration`, `Web` y `Logging`. Los controladores solo delegan. Las reglas viven en el dominio (`Consulta`, `MaquinaEstadosConsulta`, `PoliticaCupo`) y no dependen de EF ni de HTTP. Los textos de error, códigos, límites y patrones de validación están centralizados en constantes (`ErroresNegocio`, `ReglasDeCampos`, `MensajesValidacion`, `ConstantesHttp`; en el frontend, `constants/` y `utils/validaciones.js`).

## 3. Parte 2: política de cupo de consultas

> "El plan incluye 6 consultas de nutrición por año, no más de 1 por mes. Las consultas no usadas no se acumulan. Aplica a consultas presenciales."

### Diseño

- **Regla de dominio pura** (`Models/Cupos/PoliticaCupo.cs`): recibe la regla, el historial de consultas del afiliado y la fecha solicitada, y devuelve el error o `null`. No conoce EF ni HTTP, por eso se testea con casos simples.
- **Regla configurable** (`CupoConsultas:Reglas`): especialidad, modalidad, máximo anual y máximo mensual. La regla del enunciado queda declarada en `appsettings.json` y se valida al iniciar (máximos positivos, mensual menor o igual que anual, modalidad obligatoria). Agregar otro cupo, por ejemplo de kinesiología, no requiere cambiar código.
- **Aplicación**: `CupoConsultasService` se invoca al crear una consulta, dentro de la misma transacción que la verificación de horarios y la inserción. En SQLite la transacción toma el lock de escritura al comenzar (`BEGIN IMMEDIATE`), así que dos altas simultáneas del mismo afiliado no pueden pasar ambas el control.
- **Información al usuario**: `GET /afiliados/{id}/cupos?anio=` devuelve utilizadas, **disponibles reales**, meses usados y meses completos. "Disponibles" respeta la no acumulación: considera lo que queda del tope anual y también los meses que todavía se pueden usar (por ejemplo, en diciembre sin consultas informa 1, no 6). El listado de afiliados muestra el cupo del año y el formulario de nueva consulta avisa antes de confirmar si el mes o el año ya están cubiertos. El backend sigue siendo la única fuente de verdad.
- **Respuesta**: 422 con código `CUPO_ANUAL_AGOTADO` o `CUPO_MENSUAL_AGOTADO` y un mensaje en lenguaje de negocio.

### Verificación con los datos semilla

| Afiliado | Situación | Resultado |
|---|---|---|
| Gonzalo Herrera | Sin historial de nutrición | Puede agendar |
| Mariana López | 5 consultas (junio a octubre) | Puede agendar 1 más en un mes libre; la séptima se rechaza |
| Roberto Quintana | 6 consultas en el año | Rechazo por cupo anual |
| Sofía Vargas | Ya tuvo una en el mes actual | Rechazo en el mismo mes; puede agendar el mes siguiente |
| Diego Fernández | Una virtual y una presencial cancelada | Ninguna cuenta: puede agendar |
| Laura Giménez | Una inasistencia y una pendiente futura | Las dos consumen cupo (ver supuestos) |
| Facundo Sosa | Bloqueado | Rechazo por bloqueo, antes de evaluar el cupo |
| Carolina Méndez | Nutrición del año anterior y cardiología de este año | No cuentan: puede agendar |

## 4. Supuestos ante puntos ambiguos

1. **"Por año" es año calendario** (1/1 al 31/12), no 12 meses móviles ni el aniversario del alta. Se toma el año **de la fecha de la consulta solicitada**, no el de la fecha en que se pide: una consulta agendada en diciembre para enero cuenta para el año siguiente.
2. **"No más de 1 por mes" es mes calendario** (por ejemplo, el 31/12 y el 2/1 son meses distintos).
3. **Qué consume cupo**: Pendiente, Confirmado, Atendido e Inasistencia. **Cancelado no consume**: cancelar libera el cupo. Las consultas futuras pendientes reservan cupo; si no lo hicieran, un afiliado podría reservar los 12 meses de una vez. La inasistencia consume porque el turno quedó reservado y no se pudo ofrecer a otro afiliado. Si el negocio decidiera lo contrario, el cambio está en un único punto (`MaquinaEstadosConsulta.ConsumeCupo`).
4. **"No se acumulan"**: lo no usado de un mes o de un año no se traslada. Con la evaluación por año y mes calendario esto se cumple sin lógica adicional: por ejemplo, en diciembre sin consultas previas solo se puede tomar una.
5. **"Consultas de nutrición"** son las de profesionales con especialidad Nutrición. La especialidad es texto libre en la base, así que la comparación ignora mayúsculas, tildes y espacios.
6. **"Aplica a consultas presenciales"**: las virtuales no tienen tope y no consumen el cupo presencial.
7. **Alcance por plan**: hoy todos los afiliados tienen "Plan Integral", así que la regla aplica a todos.
8. **Turnos**: no hay una duración definida, así que la superposición se controla por fecha y hora exactas (a nivel de minuto).
9. **Zona horaria**: las fechas de las consultas son hora local de Argentina, igual que el `datetime-local` del frontend.
10. **Cancelación**: se toma como correcta la regla de 24 horas del mensaje, no las 23 horas del código.

## 5. Tests

**Backend: 163 tests** (xUnit y FluentAssertions).

- Dominio: política de cupo (incluido el cupo disponible sin acumulación), máquina de estados y normalización de texto.
- Validadores, incluidos intentos de inyección en los campos.
- Configuración: la aplicación falla sin clave JWT, con orígenes CORS inseguros, sin hosts permitidos, con IP de proxy inválidas o con reglas de cupo inválidas.
- Seguridad: bloqueo de login por usuario (umbral, vencimiento y normalización del nombre).
- Servicios contra SQLite real con las migraciones aplicadas, incluida la concurrencia optimista y la reactivación de afiliados.
- Manejador de errores: un error inesperado no filtra detalles internos y cada tipo de error se mapea a su código HTTP.
- Integración con `WebApplicationFactory`: 401 y 403, token vigente firmado con otra clave, login sin enumeración de usuarios, límite de intentos (429), CORS, cabeceras de seguridad, fechas UTC al leer, cupo de punta a punta, campos no admitidos, cancelación por GET eliminada, health check y arranque fallido sin clave JWT.
- Las fechas se fijan con `FakeTimeProvider`, así que los resultados no dependen del día en que se corren.

**Frontend: 51 tests** (Vitest): validaciones, interpretación de *ProblemDetails*, sesión y vencimiento automático, interceptores HTTP (token y 401), redirección segura y el componente de login.

## 6. Calidad y operación

- **Historial de cambios**: la rama `feature/cupo-consultas-nutricion` sale de `develop` y separa los cambios en commits por tipo (correcciones de compilación, correcciones del backend, correcciones del frontend, nueva funcionalidad, calidad y documentación), de modo que cada uno se puede revisar o revertir por separado.
- **Análisis estático**: el backend compila con los analizadores de .NET (`8.0-recommended`) y los warnings como errores, con configuración común en `Directory.Build.props`, estilo en `.editorconfig` y SDK fijado en `global.json`. El frontend usa ESLint con reglas de Vue y de seguridad (prohíbe `v-html`, `eval` y `console`).
- **Integración continua** (`.github/workflows/ci.yml`): en cada push corre el build con analizadores, los tests de backend y frontend, el lint, el build de producción y la auditoría de dependencias vulnerables de NuGet y npm.
- **Health check** público en `/health`: verifica la conexión a la base y no expone detalles.
- **Logs estructurados en JSON** fuera de Development, listos para indexarse en una herramienta de observabilidad.

## 7. Cambios de contrato de la API

Como el sistema está en producción, estos cambios hay que coordinarlos con cualquier otro consumidor de la API:

- Todos los endpoints requieren `Authorization: Bearer <token>` (excepto `POST /auth/login`).
- `GET /consultas/cancelar/{id}` se reemplaza por `POST /consultas/{id}/cancelacion`.
- Las respuestas son DTOs: por ejemplo, `afiliadoNombre` en lugar del afiliado anidado, `fechaAlta` en lugar de `createdAt`, y ya no se exponen `consultasUsadas` ni `isActive`. Las consultas incluyen `transicionesPermitidas`.
- `DELETE /afiliados/{id}` es baja lógica y requiere el rol Administrador.
- Endpoints nuevos: `POST /auth/login`, `POST /afiliados/reactivacion` (Administrador), `GET /afiliados/{id}/cupos`, `GET /agenda/parametros` y `GET /health`.
- Los errores son *ProblemDetails* con `codigo`; los enums se envían solo por nombre.

## 8. Base de datos

- Se reemplazó `EnsureCreated` por **migraciones de EF Core**. La primera (`EsquemaInicial`) reproduce el esquema original. Al iniciar, si se detecta una base creada por la versión anterior (sin historial de migraciones), se registra esa migración como aplicada y se aplican solo las nuevas, así que los datos existentes se conservan. Se probó migrando una base generada por el código original.
- La segunda migración agrega la tabla `Usuarios`, el índice único de DNI, el índice único filtrado de horario por profesional y el índice por afiliado y fecha (consulta del cupo), y cambia la FK a `RESTRICT`. **Antes de aplicarla en producción** hay que verificar que no haya DNI duplicados ni dos consultas activas del mismo profesional en el mismo horario: los índices únicos fallarían.
- Las columnas existentes (`createdAt`, `isActive`, `ConsultasUsadas`) se conservan con su nombre para no romper la base.

## 9. Fuera de alcance

| Tema | Motivo |
|---|---|
| Paginación y filtros en listados | Cambia el contrato y la UI; con el volumen actual no es crítico. Es el siguiente paso natural. |
| Refresh tokens, revocación y ABM de usuarios | Los usuarios iniciales se crean por configuración. Una gestión completa de identidad (o un proveedor externo con OpenID Connect) excede el challenge. |
| Token en cookie `httpOnly` | Se eligió Bearer en `sessionStorage` por simplicidad entre orígenes distintos. La mitigación de XSS se apoya en el escapado de Vue, la ausencia de `v-html` y la CSP. Con frontend y API bajo el mismo dominio, la cookie `httpOnly` y `SameSite=Strict` sería preferible. |
| Auditoría de cambios (quién hizo qué) | Requiere un diseño propio (tabla de auditoría o eventos). |
| Eliminar `ConsultasUsadas` | Puede haber otros consumidores de la base; conviene una migración posterior coordinada. |
| Migrar a .NET 10 | El enunciado fija .NET 8, pero su soporte terminó el 10/11/2026. Se usó el último parche (8.0.34) y la migración al LTS vigente es la próxima tarea recomendada. |
| Concurrencia en otros motores | En SQLite la transacción y los índices únicos cubren la concurrencia. En SQL Server o PostgreSQL convendría aislamiento serializable o un bloqueo por afiliado al validar el cupo. |
| Bloqueo de login con varias instancias | El contador de intentos por usuario vive en la memoria de cada instancia. Con más de una instancia habría que llevarlo a una caché distribuida (por ejemplo, Redis). |
| Duración de turnos y agenda de profesionales | El modelo no lo contempla y el enunciado no lo pide. |
| Tests end-to-end (Playwright) y Docker | Se priorizaron los tests unitarios, los de integración y la CI. Lo siguiente sería un set de pruebas end-to-end del flujo de agendado y una imagen de contenedor para desplegar. |

## 10. Cómo ejecutarlo

Ver el `README.md`. En resumen:

1. En `backend`, correr el script `scripts/configurar-secretos-locales` (clave JWT y usuarios).
2. Levantar la API con `dotnet run`.
3. En `frontend`, correr `npm install` y `npm run dev`.
4. Correr los tests con `dotnet test` (en `backend`), y `npm run lint` y `npm test` (en `frontend`).
