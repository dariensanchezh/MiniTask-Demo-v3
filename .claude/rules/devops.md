# Reglas de DevOps — Ramas, PRs, Gates, Work Items

## Ramas

- **NUNCA** commits directos a `main` o `develop`
- Todo el código va en `feature/[nombre-feature]`
- Flujo: `feature/*` → `develop` → `main`

## Git push — autenticación

El Git Credential Manager (GCM) falla silenciosamente en contexto no interactivo (background). Usar PAT directamente:

```bash
PAT=$(python -c "import json; d=json.load(open(r'C:\Users\darie\AppData\Roaming\Claude\claude_desktop_config.json')); print(d['mcpServers']['azure-devops']['env']['AZURE_DEVOPS_EXT_PAT'])")
B64=$(echo -n ":$PAT" | base64 -w 0)
git -c http.extraHeader="Authorization: Basic $B64" push origin [branch]
```

Después de cada push, verificar que aterrizó con `mcp__azure-devops__repo_get_branch_by_name` — comparar `objectId` con el commit local.

## Git push — rama remota con historia divergida

Si el remote tiene commits que no están en el historial local (rama dejada por un agente fallido):
1. Verificar con `repo_get_branch_by_name` el `objectId` del remote
2. Si contiene trabajo fallido/vacío, usar `git push --force` documentando el motivo

## Jerarquía de Work Items — obligatoria

Azure DevOps exige esta jerarquía **antes** de crear las US:

```
Epic → Feature → User Story → Task (opcional)
```

El po-analista DEBE crear Epic y Features primero. GATE 1 bloquea si falta la jerarquía.

## Flujo de estados de Work Items

```
New → Active → Resolved → Closed
```

| Transición | Quién | Cuándo |
|-----------|-------|--------|
| New → Active | dev-agent | Al iniciar implementación |
| Active → Resolved | code-review | Al aprobar el PR |
| Resolved → **Closed** | **Solo supervisor** | Tras TC Passed en Test Results |

> ⚠️ **NUNCA** marcar una US como `Closed` desde ningún agente que no sea el supervisor. Hook activo en `settings.json` bloquea esta transición.
> El proceso es Agile — no existe el estado "In Review".

## PRs

- El PR no puede mergearse sin vote `Approved` del code-review
- El code-review usa el checklist completo (ver `.claude/agents/code-review.md`)
- GATE 2 verifica existencia de `smoke.spec.ts` en el repo remoto antes de crear el PR (hook automático)

## Nombres en Azure DevOps REST API

- Usar solo caracteres ASCII en el campo `name` de Test Run — tildes y em-dashes causan error 400

## Cerrar sprint

No existe API directa. Requiere acción manual:
**Azure DevOps Boards UI → Sprints → [Sprint N] → Complete Sprint**

## IDs operativos del proyecto

> Completar tras crear el proyecto en Azure DevOps

| Recurso | ID |
|---------|-----|
| Pipeline definition | *(obtener con `pipelines_get_build_definitions`)* |
| Agent queue | *(obtener con `pipelines_get_builds`)* |
| Repository GUID | *(obtener con `repo_get_repo_by_name_or_id`)* |
| Organización | QUISIT |
| Proyecto | MiniTask-Demo-v3 |

> ⚠️ Actualizar el hook de GATE 2 en `settings.json` con el Repository GUID real una vez creado el proyecto.
