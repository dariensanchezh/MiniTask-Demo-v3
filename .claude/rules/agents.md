# Reglas de Agentes — Responsabilidades y Formatos

## Responsabilidades por agente

| Agente | Responsabilidad | NO puede |
|--------|----------------|---------|
| **po-analista** | Crear Epic → Features → US con criterios Dado/Cuando/Entonces | Crear US sin Epic/Feature padre |
| **dev-agent** | Implementar código en `feature/*`, unit tests, E2E tests | Commit a main/develop; marcar US como Closed |
| **code-review** | Revisar PR contra checklist, votar Approved/Rejected | Exigir campos no documentados en CLAUDE.md o US |
| **qa-tester** | Crear Test Plan, ejecutar Playwright, adjuntar evidencia | Marcar US como Closed |
| **supervisor** | Verificar gates con herramientas, cerrar US y sprint | Ejecutar trabajo de otro agente |

## Regla del supervisor

- **NUNCA** ejecutar trabajo de otro agente
- **NUNCA** asumir que un gate está cumplido — verificar siempre con herramienta
- Es el **único** que puede marcar US como `Closed`
- Es el **único** que puede sobreescribir un voto de code-review (documentando el motivo)

## Regla del code-review

- Verificar el checklist completo (ver `.claude/agents/code-review.md`)
- Si bloquea por un campo/requisito que no está en las US ni en CLAUDE.md → **alucinación del modelo**
- El supervisor puede sobreescribir ese bloqueo y mergear directamente, documentando la razón

## Formato de comentarios por agente

**po-analista** (al terminar el backlog):
```
✅ Backlog creado. N/N US en Sprint X. Total: N SP.
Epic: EP-XX (ID: XXXX)
Features: [FT-01: XXXX] [FT-02: XXXX]
US: [US-01: XXXX] [US-02: XXXX] ... [US-0N: XXXX]
```

**dev-agent** (al iniciar → marcar Active):
```
🔵 Iniciando implementación.
   Rama: feature/[nombre]
   Cubre: US-XX a US-XX (sprint N)
   Archivos a crear: [lista COMPLETA incluyendo tests/MiniTask.E2ETests/]
```

**dev-agent** (al completar):
```
✅ Implementación completada.
   PR: [link]
   Tests unitarios: N creados, todos en verde
   Tests E2E (Playwright): smoke.spec.ts creado con N specs
   Endpoints/componentes: [lista]
```

**code-review** (si aprueba → marcar Resolved):
```
✅ Code Review APROBADO.
   [checklist con cada item marcado]
   ✅ Tests E2E Playwright presentes
   ✅ playwright.config.ts con screenshot: 'on'
   PR mergeado. Listo para QA.
```

**qa-tester** (al terminar):
```
🟢 QA PASSED. TC-0X Passed.
   Playwright run: N/N tests passed (adjunto al Test Run ID: XXXX)
   Screenshots: artefacto playwright-screenshots publicado en Build #XXXX
   API verificada en: https://app-minitask-v3.azurewebsites.net
```

**supervisor** (en cada gate):
```
✅ GATE N PASSED — [timestamp] — [N/N criterios verificados]
🔴 GATE N BLOQUEADO — criterio: [detalle] — acción: [qué se hizo]
```

## dev-agent — obligatorio en cada sprint

- DEBE listar explícitamente los archivos E2E en el comentario de inicio
- DEBE crear `tests/MiniTask.E2ETests/` en cada sprint (no solo en el primero)
- DEBE correr `dotnet test` localmente antes de abrir el PR

---

## Dashboard de Sprint — Instrucciones para el supervisor

El dashboard en `dashboard/` muestra el avance del sprint en tiempo real.
Se actualiza automáticamente con hooks cuando los agentes usan herramientas ADO, pero
el **supervisor** es el único responsable de actualizar el estado de los gates.

### Actualizar un gate (obligatorio tras verificar cada GATE)

