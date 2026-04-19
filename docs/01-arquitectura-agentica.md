# Arquitectura Agéntica — Referencia para Proyectos

Cómo organizar un proyecto de software para que sea ejecutado por un equipo sintético de agentes IA especializados. Sirve como plantilla reutilizable para cualquier proyecto.

---

## Concepto: Equipo Sintético

Un equipo sintético reemplaza los roles humanos de un sprint con agentes IA, cada uno con responsabilidades claramente delimitadas. La clave es que **ningún agente puede invadir el territorio de otro**, y las reglas se aplican automáticamente mediante hooks — no por buena voluntad.

### Flujo de trabajo por sprint

```
Backlog  →  Implementación  →  Code Review  →  CI/CD  →  QA  →  Cierre
```

### Roles recomendados

| Agente | Analogía humana | Responsabilidad | NO puede |
|--------|----------------|----------------|---------|
| `po-analista` | Product Owner | Define US con criterios Dado/Cuando/Entonces, crea jerarquía en la herramienta de gestión | Crear US sin Epic/Feature padre |
| `dev-agent` | Full-Stack Developer | Implementa en `feature/*`, unit tests, E2E tests | Commitear a main/develop; cerrar US |
| `code-review` | Tech Lead | Revisa PR contra checklist, vota Approved/Rejected | Exigir campos no documentados en CLAUDE.md |
| `qa-tester` | QA Engineer | Ejecuta E2E contra producción, adjunta evidencia | Cerrar US |
| `supervisor` | Engineering Manager | Verifica gates con herramientas, cierra US y sprint | Ejecutar trabajo de otro agente |

### Reglas del supervisor

- Nunca ejecuta trabajo de otro agente — solo verifica
- Verifica siempre con herramientas, nunca asume
- Es el **único** que puede marcar US como `Closed`
- Puede sobreescribir un voto de code-review documentando el motivo

---

## Estructura de Archivos

```
proyecto/
├── CLAUDE.md                        ← Constitución del equipo (fuente de verdad)
├── .claude/
│   ├── settings.json                ← Hooks automáticos de enforcement
│   ├── settings.local.json          ← Permisos locales de sesión (no commitear)
│   ├── agents/                      ← Instrucciones por agente
│   │   ├── code-review.md
│   │   ├── po-analista.md
│   │   └── [otros agentes].md
│   └── rules/                       ← Reglas técnicas por dominio
│       ├── agents.md                ← Tabla de responsabilidades y formatos
│       ├── user-stories.md          ← US de todos los sprints (fuente de verdad)
│       ├── backend.md
│       ├── frontend.md
│       ├── testing.md
│       ├── pipeline.md
│       └── devops.md
└── [código del proyecto]
```

**Separación clave:** `agents/` contiene instrucciones de *rol* (quién soy, qué hago). `rules/` contiene restricciones *técnicas* por dominio (cómo funciona el stack). Un agente puede necesitar leer varias rules; las rules son reutilizables entre agentes.

---

## CLAUDE.md — La Constitución del Equipo

El archivo `CLAUDE.md` en la raíz es lo primero que lee todo agente. Es la fuente de verdad del proyecto. Si hay contradicción entre CLAUDE.md y cualquier otro archivo, CLAUDE.md gana.

### Secciones obligatorias

```markdown
## El Equipo Sintético
Tabla: Agente | Rol | Herramientas | Lo que NO puede hacer

## Flujo de trabajo por sprint
Diagrama con los gates: GATE 0 → agente → GATE 1 → agente → ... → GATE FINAL

## Identidad del Proyecto
- Herramienta de gestión (Azure DevOps, Jira, Linear, etc.) + organización/proyecto
- Branch principal y branch de desarrollo
- URL de producción
- Nombres de service connections / tokens necesarios

## Stack Técnico
Backend, frontend, base de datos, tests, CI/CD — con versiones

## Estructura de Archivos
Árbol de directorios esperado del proyecto

## Modelo de Datos — Fuente de Verdad
Definición EXACTA: campos, tipos, valores válidos, defaults
⚠️ Nunca agregar campos sin una US que lo justifique

## User Stories — Planificación de Sprints
Tabla resumen: Sprint | Feature | US | SP | Estado
(El detalle va en .claude/rules/user-stories.md)

## Phase Gates — checklists verificables
Uno por gate, con criterios que se pueden comprobar con herramientas

## Flujo de Estados de Work Items
New → Active → Resolved → Closed
Con qué agente hace cada transición

## Diagnóstico Rápido
Tabla: Síntoma | Causa | Solución
(Acumular aquí los problemas descubiertos durante el proyecto)
```

