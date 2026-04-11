# User Stories — Fuente de Verdad

Cada US tiene: narrativa (Como / Quiero / Para), descripción de contexto, y criterios de aceptación Dado/Cuando/Entonces.
El dev-agent implementa exactamente lo que está aquí. El code-review verifica contra estos criterios. El qa-tester mapea cada TC a un criterio.

---

## SPRINT 1 — API REST (8 SP) — Feature: FT-01

---

### US-01 — Health endpoint (1 SP)

**Como** operador de la plataforma,
**quiero** un endpoint que confirme que la API está viva,
**para** poder monitorear la disponibilidad del servicio de forma automatizada.

**Descripción:**
El endpoint `/health` es el punto de entrada mínimo para cualquier sistema de monitoreo o pipeline de CI/CD. Debe responder rápido y devolver un body JSON con el estado actual y la versión del servicio. No requiere autenticación.

**Criterios de aceptación:**
```
DADO QUE la API está desplegada y corriendo,
CUANDO hago GET /health,
ENTONCES recibo HTTP 200
Y el body es { "status": "ok", "version": "1.0" }.
```

---

### US-02 — Crear tarea (2 SP)

**Como** usuario de la aplicación,
**quiero** poder crear una nueva tarea con título y descripción,
**para** registrar el trabajo pendiente en el sistema.

**Descripción:**
El endpoint `POST /api/tasks` crea una nueva tarea. El campo `title` es obligatorio — sin él no tiene sentido crear la tarea. El campo `description` es opcional. Al crearse, toda tarea arranca en estado `Pending`. El sistema asigna el `id` automáticamente.

**Criterios de aceptación:**
```
DADO QUE envío { "title": "Mi tarea", "description": "Descripción" },
CUANDO hago POST /api/tasks,
ENTONCES recibo HTTP 201
Y el body contiene id generado, title, description y status = "Pending".

DADO QUE envío body con title vacío o ausente,
CUANDO hago POST /api/tasks,
ENTONCES recibo HTTP 400
Y el body contiene un mensaje de error de validación.
```

---

### US-03 — Listar tareas (1 SP)

**Como** usuario de la aplicación,
**quiero** ver todas las tareas registradas,
**para** tener una visión general del trabajo pendiente, en progreso y completado.

**Descripción:**
El endpoint `GET /api/tasks` devuelve el listado completo de tareas almacenadas. Si no hay tareas, responde igualmente con HTTP 200 y un array vacío (nunca 404). Este comportamiento evita que el cliente tenga que manejar errores para el caso vacío.

**Criterios de aceptación:**
```
DADO QUE existen tareas en la base de datos,
CUANDO hago GET /api/tasks,
ENTONCES recibo HTTP 200
Y el body es un array con todas las tareas.

DADO QUE no existen tareas,
CUANDO hago GET /api/tasks,
ENTONCES recibo HTTP 200
Y el body es un array vacío [].
```

---

### US-04 — Ver detalle de tarea (1 SP)

**Como** usuario de la aplicación,
**quiero** ver el detalle completo de una tarea específica,
**para** revisar su título, descripción y estado actual sin necesidad de descargar todo el listado.

**Descripción:**
El endpoint `GET /api/tasks/{id}` devuelve los cuatro campos de la tarea: `id`, `title`, `description` y `status`. Si la tarea no existe, responde 404. Esto permite que el cliente diferencie entre "tarea no encontrada" y "error de servidor".

**Criterios de aceptación:**
```
DADO QUE existe una tarea con id = X,
CUANDO hago GET /api/tasks/X,
ENTONCES recibo HTTP 200
Y el body contiene todos los campos (id, title, description, status).

DADO QUE no existe tarea con id = 99999,
CUANDO hago GET /api/tasks/99999,
ENTONCES recibo HTTP 404.
```

---

### US-05 — Actualizar estado de tarea (2 SP)

**Como** usuario de la aplicación,
**quiero** poder cambiar el estado de una tarea entre Pending, InProgress y Done,
**para** reflejar el progreso real del trabajo en el sistema.

**Descripción:**
El endpoint `PATCH /api/tasks/{id}` acepta únicamente el campo `status` con uno de los tres valores válidos. Cualquier otro valor se rechaza con 400 y un mensaje que lista los valores permitidos. Si la tarea no existe, responde 404. Se usa PATCH (no PUT) porque solo se actualiza un campo, no el recurso completo.

