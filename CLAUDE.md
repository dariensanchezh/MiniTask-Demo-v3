# MiniTask-Demo — Equipo Sintético de Desarrollo

## ¿Qué demuestra este proyecto?

Este repositorio es una demostración en vivo de un **equipo sintético de desarrollo de software** compuesto íntegramente por agentes de IA especializados. Cada agente tiene un rol definido, responsabilidades claras y no puede invadir el territorio de otro.

El equipo entrega un producto real — una aplicación web de gestión de tareas — ejecutando el ciclo de vida completo de ingeniería de software:

```
Backlog  →  Implementación  →  Code Review  →  CI/CD Pipeline  →  QA  →  Cierre de Sprint
```

No hay intervención humana en la ejecución. El supervisor verifica; los demás construyen.

---

## El Equipo Sintético

| Agente | Rol | Analogía humana | Herramientas |
|--------|-----|----------------|-------------|
| **po-analista** | Define historias de usuario con criterios Dado/Cuando/Entonces, crea la jerarquía Epic → Feature → US en Azure DevOps | Product Owner | Azure DevOps Boards |
| **dev-agent** | Implementa backend, frontend, tests unitarios y E2E en una rama `feature/*` | Full-Stack Developer | Git, .NET CLI, npm |
| **code-review** | Revisa el PR contra un checklist estricto, vota Approved o Rejected | Senior Dev / Tech Lead | Azure DevOps PRs |
| **qa-tester** | Crea el Test Plan, ejecuta Playwright E2E contra producción, adjunta evidencia | QA Engineer | Playwright, Azure DevOps Test Plans |
| **supervisor** | Verifica cada Gate con herramientas, es el único que cierra US y sprint | Engineering Manager | Todas |

### Flujo de trabajo por sprint

```
GATE 0 (infra ok?)
    ↓
po-analista → crea Epic + Features + US en Azure DevOps
    ↓ GATE 1 (backlog listo?)
dev-agent → implementa código + tests en feature/* → abre PR
    ↓
code-review → revisa PR → vota Approved → merge a develop
    ↓ GATE 2 (código aprobado?)
pipeline CI/CD → develop (BuildFrontend + BuildAndTest) → merge a main → deploy
    ↓ GATE 3 (deploy exitoso?)
qa-tester → ejecuta Playwright E2E contra producción → adjunta resultados
    ↓ GATE FINAL
supervisor → cierra US + sprint
```

---

## Identidad del Proyecto

- **Organización Azure DevOps:** QUISIT
- **Proyecto:** MiniTask-Demo-v3
- **Repositorio:** https://dev.azure.com/QUISIT/MiniTask-Demo-v3/_git/MiniTask-Demo-v3
- **Branch principal:** main | **Branch desarrollo:** develop
- **Service Connection:** MiniTask-AzureServiceConnection
- **App Service:** app-minitask-v3 | **Resource Group:** rg-minitask-demo
- **URL de producción:** https://app-minitask-v3.azurewebsites.net

## Stack Técnico

- **Backend:** .NET 9 Minimal API — toda la lógica en `Program.cs`, sin capas
- **Frontend:** Vue 3 + Vite + TypeScript — servido como archivos estáticos desde `wwwroot/`
- **Base de datos:** SQLite con EF Core (`Data Source=minitask.db`)
- **Tests unitarios:** xUnit con WebApplicationFactory (in-memory DB)
- **Tests E2E:** Playwright (`@playwright/test`) contra la URL de Azure — **OBLIGATORIOS en cada sprint**
- **CI/CD:** Azure Pipelines — 4 stages: `BuildFrontend` → `BuildAndTest` → `Deploy` → `E2ETests`

## Estructura de Archivos

```
MiniTask-Demo-v3/
├── CLAUDE.md
├── MiniTask.sln
├── src/MiniTask.API/
│   ├── Program.cs
│   ├── Models/TaskItem.cs
│   ├── Data/AppDbContext.cs
│   └── wwwroot/               ← dist de Vue copiado aquí en CI
├── frontend/
│   └── src/
│       ├── App.vue
│       ├── components/        ← TaskList.vue, TaskCard.vue, TaskForm.vue
│       └── stores/tasks.ts
├── tests/
│   ├── MiniTask.UnitTests/TaskApiTests.cs
│   └── MiniTask.E2ETests/     ← OBLIGATORIO en cada sprint — nunca omitir
│       ├── playwright.config.ts
│       └── specs/smoke.spec.ts
├── infra/provision.sh
├── azure-pipelines.yml
└── .claude/
    ├── settings.json          ← hooks automáticos de enforcement
    ├── agents/                ← po-analista.md, code-review.md
    └── rules/                 ← backend.md, frontend.md, testing.md,
                               ← pipeline.md, devops.md, agents.md, user-stories.md
```

## Modelo de Datos — Fuente de Verdad

`TaskItem` tiene exactamente **4 campos**. No agregar campos sin US que lo justifique:

```csharp
public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Pending";  // Pending | InProgress | Done
}
```

> **No existe `CreatedAt` ni ningún campo adicional.** El code-review NO debe exigir campos no documentados aquí.

## User Stories — Planificación de Sprints

