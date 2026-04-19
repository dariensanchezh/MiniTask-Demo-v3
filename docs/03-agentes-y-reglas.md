# Agentes y Reglas — Referencia

Este documento explica cómo definir las instrucciones de cada agente y cómo organizar las reglas técnicas por dominio en un equipo sintético.

---

## Carpeta `.claude/agents/` — Instrucciones por Agente

Cada archivo `.md` en `.claude/agents/` define un agente especializado. Claude Code los carga automáticamente y los expone como subagentes invocables.

### Estructura de un archivo de agente

```markdown
---
name: nombre-del-agente
description: Una frase que describe cuándo usar este agente. El orquestador la usa para decidir cuándo invocarlo.
model: sonnet          # opus | sonnet | haiku
color: orange          # color del icono en la UI
---

Eres el [ROL] del equipo sintético [NOMBRE-PROYECTO].
[Contexto del proyecto: organización, proyecto, herramientas]

## Lo que NO hacés
[Lista explícita de prohibiciones]

## Proceso paso a paso
[Instrucciones ordenadas y detalladas]

## Formato de comentarios
[Plantillas exactas de comunicación]
```

### Por qué el frontmatter importa

- `description`: El orquestador usa esta descripción para decidir qué agente invocar. Debe ser muy precisa sobre el contexto de invocación.
- `model`: Permite usar modelos más potentes (opus) para agentes complejos y más económicos (haiku) para los simples.
- `color`: Distingue visualmente los agentes en la UI de Claude Code.

---

## Agente: code-review

**Archivo:** `.claude/agents/code-review.md`

**Descripción para el orquestador:**
```
Tech Lead del equipo sintético. Revisa el PR del dev-agent contra el checklist completo 
(backend + frontend + E2E + pipeline), vota Approved o Rejected, y actualiza los work items 
en Azure DevOps. Invocar cuando el dev-agent abre un PR.
```

**Proceso (resumen):**

1. Leer CLAUDE.md para conocer el modelo de datos canónico
2. Leer `.claude/rules/user-stories.md` para saber qué US cubre el PR
3. Verificar estructura de archivos esperada
4. Aplicar checklist por área:
   - Backend: endpoints, validaciones, modelo de datos
   - Frontend: Composition API, manejo de errores, clases CSS requeridas
   - Tests E2E: smoke.spec.ts, playwright.config.ts, fixture correcto
   - Tests unitarios: patrón Guid, verde localmente
   - Pipeline: 4 stages, warm-up, screenshots
5. Emitir veredicto: Approved / Request Changes / Comment
6. Si aprueba: votar, mergear PR, marcar US como Resolved

**Sistema de prefijos para comentarios:**

| Prefijo | Requiere cambio | Cuándo usarlo |
|---------|----------------|--------------|
| `BLOCKER:` | Siempre | No compila, vulnerabilidad, pérdida de datos |
| `MUST:` | Siempre | Falta validación, sin tests, lógica incorrecta |
| `SHOULD:` | Preferible | Código duplicado, nombre poco claro |
| `NIT:` | No | Estilo, espacios |
| `NICE:` | No | Reconocimiento de buen código |

**Veredictos:**

| Decisión | Cuándo |
|----------|--------|
| **Approve** | Sin BLOCKERs ni MUSTs. E2E presentes. Tests en verde. |
| **Request Changes** | Al menos 1 BLOCKER o MUST. |
| **Comment** | Solo NITs o SHOULDs. |

**Regla anti-alucinación:** El code-review NO puede exigir campos o comportamientos que no están documentados en CLAUDE.md ni en las US. Si lo hace, el supervisor puede sobreescribir el veredicto.

---

## Agente: po-analista

**Archivo:** `.claude/agents/po-analista.md`

**Descripción para el orquestador:**
```
Product Owner del equipo sintético. Crea la jerarquía completa Epic → Feature → User Stories 
en Azure DevOps antes de que el dev-agent arranque. Invocar al inicio de cada sprint.
```

**Proceso (resumen):**

1. Leer las US del sprint en `.claude/rules/user-stories.md`
2. Crear el Epic en Azure DevOps
3. Crear cada Feature vinculada al Epic (parent = Epic ID) — verificar el vínculo inmediatamente
4. Crear cada US vinculada a la Feature correspondiente (parent = Feature ID) — verificar el vínculo
5. Asignar Story Points a cada US
6. Comentar en US-01 el resumen con todos los IDs generados

