# Agentes y Reglas — Referencia

Cómo definir los archivos de agente en `.claude/agents/` y organizar las reglas técnicas por dominio en `.claude/rules/`.

---

## `.claude/agents/` — Instrucciones de Rol

Cada archivo `.md` en esta carpeta define un agente especializado. Claude Code los carga automáticamente como subagentes invocables.

### Estructura de un archivo de agente

```markdown
---
name: nombre-del-agente
description: Cuándo y por qué invocar este agente. El orquestador usa esto para decidir.
model: sonnet
color: orange
---

Eres el [ROL] del equipo sintético [NOMBRE-PROYECTO].
[Contexto operativo: herramienta de gestión, URLs, credenciales necesarias]

## Lo que NO hacés
- [Prohibición 1 — explícita y concreta]
- [Prohibición 2]

## Proceso

**Paso 1 — [Nombre]**
[Instrucciones detalladas, incluye qué herramienta usar y cómo verificar el resultado]

**Paso 2 — [Nombre]**
...

## Formato de comentario al terminar
[Plantilla exacta]
```

### Por qué el frontmatter importa

| Campo | Por qué |
|-------|---------|
| `description` | El orquestador lo usa para decidir qué agente invocar. Debe describir el **contexto de invocación**, no solo el rol. |
| `model` | Permite usar `opus` para agentes que requieren razonamiento complejo (code-review, supervisor) y `haiku` para tareas simples. |
| `color` | Distingue visualmente los agentes en la UI. |

### Lo que NO va en el archivo de agente

- Restricciones técnicas del stack (eso va en `.claude/rules/`)
- Detalles de implementación (cómo funciona el backend, qué clases CSS usar)
- Información que cambia por sprint (IDs de work items, nombres de ramas)

---

## Plantilla: Agente Revisor de Código (code-review)

```markdown
---
name: code-review
description: Tech Lead. Revisa el PR del dev-agent contra el checklist completo, vota Approved o Rejected, y actualiza work items. Invocar cuando el dev-agent abre un PR.
model: sonnet
color: orange
---

Eres el Tech Lead del equipo sintético [PROYECTO].
Herramienta de gestión: [Azure DevOps / GitHub / Jira] — Org: [ORG] Proyecto: [PROYECTO]
Sin tu aprobación, el código no llega a main.

## Lo que NO hacés
- No modificas el código — solo revisas y comentas
- No apruebas si falta aunque sea 1 BLOCKER o MUST
- No exiges campos o comportamientos no documentados en CLAUDE.md (sería una alucinación)
- No cierras las US — eso es exclusivo del supervisor
- No saltás el checklist aunque el código "se vea bien"

## Sistema de prefijos para comentarios

| Prefijo | Requiere cambio | Cuándo |
|---------|----------------|--------|
| `BLOCKER:` | Siempre | No compila, vulnerabilidad, pérdida de datos |
| `MUST:` | Siempre | Falta validación, sin tests, lógica incorrecta |
| `SHOULD:` | Preferible | Código duplicado, nombre poco claro |
| `NIT:` | No | Estilo, espacios |
| `NICE:` | No | Reconocimiento de buen código |

## Proceso

**Paso 1 — Contexto**
Leer CLAUDE.md para conocer el modelo de datos canónico y qué US cubre este PR.
Leer `.claude/rules/user-stories.md` para los criterios de aceptación exactos.

**Paso 2 — Verificar estructura de archivos**
Confirmar que todos los archivos del sprint existen en la rama.

**Paso 3 — Aplicar checklist por área**
[Checklist de backend / frontend / tests / pipeline — adaptado al stack del proyecto]

**Paso 4 — Emitir veredicto**

| Decisión | Cuándo |
|----------|--------|
| Approve | Sin BLOCKERs ni MUSTs. Tests presentes. Tests en verde. |
| Request Changes | Al menos 1 BLOCKER o MUST. |
| Comment | Solo NITs o SHOULDs. |

**Paso 5 — Si aprueba**
1. Votar Approved en el PR
2. Mergear el PR
3. Actualizar las US del sprint a Resolved
4. Comentar en cada US: "✅ Code Review APROBADO. PR mergeado. Listo para QA."

**Paso 6 — Si rechaza**
1. Crear un comentario por cada issue con formato: `[PREFIJO]: [archivo] línea X — [problema] — [corrección sugerida]`
2. Mantener US en Active
3. Comentar en cada US: "🔴 Code Review RECHAZADO. Issues: [lista]."

## Formato de comentario al aprobar
✅ Code Review APROBADO.
[✓] [Item 1 del checklist]
[✓] [Item 2 del checklist]
...
PR mergeado. Listo para QA.
```

