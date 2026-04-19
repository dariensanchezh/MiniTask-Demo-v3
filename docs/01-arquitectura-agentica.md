# Arquitectura Agéntica — Referencia para Proyectos

Este documento describe cómo organizar un proyecto de software para que sea ejecutado por un **equipo sintético de agentes IA especializados**. Está basado en la estructura de MiniTask-Demo-v3 y sirve como plantilla reutilizable.

---

## Concepto: Equipo Sintético

Un equipo sintético reemplaza los roles humanos de un sprint de desarrollo con agentes IA, cada uno con responsabilidades claramente delimitadas. La clave es que **ningún agente puede invadir el territorio de otro**, y las reglas se aplican de forma automática mediante hooks.

### Flujo de trabajo completo

```
Backlog  →  Implementación  →  Code Review  →  CI/CD  →  QA  →  Cierre
```

Nadie ejecuta trabajo manualmente. El supervisor verifica; los demás construyen.

---

## Roles del Equipo

| Agente | Analogía humana | Responsabilidad principal |
|--------|----------------|--------------------------|
| `po-analista` | Product Owner | Define historias de usuario con criterios Dado/Cuando/Entonces |
| `dev-agent` | Full-Stack Developer | Implementa código, unit tests y E2E en `feature/*` |
| `code-review` | Tech Lead / Senior Dev | Revisa PR contra checklist, vota Approved/Rejected |
| `qa-tester` | QA Engineer | Ejecuta E2E contra producción, adjunta evidencia |
| `supervisor` | Engineering Manager | Verifica gates, cierra US y sprint — el único con ese poder |

### Regla del supervisor

- Nunca ejecuta trabajo de otro agente
- Verifica con herramientas, nunca asume
- Es el único que puede marcar US como `Closed`
- Puede sobreescribir un voto de code-review (documentando el motivo)

---

## Estructura de Archivos Agéntica

```
proyecto/
├── CLAUDE.md                        ← Fuente de verdad del proyecto
├── .claude/
│   ├── settings.json                ← Hooks automáticos de enforcement
│   ├── settings.local.json          ← Permisos de sesión (no commitear)
│   ├── agents/                      ← Instrucciones por agente
│   │   ├── code-review.md
│   │   └── po-analista.md
│   └── rules/                       ← Reglas por dominio técnico
│       ├── agents.md                ← Responsabilidades y formatos
│       ├── backend.md
│       ├── frontend.md
│       ├── testing.md
│       ├── pipeline.md
│       ├── devops.md
│       └── user-stories.md          ← Fuente de verdad de US
└── dashboard/                       ← Panel de control visual (opcional)
    ├── public/state.json            ← Estado global (actualizado por hooks)
    └── scripts/update-state.ps1    ← Script que invocan los hooks
```

---

## CLAUDE.md — La Fuente de Verdad

El archivo `CLAUDE.md` en la raíz del proyecto es la **constitución del equipo**. Todo lo que los agentes necesitan saber está aquí o referenciado desde aquí. Incluye:

### Secciones obligatorias en CLAUDE.md

```markdown
## El Equipo Sintético
Tabla de roles, herramientas y responsabilidades

## Flujo de trabajo por sprint
Diagrama: GATE 0 → po-analista → GATE 1 → dev-agent → code-review → GATE 2 → CI/CD → GATE 3 → qa-tester → GATE FINAL

## Identidad del Proyecto
- Organización / proyecto en la herramienta de gestión
- Nombres de branches: main | develop
- URL de producción
- Service connections

## Stack Técnico
Backend, frontend, base de datos, tests, CI/CD

## Estructura de Archivos
Árbol de directorios esperado

## Modelo de Datos — Fuente de Verdad
Definición EXACTA del modelo (campos, tipos, valores válidos)
> ⚠️ Nunca agregar campos sin una US que lo justifique

## User Stories — Planificación de Sprints
Tabla: Sprint | Feature | US | SP | Estado

## Phase Gates — checklist verificable
GATE 0 → GATE 1 → GATE 2 → GATE 3 → GATE FINAL

## Flujo de Estados de Work Items
New → Active → Resolved → Closed (con quién hace cada transición)

## Diagnóstico Rápido
Tabla: Síntoma | Causa | Solución
```

### Principio del modelo canónico

El modelo de datos en `CLAUDE.md` es la **referencia definitiva**. Los agentes (especialmente code-review) no pueden exigir campos que no estén documentados aquí. Si un agente marca como MUST/BLOCKER la ausencia de un campo no documentado, el supervisor puede sobreescribir ese veredicto.

---

## Phase Gates — Sistema de Control

