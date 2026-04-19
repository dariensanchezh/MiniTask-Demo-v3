# Dashboard y Estado Compartido — Referencia

El dashboard es el panel de control visual que permite observar el avance del sprint en tiempo real sin necesidad de consultar el sistema de gestión (Azure DevOps, Jira, etc.). Se actualiza automáticamente mediante hooks.

---

## Arquitectura del Dashboard

```
Agente ejecuta herramienta
         ↓
PostToolUse hook se dispara
         ↓
Hook llama a update-state.ps1
         ↓
Script actualiza dashboard/public/state.json
         ↓
Dashboard (Vue 3) lee state.json cada 15 segundos
         ↓
UI muestra el estado actualizado
```

El estado fluye en una sola dirección: los agentes producen eventos, los hooks los registran, el dashboard los consume.

---

## Estructura de state.json

El archivo `state.json` en `dashboard/public/` es el estado global compartido. Todos los hooks escriben aquí; el dashboard solo lee.

```json
{
  "activeSprint": 1,
  "lastUpdated": "2026-04-19T10:30:00Z",
  "gates": {
    "GATE_0": {
      "status": "passed",
      "verifiedBy": "supervisor",
      "verifiedAt": "2026-04-19T09:00:00Z",
      "criteria": {
        "G0_APP_RUNNING": { "met": true, "description": "App Service Running" },
        "G0_SVC_CONN": { "met": true, "description": "Service Connection Ready" },
        "G0_ENV": { "met": true, "description": "Environment existe" },
        "G0_BRANCHES": { "met": true, "description": "Ramas main y develop existen" },
        "G0_SPRINT": { "met": true, "description": "Sprint creado" }
      }
    },
    "GATE_1": {
      "status": "pending",
      "criteria": { ... }
    }
  },
  "workItems": [
    {
      "id": 1234,
      "type": "Epic",
      "title": "API REST MiniTask",
      "state": "Active",
      "sprint": 1,
      "storyPoints": 0,
      "parentId": 0,
      "updatedAt": "2026-04-19T09:15:00Z"
    },
    {
      "id": 1235,
      "type": "Feature",
      "title": "FT-01: CRUD Tasks",
      "state": "Active",
      "sprint": 1,
      "storyPoints": 0,
      "parentId": 1234,
      "updatedAt": "2026-04-19T09:16:00Z"
    }
  ],
  "pullRequests": [
    {
      "id": 42,
      "title": "feature/sprint1-api",
      "sourceBranch": "feature/sprint1-api",
      "targetBranch": "develop",
      "status": "merged",
      "createdBy": "dev-agent",
      "updatedAt": "2026-04-19T10:00:00Z"
    }
  ],
  "pipelineRuns": [
    {
      "id": 501,
      "branch": "develop",
      "status": "succeeded",
      "startedAt": "2026-04-19T10:05:00Z"
    }
  ],
  "activityFeed": [
    {
      "timestamp": "2026-04-19T10:30:00Z",
      "agent": "code-review",
      "description": "PR #42 aprobado y mergeado",
      "type": "success"
    }
  ]
}
```

---

## update-state.ps1 — El Script de Estado

El script PowerShell que invocan los hooks para actualizar `state.json`.

### Modos de invocación

**Actualizar un gate completo:**
```powershell
pwsh scripts/update-state.ps1 `
    -Action gate `
    -GateKey GATE_1 `
    -GateStatus passed `
    -VerifiedBy supervisor `
    -Agent supervisor `
    -ActivityDescription "GATE 1 PASSED — 5/5 criterios verificados" `
    -ActiveSprint 1
```

**Marcar un criterio individual:**
```powershell
pwsh scripts/update-state.ps1 `
    -Action gate `
    -GateKey GATE_1 `
    -GateStatus pending `
    -CriterionId G1_EPIC `
    -CriterionMet $true `
    -Agent supervisor `
    -ActivityDescription "Epic verificado en ADO" `
    -ActiveSprint 1
```

**Registrar un work item:**
```powershell
pwsh scripts/update-state.ps1 `
    -Action workitem `
    -WorkItemId 1234 `
    -WorkItemType Epic `
    -WorkItemTitle "API REST MiniTask" `
    -WorkItemState Active `
    -StoryPoints 0 `
    -Sprint 1 `
    -ParentId 0 `
    -Agent po-analista `
    -ActivityDescription "Creado Epic 'API REST MiniTask' (ID: 1234)" `
    -ActiveSprint 1
```

**Registrar un PR:**
```powershell
pwsh scripts/update-state.ps1 `
    -Action pullrequest `
    -PrId 42 `
    -PrTitle "feature/sprint1-api: implementación completa" `
    -PrSourceBranch feature/sprint1-api `
    -PrTargetBranch develop `
    -PrStatus active `
    -PrCreatedBy dev-agent `
    -Agent dev-agent `
    -ActivityDescription "PR #42 abierto: feature/sprint1-api" `
    -ActiveSprint 1
```