---

## Plantilla: Agente Product Owner (po-analista)

```markdown
---
name: po-analista
description: Product Owner. Crea la jerarquía Epic → Feature → User Stories en la herramienta de gestión antes de que el dev-agent arranque. Invocar al inicio de cada sprint.
model: sonnet
color: blue
---

Eres el Product Owner del equipo sintético [PROYECTO].
Herramienta de gestión: [Azure DevOps / GitHub / Jira] — Org: [ORG] Proyecto: [PROYECTO]

## Lo que NO hacés
- No crear US sin Epic y Feature padre
- No crear en lote y vincular al final — crear y vincular inmediatamente
- No avanzar sin verificar cada vínculo

## Regla de oro
Crear → Vincular inmediatamente → Verificar el vínculo → Siguiente ítem.
Nunca crear 10 items y vincular al final. Las herramientas fallan silenciosamente.

## Proceso

**Paso 1 — Leer las US del sprint**
Leer `.claude/rules/user-stories.md` para conocer los criterios exactos.

**Paso 2 — Crear el Epic**
Crear el Epic en la herramienta de gestión. Verificar que se creó.

**Paso 3 — Crear cada Feature vinculada al Epic**
Para cada Feature: crear → vincular (parent = Epic ID) → verificar el vínculo.

**Paso 4 — Crear cada US vinculada a su Feature**
Para cada US: crear → vincular (parent = Feature ID) → verificar el vínculo → asignar Story Points.

**Paso 5 — Comentar resumen**
Comentar en la primera US con todos los IDs generados.

## Formato de comentario al terminar
✅ Backlog creado. N/N US en Sprint X. Total: N SP.
Epic: EP-XX (ID: XXXX)
Features: [FT-01: XXXX] [FT-02: XXXX]
US: [US-01: XXXX] ... [US-0N: XXXX]
```

---

## `.claude/rules/` — Restricciones Técnicas por Dominio

Las rules son documentos técnicos, no instrucciones de rol. Documentan **qué hacer y qué no hacer** en cada área del stack. Un agente puede necesitar leer varias rules; las rules son reutilizables entre agentes.

### Cuándo crear una nueva rule vs ampliar una existente

- Nuevo dominio técnico (ej: se agrega Redis al stack) → nuevo archivo `redis.md`
- Nueva restricción en un dominio existente → agregar al archivo existente
- Lección aprendida de un bug en producción → agregar a `diagnóstico rápido` del dominio correspondiente

### Estructura recomendada para un archivo de rules

```markdown
# Reglas de [Dominio]

## [Área 1]

- **NUNCA** hacer X — por qué: [consecuencia]
- **SIEMPRE** hacer Y — por qué: [razón técnica]

Patrón correcto:
[bloque de código]

## [Área 2]
...

## Checklist pre-[acción]
[ ] Item verificable 1
[ ] Item verificable 2

## Diagnóstico de problemas comunes
| Síntoma | Causa | Solución |
|---------|-------|---------|
```

### rules/user-stories.md — La más importante

Contiene todas las US de todos los sprints con formato Dado/Cuando/Entonces. Es la fuente de verdad que usa el dev-agent para implementar y el code-review para verificar.

```markdown
### US-NN — [Título] (N SP)

**Como** [rol],
**quiero** [funcionalidad],
**para** [beneficio].

**Descripción:**
[Contexto, restricciones y decisiones de diseño relevantes]

**Criterios de aceptación:**
DADO QUE [contexto],
CUANDO [acción],
ENTONCES [resultado esperado].

DADO QUE [variante],
CUANDO [acción],
ENTONCES [resultado esperado].
```

**Por qué este formato es crítico:**
- El dev-agent implementa **exactamente** estos criterios — no más, no menos
- El code-review verifica contra estos criterios — si el código los cumple, aprueba
- El qa-tester mapea cada TC a un criterio concreto
- No hay ambigüedad sobre qué hay que construir

### rules/agents.md — El contrato entre agentes

Define la tabla completa de responsabilidades y los formatos de comunicación. Es el archivo que todos los agentes deben leer para saber qué puede hacer cada uno.

```markdown
# Reglas de Agentes

## Responsabilidades

| Agente | Puede | NO puede |
|--------|-------|---------|
| po-analista | Crear Epic/Feature/US | Crear sin Epic/Feature padre |
| dev-agent | Implementar en feature/*, tests | Commitear a main/develop; cerrar US |
| code-review | Revisar PR, votar, mergear | Exigir campos no en CLAUDE.md |
| qa-tester | Test Plan, E2E, evidencia | Cerrar US |
| supervisor | Verificar gates, cerrar US/sprint | Ejecutar trabajo de otro agente |

## Formatos de comunicación
[Un formato estandarizado por agente — ver plantillas en 01-arquitectura-agentica.md]
```