**Criterios de aceptación:**
```
DADO QUE existe una tarea con id = X,
CUANDO hago PATCH /api/tasks/X con { "status": "InProgress" },
ENTONCES recibo HTTP 200
Y el body contiene la tarea con status = "InProgress".

DADO QUE envío status = "Invalido",
CUANDO hago PATCH /api/tasks/X,
ENTONCES recibo HTTP 400
Y el body indica los valores válidos: Pending, InProgress, Done.
```

---

### US-06 — Eliminar tarea (1 SP)

**Como** usuario de la aplicación,
**quiero** poder eliminar una tarea que ya no es relevante,
**para** mantener el listado limpio y sin ruido.

**Descripción:**
El endpoint `DELETE /api/tasks/{id}` elimina la tarea de la base de datos. Si la operación es exitosa, responde 204 sin body (comportamiento estándar REST para DELETE). Si la tarea no existe, responde 404. No existe "papelera" — la eliminación es permanente.

**Criterios de aceptación:**
```
DADO QUE existe una tarea con id = X,
CUANDO hago DELETE /api/tasks/X,
ENTONCES recibo HTTP 204 sin body.

DADO QUE no existe tarea con id = 99999,
CUANDO hago DELETE /api/tasks/99999,
ENTONCES recibo HTTP 404.
```

---

## SPRINT 2 — Interfaz Web Vue 3 (8 SP) — Feature: FT-02

---

### US-07 — Listar tareas en la interfaz (2 SP)

**Como** usuario de la aplicación,
**quiero** ver la lista de tareas en una interfaz web,
**para** gestionar mi trabajo sin necesidad de usar herramientas técnicas como Swagger o curl.

**Descripción:**
La página principal (`/`) carga todas las tareas desde la API y las muestra como tarjetas visuales. Cada tarjeta muestra el título, la descripción (si existe) y un badge de color según el estado. Si no hay tareas, se muestra un mensaje amigable en lugar de una lista vacía. La interfaz debe responder visualmente a los datos sin recargar la página.

**Criterios de aceptación:**
```
DADO QUE accedo a https://app-minitask-v3.azurewebsites.net,
CUANDO carga la página principal,
ENTONCES veo la lista de tareas con título, descripción y estado visual (badge de color).

DADO QUE no existen tareas,
CUANDO carga la página,
ENTONCES veo el mensaje "No hay tareas registradas aún".
```

---

### US-08 — Crear tarea desde la interfaz (2 SP)

**Como** usuario de la aplicación,
**quiero** crear una nueva tarea directamente desde la interfaz web,
**para** no tener que usar la API directamente.

**Descripción:**
El formulario de creación tiene un campo de título (obligatorio) y uno de descripción (opcional). Al hacer clic en "Crear tarea", la nueva tarea aparece en la lista de forma inmediata sin recargar la página. Si el título está vacío, el formulario muestra un mensaje de validación y no llama a la API. Esto protege al usuario de crear tareas sin nombre accidentalmente.

**Criterios de aceptación:**
```
DADO QUE completo el campo title (y opcionalmente description),
CUANDO hago clic en "Crear tarea",
ENTONCES la tarea aparece en la lista con status = "Pending" sin recargar la página.

DADO QUE intento crear con title vacío,
CUANDO hago clic en "Crear tarea",
ENTONCES veo mensaje de validación y NO se hace la llamada a la API.
```

---

### US-09 — Cambiar estado de tarea desde la interfaz (2 SP)

**Como** usuario de la aplicación,
**quiero** poder cambiar el estado de una tarea directamente en la lista,
**para** actualizar el progreso sin salir de la página principal.

**Descripción:**
Cada tarjeta de tarea incluye un selector desplegable con los tres estados posibles. Al seleccionar un nuevo estado, la interfaz llama a `PATCH /api/tasks/{id}` y actualiza el badge de color de forma inmediata. No se recarga la página ni se vuelve a descargar la lista completa.

**Criterios de aceptación:**
```
DADO QUE existe una tarea en la lista,
CUANDO selecciono un nuevo estado en el selector (Pending / InProgress / Done),
ENTONCES el estado se actualiza en la API y el badge cambia de color inmediatamente.
```

---

### US-10 — Eliminar tarea desde la interfaz (1 SP)

**Como** usuario de la aplicación,
**quiero** poder eliminar una tarea desde la interfaz,
**para** limpiar el listado sin usar la API directamente.