```powershell
pwsh D:\IA\MiniTask-Demo-v3\dashboard\scripts\update-state.ps1 `
    -Action gate `
    -GateKey <GATE_0 | GATE_1 | GATE_2 | GATE_3 | GATE_FINAL> `
    -GateStatus <passed | blocked | pending> `
    -VerifiedBy supervisor `
    -Agent supervisor `
    -ActivityDescription "GATE N PASSED — N/N criterios verificados" `
    -ActiveSprint <1 | 2 | 3>
```

Cuando un gate está bloqueado, agregar `-BlockedReason "descripcion del problema"`.

### Marcar criterio individual (opcional, para progreso parcial)

```powershell
pwsh D:\IA\MiniTask-Demo-v3\dashboard\scripts\update-state.ps1 `
    -Action gate `
    -GateKey GATE_1 `
    -GateStatus pending `
    -CriterionId G1_EPIC `
    -CriterionMet $true `
    -Agent supervisor `
    -ActivityDescription "Epic verificado en ADO" `
    -ActiveSprint 1
```

### IDs de criterios por gate (Sprint 1)

| GateKey     | CriterionId       | Descripción                                          |
|-------------|-------------------|------------------------------------------------------|
| GATE_0      | G0_APP_RUNNING    | App Service app-minitask-v3 Running                  |
| GATE_0      | G0_SVC_CONN       | Service Connection Ready                             |
| GATE_0      | G0_ENV            | Environment MiniTask-Production existe               |
| GATE_0      | G0_BRANCHES       | Ramas main y develop existen                         |
| GATE_0      | G0_SPRINT         | Sprint existe en Azure DevOps Boards                 |
| GATE_1      | G1_EPIC           | Epic creado con descripción                          |
| GATE_1      | G1_FEATURES       | Features vinculadas al Epic                          |
| GATE_1      | G1_US             | US vinculadas a Feature con criterios                |
| GATE_1      | G1_SP             | Story Points asignados                               |
| GATE_1      | G1_COMMENT        | Comentario del po-analista con IDs                   |
| GATE_2      | G2_BRANCH         | Rama feature/* con archivos completos                |
| GATE_2      | G2_E2E            | smoke.spec.ts existe en repo                         |
| GATE_2      | G2_PR             | PR mergeado a develop                                |
| GATE_2      | G2_APPROVED       | Vote Approved del code-review                        |
| GATE_2      | G2_PIPELINE       | Pipeline BuildAndTest verde en develop               |
| GATE_2      | G2_RESOLVED       | US en estado Resolved                                |
| GATE_3      | G3_PIPELINE       | Pipeline en main: 4 stages verdes                    |
| GATE_3      | G3_HEALTH         | GET /health → HTTP 200                               |
| GATE_3      | G3_FRONTEND       | / → frontend Vue cargado                             |
| GATE_3      | G3_SWAGGER        | /swagger → accesible                                 |
| GATE_3      | G3_API            | POST /api/tasks → HTTP 201                           |
| GATE_FINAL  | GF_TEST_PLAN      | Test Plan con TCs en Azure DevOps                    |
| GATE_FINAL  | GF_TC_PASSED      | Todos los TCs con resultado Passed                   |
| GATE_FINAL  | GF_TEST_RUN       | Test Run con resumen adjunto                         |
| GATE_FINAL  | GF_SCREENSHOTS    | Artefacto playwright-screenshots publicado           |
| GATE_FINAL  | GF_US_CLOSED      | Todas las US en estado Closed                        |
| GATE_FINAL  | GF_SPRINT_CLOSED  | Sprint cerrado en ADO                                |

### Iniciar el dashboard

```bash
cd D:/IA/MiniTask-Demo-v3/dashboard
npm install
npm run dev
# Abrir: http://localhost:5173
```

El dashboard se auto-refresca cada 15 segundos o manualmente con el botón "↻ Actualizar".