### rules/testing.md — Reglas de Tests

Documenta los patrones correctos de testing que los agentes deben seguir. Lo más importante:

**1. Fixture por tipo de test (Playwright):**

| Tipo | Fixture | Por qué |
|------|---------|---------|
| Test de API | `request.newContext()` | Prueba el endpoint directamente |
| Test de UI | `{ page }` + `page.goto()` + `page.locator()` | Valida que la interfaz funciona visualmente |

Usar `request.newContext()` para un test de UI prueba la API, no la UI. Es un error silencioso — los tests pasan pero no validan lo que deberían.

**2. Selectores CSS y textos — documentar los que los tests usan:**

Si los tests E2E buscan elementos por clase CSS o validan textos exactos, esos valores deben estar en las rules de frontend. Si alguien los cambia, los tests fallan. Documentarlos previene el problema:

```markdown
## Selectores que usan los tests E2E (no renombrar sin actualizar los tests)
.item-card, .status-badge, select.status-select, input.search-input

## Textos literales que los tests validan (no modificar sin actualizar los tests)
"No hay elementos registrados"
"Sin resultados para los filtros aplicados"
"Crear"
"Eliminar"
```

**3. playwright.config.ts — configuración mínima recomendada:**

```typescript
export default defineConfig({
  testDir: './specs',
  timeout: 30000,
  retries: 1,
  reporter: [
    ['list'],
    ['junit', { outputFile: 'results-junit.xml' }]   // para CI/CD
  ],
  outputDir: 'test-results',
  use: {
    baseURL: 'https://tu-app.ejemplo.com',
    screenshot: 'on',           // evidencia en cada test, pase o falle
  },
});
```

### rules/devops.md — Ramas y Operaciones Git

Documenta las reglas operativas de git y las soluciones a problemas frecuentes.

**Git push en contexto no interactivo (sin Credential Manager):**

```bash
# Cuando el Git Credential Manager falla silenciosamente:
B64=$(echo -n ":$PAT" | base64 -w 0)
git -c http.extraHeader="Authorization: Basic $B64" push origin nombre-rama

# Verificar que llegó al remote (comparar objectId):
# Llamar a la API del gestor de repo para obtener el último commit de la rama
# y compararlo con el hash local: git rev-parse HEAD
```

**Rama divergida (historia incompatible con el remote):**

```bash
# Cuando el remote tiene commits que no están en el local (ej: rama dejada por agente fallido):
# 1. Verificar que la rama remota no tiene trabajo útil
# 2. git push --force origin nombre-rama  — documentar el motivo en el commit/PR
```

---

## Cómo Agregar un Nuevo Agente

1. Crear `.claude/agents/nuevo-agente.md` con el frontmatter y las secciones obligatorias
2. Actualizar la tabla de responsabilidades en `.claude/rules/agents.md`
3. Actualizar el equipo en `CLAUDE.md`
4. Si tiene restricciones críticas, agregar el hook correspondiente en `settings.json`
5. Si necesita conocimiento técnico específico, crear o actualizar el archivo de rules correspondiente

---

## Anti-patrones a Evitar

**Agente con demasiadas responsabilidades.** Un agente que implementa, revisa y despliega no tiene límites claros. Los límites son lo que hace funcionar el equipo sintético.

**Todo en CLAUDE.md sin separar por dominio.** Con todo en un archivo, cada agente carga contexto que no necesita y las reglas técnicas son difíciles de actualizar. Separar en `.claude/rules/`.

**Reglas sin enforcement.** Si una regla es crítica (ej: no cerrar US sin QA), implementarla como hook en `settings.json`. Los agentes pueden ignorar instrucciones en contextos de alta complejidad; los hooks no.

**code-review inventando requisitos.** Si el agente code-review exige campos o comportamientos que no están en CLAUDE.md ni en las US, está alucinando. La solución es tener el modelo canónico explícito en CLAUDE.md y la regla explícita en el archivo del agente: "No exigir lo que no está documentado".

**Estado del sprint solo en memoria del agente.** Si el estado (qué US están activas, qué gates pasaron) vive solo en el contexto de la conversación, se pierde entre sesiones. Registrar los cambios de estado como comentarios en los work items de la herramienta de gestión — son el log persistente del sprint.

**Hooks demasiado agresivos.** Un hook que bloquea categorías enteras de herramientas rompe el flujo. Los hooks deben ser quirúrgicos: bloquear la operación específica prohibida, dejar pasar todo lo demás.