### El modelo canónico — principio crítico

El modelo de datos documentado en CLAUDE.md es **definitivo**. El agente code-review no puede exigir campos que no estén aquí. Si lo hace, está alucinando y el supervisor puede sobreescribir el veredicto. Documentar esto explícitamente en CLAUDE.md evita ciclos de rechazo injustificado.

---

## Phase Gates — Sistema de Control

Los gates son puntos de no-retorno que el supervisor verifica con herramientas antes de autorizar el avance. **Nunca se asumen — siempre se verifican.**

### GATE 0 — Prerequisites

```
[ ] Infraestructura corriendo (servidor, base de datos, servicios externos)
[ ] Integraciones listas (tokens, service connections, permisos)
[ ] Branches main y develop existen
[ ] Sprint creado en la herramienta de gestión
```

**Bloqueo:** Sin infraestructura, no hay nada que hacer. El supervisor resuelve antes de convocar al po-analista.

### GATE 1 — Backlog listo

```
[ ] Epic creado con descripción
[ ] Features vinculadas al Epic (parent = Epic ID) — verificar el vínculo
[ ] US del sprint vinculadas a Feature con criterios Dado/Cuando/Entonces
[ ] Story Points asignados a cada US
[ ] Comentario del po-analista con todos los IDs generados
```

**Bloqueo:** No avanzar sin jerarquía Epic → Feature → US completa y verificada.

### GATE 2 — Código revisado y aprobado

```
[ ] Rama feature/* con todos los archivos del sprint
[ ] Tests E2E presentes — el hook verifica esto antes de permitir el PR
[ ] PR desde feature/* → develop mergeado
[ ] Vote Approved del code-review
[ ] Pipeline de CI en develop: verde
[ ] US del sprint en estado Resolved
```

**Bloqueo:** Sin aprobación del code-review, el código no llega a main.

### GATE 3 — Deploy exitoso

```
[ ] Pipeline en main: todos los stages verdes
[ ] Health endpoint responde HTTP 200
[ ] Frontend accesible en URL de producción
[ ] API respondiendo en producción
```

### GATE FINAL — QA y cierre

```
[ ] Test Plan con todos los TCs en la herramienta de gestión
[ ] Todos los TCs con resultado Passed
[ ] Test Run con resumen adjunto
[ ] Evidencia (screenshots, logs) como artefacto del pipeline
[ ] Todas las US en estado Closed — solo el supervisor puede hacer esto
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
| Active → Resolved | code-review | Al aprobar y mergear el PR |
| Resolved → **Closed** | **Solo supervisor** | Tras QA Passed confirmado |

Este flujo se **enforce con un hook** en `settings.json` — no basta con documentarlo.

---

## Formatos de Comunicación Estandarizados

Los formatos estandarizados permiten que el supervisor y cualquier sistema de seguimiento pueda parsear el estado del sprint sin ambigüedad.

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
   Archivos a crear: [lista COMPLETA — incluyendo tests E2E]
```

**dev-agent** (al completar):
```
✅ Implementación completada.
   PR: [link]
   Tests unitarios: N creados, todos en verde
   Tests E2E: [archivo].spec.ts creado con N specs
   Endpoints/componentes: [lista]
```

**code-review** (si aprueba):
```
✅ Code Review APROBADO.
   [✓] Cada item del checklist marcado
   PR mergeado. Listo para QA.
```

**qa-tester** (al terminar):
```
🟢 QA PASSED. N/N TCs Passed.
   Test Run ID: XXXX | Screenshots: artefacto [nombre] en Build #XXXX
   API verificada en: [URL de producción]
```

**supervisor** (en cada gate):
```
✅ GATE N PASSED — [timestamp] — [N/N criterios verificados]
🔴 GATE N BLOQUEADO — criterio: [detalle] — acción: [qué se hizo]
```

---

## Checklist para Arrancar un Proyecto Nuevo

```
[ ] Crear CLAUDE.md con todas las secciones obligatorias
[ ] Definir el modelo de datos canónico en CLAUDE.md
[ ] Crear .claude/agents/ con un .md por cada agente del equipo
[ ] Crear .claude/rules/ con un .md por cada dominio técnico
[ ] Escribir las US en .claude/rules/user-stories.md con formato Dado/Cuando/Entonces
[ ] Configurar .claude/settings.json con los hooks de enforcement
[ ] Agregar settings.local.json al .gitignore
[ ] Definir los gates con checklists verificables con herramientas
[ ] Documentar el flujo de estados de work items con quién hace cada transición
[ ] Establecer los formatos de comunicación de cada agente
```