**Regla de oro:** Crear primero, vincular inmediatamente, verificar el vínculo antes de continuar. Nunca crear en lote y vincular al final.

**Por qué:** Azure DevOps a veces acepta la creación pero falla silenciosamente el vínculo. Verificar inmediatamente evita descubrir el error 10 US después.

---

## Carpeta `.claude/rules/` — Reglas por Dominio

Las reglas en `.claude/rules/` son documentos técnicos que los agentes leen según su contexto. No son instrucciones de rol (eso va en `agents/`), sino restricciones y patrones técnicos del stack.

### Por qué separar rules de agents

- Un agente puede necesitar leer múltiples rules (code-review lee backend + frontend + testing + pipeline)
- Las rules son reutilizables entre agentes
- Facilita actualizar una regla técnica sin tocar las instrucciones de cada agente
- Reduce el tamaño de cada archivo individual

### Estructura recomendada de un archivo de rules

```markdown
# Reglas de [Dominio]

## [Regla crítica 1]
- NUNCA hacer X
- SIEMPRE hacer Y
- Patrón correcto: [código de ejemplo]
- Por qué: [explicación del problema que resuelve]

## [Regla crítica 2]
...

## Checklist pre-[acción]
[ ] Item 1
[ ] Item 2
...

## Diagnóstico de problemas comunes
| Síntoma | Causa | Solución |
|---------|-------|---------|
```

---

## rules/agents.md — Responsabilidades y Formatos

**Contenido:** La tabla maestra de responsabilidades del equipo + formatos estándar de comunicación.

Este archivo es el contrato entre agentes. Define:
- Qué puede hacer cada agente
- Qué NO puede hacer cada agente
- El formato exacto de los comentarios que debe producir

**Por qué incluir formatos:** Los comentarios estandarizados permiten al supervisor y al dashboard parsear el estado del sprint de forma automatizada.

---

## rules/user-stories.md — Fuente de Verdad de US

**Contenido:** Todas las US de todos los sprints, con formato Dado/Cuando/Entonces.

**Estructura de cada US:**

```markdown
### US-NN — [Título] (N SP)

**Como** [rol],
**quiero** [funcionalidad],
**para** [beneficio].

**Descripción:**
[Contexto y decisiones de diseño]

**Criterios de aceptación:**
DADO QUE [contexto],
CUANDO [acción],
ENTONCES [resultado esperado].

DADO QUE [contexto alternativo],
CUANDO [acción],
ENTONCES [resultado esperado].
```

**Por qué este formato:**
- El dev-agent implementa exactamente los criterios
- El code-review verifica contra los criterios
- El qa-tester mapea cada TC a un criterio Dado/Cuando/Entonces
- No hay ambigüedad sobre qué hay que construir

---

## rules/backend.md — Reglas del Stack Backend

Contiene las restricciones técnicas del backend. Ejemplos de lo que documenta:

**Patrones prohibidos:**
```
NUNCA usar UseStaticFiles con PhysicalFileProvider custom en Azure Linux
NUNCA usar builder.WebHost.UseWebRoot() — incompatible con WebApplicationFactory
```

**Patrones obligatorios:**
```
SIEMPRE usar MapFallback para servir SPA
SIEMPRE hacer ToListAsync() primero, luego filtrar en memoria (EF InMemory no evalúa Contains en IQueryable)
```

**El modelo canónico con campos EXACTOS:**
```csharp
public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Pending";
}
```

**Diagnóstico rápido** con tabla de síntomas y soluciones.

---

## rules/frontend.md — Reglas del Stack Frontend

Documenta las restricciones de Vue 3 + Vite + TypeScript. Especialmente importante: las **clases CSS requeridas** y los **mensajes de texto exactos**.

**Por qué estas reglas son críticas:**

Los tests E2E buscan elementos por selector CSS y validan textos exactos. Si un developer (o agente) renombra una clase o cambia un mensaje, los tests fallan. Documentar esto en las rules previene el problema.

```
Clases CSS que los tests buscan (NO renombrar sin actualizar smoke.spec.ts):
.task-card, .badge-pending, .badge-inprogress, .badge-done,
select.status-select, .filter-select, input.filter-input

Mensajes literales que los tests validan:
"No hay tareas registradas aún"
"No hay tareas que coincidan con los filtros."
"Crear tarea"
"Eliminar"
```

---

## rules/testing.md — Reglas de E2E y Unit Tests

Documenta los patrones correctos de testing. Especialmente:

**Fixture por tipo de US:**