Los gates son puntos de verificación que el supervisor comprueba con herramientas antes de autorizar el avance al siguiente paso. Nunca se asumen — siempre se verifican.

### GATE 0 — Prerequisites

```
[ ] Infraestructura corriendo (app service, base de datos)
[ ] Integración de herramientas lista (service connections, tokens)
[ ] Branches main y develop existen
[ ] Sprint creado en la herramienta de gestión
```

### GATE 1 — Backlog listo

```
[ ] Epic creado con descripción
[ ] Features vinculadas al Epic
[ ] US del sprint vinculadas a Feature con criterios Dado/Cuando/Entonces
[ ] Story Points asignados
[ ] Comentario del po-analista con IDs de todos los work items
```

**BLOQUEO:** No avanzar sin jerarquía Epic → Feature → US completa.

### GATE 2 — Código revisado y aprobado

```
[ ] Rama feature/* con todos los archivos esperados
[ ] Tests E2E presentes (smoke.spec.ts) — el hook lo verifica antes de crear el PR
[ ] PR desde feature/* → develop mergeado
[ ] Vote Approved del code-review
[ ] Pipeline de CI en develop: verde
[ ] US del sprint en estado Resolved
```

### GATE 3 — Deploy exitoso

```
[ ] Pipeline en main: todos los stages verdes
[ ] Health endpoint → HTTP 200
[ ] Frontend visible en URL de producción
[ ] API respondiendo correctamente
```

### GATE FINAL — QA y cierre

```
[ ] Test Plan con todos los TCs en la herramienta de gestión
[ ] Todos los TCs con resultado Passed
[ ] Test Run con resumen adjunto
[ ] Screenshots como artefacto del pipeline
[ ] Todas las US en estado Closed (solo supervisor puede)
[ ] Sprint cerrado
```

---

## Flujo de Estados de Work Items

```
New → Active → Resolved → Closed
```

| Transición | Agente | Cuándo |
|-----------|--------|--------|
| New → Active | dev-agent | Al iniciar implementación |
| Active → Resolved | code-review | Al aprobar el PR y mergearlo |
| Resolved → Closed | **Solo supervisor** | Tras QA Passed confirmado |

---

## Formatos de Comunicación — Estandarizados por Agente

Cada agente usa un formato de comentario estándar para facilitar el seguimiento.

**po-analista** (al terminar el backlog):
```
✅ Backlog creado. N/N US en Sprint X. Total: N SP.
Epic: EP-XX (ID: XXXX)
Features: [FT-01: XXXX] [FT-02: XXXX]
US: [US-01: XXXX] ... [US-0N: XXXX]
```

**dev-agent** (al iniciar):
```
🔵 Iniciando implementación.
   Rama: feature/[nombre]
   Cubre: US-XX a US-XX (sprint N)
   Archivos a crear: [lista COMPLETA incluyendo tests E2E]
```

**dev-agent** (al completar):
```
✅ Implementación completada.
   PR: [link]
   Tests unitarios: N creados, todos en verde
   Tests E2E: smoke.spec.ts creado con N specs
   Endpoints/componentes: [lista]
```

**code-review** (si aprueba):
```
✅ Code Review APROBADO.
   [✓] Cada item del checklist marcado
   ✅ Tests E2E presentes
   ✅ playwright.config.ts con screenshot: 'on'
   PR mergeado. Listo para QA.
```

**supervisor** (en cada gate):
```
✅ GATE N PASSED — [timestamp] — [N/N criterios verificados]
🔴 GATE N BLOQUEADO — criterio: [detalle] — acción: [qué se hizo]
```

---

## Cómo Adaptar Esta Arquitectura a Otro Proyecto

### 1. Crear CLAUDE.md con las secciones obligatorias

Define el equipo, el stack, el modelo de datos canónico, los gates y el flujo de estados. Este archivo es la constitución — todos los agentes lo leen primero.

### 2. Crear `.claude/agents/` con las instrucciones de cada agente

Cada archivo `.md` en esta carpeta define:
- Rol y responsabilidades
- Lo que NO puede hacer
- Proceso paso a paso
- Formato de comentarios esperado

### 3. Crear `.claude/rules/` por dominio técnico

Separa las reglas técnicas por área: backend, frontend, testing, pipeline, devops, user-stories. Esto permite que cada agente lea solo lo que necesita.

### 4. Configurar `.claude/settings.json` con hooks

Los hooks son el mecanismo de enforcement automático. Ver `docs/02-hooks-y-enforcement.md` para la referencia completa.

### 5. Definir los gates y sus checklists

Cada gate debe tener criterios verificables con herramientas, no con intuición. El supervisor los verifica uno a uno.