| Sprint | Feature | US | SP | Estado |
|--------|---------|----|----|--------|
| 1 — API REST | FT-01 | US-01 a US-06 | 8 | 🔲 Pendiente |
| 2 — Interfaz Web | FT-02 | US-07 a US-11 | 8 | 🔲 Pendiente |
| 3 — Filtros y Evidencias | FT-03 | US-12, US-13 | 5 | 🔲 Pendiente |

Criterios de aceptación completos (Dado/Cuando/Entonces): `.claude/rules/user-stories.md`

---

## Phase Gates — El Supervisor los Verifica con Herramientas

### GATE 0 — Prerequisites
```
[ ] App Service app-minitask-v3 → Running
[ ] Service Connection MiniTask-AzureServiceConnection → Ready
[ ] Environment "MiniTask-Production" existe en Pipelines
[ ] Ramas main y develop existen
[ ] Sprint existe en Azure DevOps Boards
```

### GATE 1 — Backlog listo
```
[ ] Epic creado con descripción
[ ] Features vinculadas al Epic (parent = Epic ID)
[ ] US del sprint vinculadas a Feature (parent = Feature ID)
[ ] Cada US tiene criterios Dado/Cuando/Entonces y Story Points
[ ] Comentario del po-analista con IDs de Epic, Features y US
```
**BLOQUEO:** No avanzar a GATE 2 sin jerarquía Epic → Feature → US.

### GATE 2 — Código revisado y aprobado
```
[ ] Rama feature/* con todos los archivos de la estructura esperada
[ ] tests/MiniTask.E2ETests/ EXISTE (package.json + playwright.config.ts + specs/smoke.spec.ts)
[ ] playwright.config.ts tiene screenshot: 'on' y outputDir: 'test-results'
[ ] PR desde feature/* → develop existe y está mergeado
[ ] PR tiene vote Approved del code-review
[ ] Pipeline BuildAndTest en develop: verde
[ ] US del sprint en estado Resolved
```
**BLOQUEO:** El hook en `settings.json` verifica `smoke.spec.ts` en el repo remoto antes de crear el PR.

### GATE 3 — Deploy exitoso
```
[ ] Pipeline en main: todos los stages verdes (4 stages)
[ ] GET /health → HTTP 200
[ ] / → frontend Vue cargado
[ ] /swagger → accesible
[ ] POST /api/tasks → HTTP 201
```

### GATE FINAL — QA y cierre del sprint
```
[ ] Test Plan "MiniTask Sprint N" con N TCs en Azure DevOps
[ ] Los N TCs tienen resultado Passed en Test Results
[ ] Test Run con resumen adjunto (playwright-sprintN-summary.txt)
[ ] Screenshots disponibles como artefacto playwright-screenshots
[ ] Las N US en estado Closed (solo supervisor)
[ ] Sprint N cerrado manualmente: ADO UI → Sprints → Complete Sprint
```

## Flujo de Estados de Work Items

```
New → Active (dev-agent) → Resolved (code-review) → Closed (solo supervisor)
```

> ⚠️ Solo el supervisor puede marcar Closed. Hook activo en `settings.json` bloquea cualquier otro agente.

---

## Diagnóstico Rápido

| Síntoma | Causa | Regla / Solución |
|---------|-------|-----------------|
| JS/CSS se sirven como `text/html` | `UseStaticFiles` con PhysicalFileProvider en Azure Linux | Ver `.claude/rules/backend.md` — usar MapFallback |
| Test de filtro devuelve vacío (POST=201 pero GET=[]) | `Guid.NewGuid()` dentro del lambda | Ver `.claude/rules/testing.md` — Guid fuera del lambda |
| `git push` no actualiza el remote | GCM no interactivo en background | Ver `.claude/rules/devops.md` — PAT via http.extraHeader |
| Push rechazado non-fast-forward | Historia divergida en rama remota | `git push --force` + documentar motivo |
| TC-01/02 E2E fallan tras deploy | Cold start de App Service | Ver `.claude/rules/pipeline.md` — warm-up step |
| Pipeline no arranca tras merge | Trigger no se dispara en merges de PR | Ver `.claude/rules/pipeline.md` — trigger manual |
| `Where(Contains)` en EF InMemory devuelve vacío | EF InMemory no evalúa Contains en IQueryable | Ver `.claude/rules/backend.md` — ToListAsync primero |
| Hook GATE 2 falla aunque E2E existen | Hook verifica FS local, no el remote | Hook en `settings.json` usa `repo_list_directory` |
| code-review bloquea por campo inexistente | LLM infiere campos estándar no definidos | Modelo canónico en este CLAUDE.md — supervisor puede sobreescribir |
| Test Run falla con error de encoding | Tildes/em-dashes en nombre del run | Solo ASCII en campo `name` del Test Run |
| `builder.WebHost.UseWebRoot()` lanza NotSupportedException | Incompatible con WebApplicationFactory | Nunca usar — ver `.claude/rules/backend.md` |
| `BuildFrontend` falla con "Path does not exist: wwwroot" | Falta `mkdir -p` + `cp -r dist/.` en el script | Ver `.claude/rules/pipeline.md` |