**Descripción:**
Cada tarjeta tiene un botón "Eliminar". Al pulsarlo, se muestra una confirmación nativa del navegador para evitar eliminaciones accidentales. Si el usuario confirma, la tarea se elimina de la API y desaparece de la lista sin recargar la página.

**Criterios de aceptación:**
```
DADO QUE existe una tarea en la lista,
CUANDO hago clic en el botón "Eliminar",
ENTONCES se muestra una confirmación; si acepto, la tarea desaparece de la lista.
```

---

### US-11 — Estados visuales diferenciados (1 SP)

**Como** usuario de la aplicación,
**quiero** identificar visualmente el estado de cada tarea de un vistazo,
**para** entender el estado del trabajo sin leer el texto de cada tarjeta.

**Descripción:**
El badge de estado usa colores semánticos: gris para Pending (neutral, sin iniciar), azul para InProgress (en marcha), verde para Done (completado). Adicionalmente, las tareas Done se muestran con opacidad reducida para indicar que ya no requieren atención activa. Los colores son consistentes en toda la interfaz.

**Criterios de aceptación:**
```
DADO QUE existen tareas con distintos estados,
CUANDO veo la lista,
ENTONCES Pending muestra badge gris, InProgress badge azul, Done badge verde.
Y las tareas Done aparecen visualmente atenuadas (opacidad reducida).
```

---

## SPRINT 3 — Filtros y Evidencias (5 SP) — Feature: FT-03

---

### US-12 — Filtrar tareas por estado y nombre (3 SP)

**Como** usuario de la aplicación,
**quiero** poder filtrar la lista de tareas por estado y por texto en el título,
**para** encontrar rápidamente las tareas que me interesan cuando el listado es largo.

**Descripción:**
La barra de filtros tiene dos controles: un selector de estado (Todos / Pending / InProgress / Done) y un campo de texto para buscar por título. El filtrado es reactivo — no requiere hacer clic en un botón ni recargar la página. Ambos filtros se pueden combinar. Si no hay resultados, se muestra un mensaje específico que diferencia "no hay tareas" de "no hay coincidencias con el filtro activo". El filtrado ocurre en el cliente sobre los datos ya cargados, sin llamadas adicionales a la API.

**Criterios de aceptación:**
```
DADO QUE estoy en la página principal con tareas en la lista,
CUANDO selecciono un estado en el filtro (Pending / InProgress / Done / Todos),
ENTONCES la lista muestra solo las tareas con ese estado sin recargar la página.

DADO QUE escribo texto en el campo de búsqueda por nombre,
CUANDO escribo al menos 1 carácter,
ENTONCES la lista filtra en tiempo real mostrando solo las tareas cuyo título
contiene ese texto (insensible a mayúsculas).

DADO QUE combino filtro de estado y búsqueda por nombre,
CUANDO ambos están activos,
ENTONCES la lista muestra solo tareas que cumplen AMBOS criterios.

DADO QUE ninguna tarea coincide con los filtros aplicados,
CUANDO se aplica el filtro,
ENTONCES se muestra el mensaje "No hay tareas que coincidan con los filtros."
```

---

### US-13 — Screenshots como evidencia de pruebas (2 SP)

**Como** responsable de calidad del proyecto,
**quiero** que los tests E2E capturen screenshots automáticamente en cada ejecución,
**para** tener evidencia visual del estado de la aplicación en cada ciclo de QA y poder auditarla retrospectivamente.

**Descripción:**
Playwright está configurado con `screenshot: 'on'` para capturar el estado visual del browser al final de cada test, tanto si pasa como si falla. Los screenshots se almacenan en `test-results/` y se publican como artefacto `playwright-screenshots` en el pipeline de Azure. Adicionalmente, el Test Run en Azure DevOps tiene adjunto un resumen de resultados. Esto convierte la evidencia de QA en algo tangible y auditable, no solo en un log de texto.

**Criterios de aceptación:**
```
DADO QUE se ejecuta el suite de tests E2E Playwright en el pipeline,
CUANDO un test completa su ejecución (pase o falle),
ENTONCES se toma un screenshot del estado final del browser y se guarda.

DADO QUE el pipeline termina el stage E2ETests,
CUANDO se publican los resultados,
ENTONCES los screenshots están disponibles como artefacto de Azure Pipelines
Y el Test Run en Azure DevOps tiene adjunto el resumen con resultados.
```