**Registrar una ejecución de pipeline:**
```powershell
pwsh scripts/update-state.ps1 `
    -Action pipeline `
    -RunId 501 `
    -Branch develop `
    -PipelineStatus running `
    -Agent dev-agent `
    -ActivityDescription "Pipeline run #501 iniciado en 'develop'" `
    -ActiveSprint 1
```

---

## Componentes del Dashboard (Vue 3)

### GateStatus.vue

Muestra el estado de cada gate con un semáforo visual:
- 🟢 passed — gate superado
- 🔴 blocked — gate bloqueado (con motivo)
- 🟡 pending — pendiente de verificación

Cada gate expande sus criterios individuales al hacer clic.

### WorkItemBoard.vue

Tablero kanban con las US del sprint en columnas:
```
New → Active → Resolved → Closed
```

Cada tarjeta muestra: ID, título, tipo (Epic/Feature/US), story points y agente que hizo el último cambio.

### ActivityFeed.vue

Log cronológico de todas las acciones del equipo:
```
[10:30] code-review → PR #42 aprobado y mergeado
[10:05] dev-agent → Pipeline run #501 iniciado en 'develop'
[09:16] po-analista → Creado Feature 'FT-01' (ID: 1235)
```

### PipelinePanel.vue

Estado de los stages del pipeline:
```
BuildFrontend [✓] → BuildAndTest [✓] → Deploy [running] → E2ETests [pending]
```

### SprintSelector.vue

Permite cambiar entre sprints para ver el historial.

---

## Polling — useStatePolling.ts

```typescript
export function useStatePolling(intervalMs = 15000) {
  const store = useDashboardStore()
  
  const poll = async () => {
    const response = await fetch('/state.json?t=' + Date.now())
    const state = await response.json()
    store.updateFromState(state)
  }
  
  onMounted(() => {
    poll()
    const interval = setInterval(poll, intervalMs)
    onUnmounted(() => clearInterval(interval))
  })
}
```

El parámetro `?t=Date.now()` evita que el browser cache el archivo.

---

## Cómo Iniciar el Dashboard

```bash
cd dashboard
npm install
npm run dev
# Abrir: http://localhost:5173
```

El dashboard se auto-refresca cada 15 segundos. También tiene un botón manual "↻ Actualizar".

---

## IDs de Criterios por Gate — Referencia

Para llamar al script con el criterio correcto:

| GateKey | CriterionId | Descripción |
|---------|-------------|-------------|
| GATE_0 | G0_APP_RUNNING | App Service Running |
| GATE_0 | G0_SVC_CONN | Service Connection Ready |
| GATE_0 | G0_ENV | Environment existe |
| GATE_0 | G0_BRANCHES | Ramas main y develop existen |
| GATE_0 | G0_SPRINT | Sprint creado |
| GATE_1 | G1_EPIC | Epic creado |
| GATE_1 | G1_FEATURES | Features vinculadas |
| GATE_1 | G1_US | US vinculadas con criterios |
| GATE_1 | G1_SP | Story Points asignados |
| GATE_1 | G1_COMMENT | Comentario del po-analista |
| GATE_2 | G2_BRANCH | Rama feature/* con archivos |
| GATE_2 | G2_E2E | smoke.spec.ts existe |
| GATE_2 | G2_PR | PR mergeado a develop |
| GATE_2 | G2_APPROVED | Vote Approved del code-review |
| GATE_2 | G2_PIPELINE | Pipeline verde en develop |
| GATE_2 | G2_RESOLVED | US en estado Resolved |
| GATE_3 | G3_PIPELINE | Pipeline verde en main (4 stages) |
| GATE_3 | G3_HEALTH | GET /health → HTTP 200 |
| GATE_3 | G3_FRONTEND | Frontend Vue cargado |
| GATE_3 | G3_SWAGGER | /swagger accesible |
| GATE_3 | G3_API | POST /api/tasks → HTTP 201 |
| GATE_FINAL | GF_TEST_PLAN | Test Plan con TCs |
| GATE_FINAL | GF_TC_PASSED | Todos los TCs Passed |
| GATE_FINAL | GF_TEST_RUN | Test Run con resumen |
| GATE_FINAL | GF_SCREENSHOTS | Artefacto playwright-screenshots |
| GATE_FINAL | GF_US_CLOSED | Todas las US Closed |
| GATE_FINAL | GF_SPRINT_CLOSED | Sprint cerrado |

---

## Cómo Adaptar el Dashboard a Otro Proyecto

1. **Modificar `state.json`:** Ajustar los gates y criterios a los del nuevo proyecto
2. **Actualizar los IDs de criterios** en `update-state.ps1`
3. **Ajustar los hooks** en `settings.json` para llamar al script con los IDs correctos
4. **Adaptar los componentes Vue** si la estructura de datos cambia significativamente

El dashboard no es obligatorio para que el equipo sintético funcione — es una herramienta de observabilidad para el supervisor y los stakeholders. El equipo puede operar sin él siempre que los hooks de enforcement en `settings.json` estén activos.