| Tipo de US | Fixture correcto | Por qué |
|-----------|-----------------|---------|
| US de API (backend) | `request.newContext()` | Prueba la API directamente |
| US de Frontend (UI) | `{ page }` con `page.goto()` + `page.locator()` | Valida la interfaz visual |

**El patrón Guid para tests multi-request (crítico):**

```csharp
// ✅ Tests de un request: Guid DENTRO del lambda (aislamiento entre tests)
opt.UseInMemoryDatabase("TestDb_" + Guid.NewGuid())

// ✅ Tests multi-request: Guid FUERA del lambda (misma BD en toda la prueba)
var dbName = "FilterTestDb_" + Guid.NewGuid();
opt.UseInMemoryDatabase(dbName)
```

**playwright.config.ts obligatorio** con todos los reporters y configuración de screenshots.

---

## rules/pipeline.md — Reglas de CI/CD

Define la estructura exacta del pipeline: 4 stages en orden, dependencias, condiciones de ejecución y los pasos críticos de cada stage.

**Puntos críticos documentados:**
- El script de `BuildFrontend` debe copiar el dist a wwwroot (el error más común)
- El warm-up de `E2ETests` debe ir ANTES de `npm install`
- Los screenshots deben publicarse con `condition: always()` (incluso si los tests fallan)

---

## rules/devops.md — Reglas de Ramas y Work Items

Documenta las reglas operativas: flujo de ramas, autenticación para git en contexto no interactivo, flujo de estados de work items.

**Sección de diagnóstico de git push sin GCM:**

```bash
# Cuando el Credential Manager falla silenciosamente:
PAT=$(leer-del-config)
B64=$(echo -n ":$PAT" | base64 -w 0)
git -c http.extraHeader="Authorization: Basic $B64" push origin branch
# Verificar con la API que llegó: comparar objectId del remote vs commit local
```

---

## Cómo Crear un Nuevo Agente

### 1. Crear el archivo en `.claude/agents/nombre-agente.md`

```markdown
---
name: nombre-agente
description: [Una frase precisa sobre CUÁNDO invocar este agente]
model: sonnet
color: blue
---

Eres el [ROL] del equipo sintético [PROYECTO].
[Contexto necesario: sistema de gestión, URLs, tokens relevantes]

## Lo que NO hacés
- [Prohibición 1]
- [Prohibición 2]

## Proceso

**Paso 1 — [Nombre del paso]**
[Instrucciones detalladas]

**Paso 2 — [Nombre del paso]**
[Instrucciones detalladas]

## Formato de comentario al terminar
[Plantilla exacta del mensaje de cierre]
```

### 2. Crear rules específicas si el agente necesita conocimiento técnico

Si el agente necesita saber cómo funciona el backend, el frontend o el pipeline, crea o actualiza el archivo correspondiente en `.claude/rules/`.

### 3. Agregar hooks en settings.json para enforcement

Si el agente tiene restricciones que deben ser automáticas (no confiar en que seguirá las instrucciones), agregar el hook correspondiente.

### 4. Documentar el rol en agents.md y CLAUDE.md

Actualizar la tabla maestra de roles para que todos los agentes sepan qué puede y qué no puede hacer el nuevo agente.

---

## Anti-patrones a Evitar

### Anti-patrón: Agente con demasiadas responsabilidades

Un agente que hace todo (crea backlog, implementa, revisa y despliega) no tiene límites claros y puede tomar decisiones que deberían requerir otro rol. Mantener los roles delgados.

### Anti-patrón: Reglas solo en CLAUDE.md sin separación por dominio

Con todo en un solo archivo, el contexto de cada agente es enorme y las reglas son difíciles de mantener. Separar por dominio en `.claude/rules/`.

### Anti-patrón: Alucinaciones del code-review

Si el code-review exige campos o comportamientos no documentados en CLAUDE.md ni en las US, está inventando requisitos. La solución es tener el modelo de datos canónico en CLAUDE.md y documentar explícitamente qué puede y qué no puede exigir el code-review.

### Anti-patrón: Hooks demasiado agresivos

Si un hook bloquea operaciones legítimas, los agentes no pueden trabajar. Los hooks deben ser quirúrgicos: bloquear solo la operación específica prohibida, no categorías enteras de herramientas.

### Anti-patrón: Estado del sprint solo en la memoria del agente

Si el estado del sprint (qué US están activas, qué gates pasaron) vive solo en el contexto de conversación del agente, se pierde entre sesiones. Usar un archivo de estado persistente (`state.json`) actualizado por hooks.
