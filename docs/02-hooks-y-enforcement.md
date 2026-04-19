# Hooks y Enforcement Automático — Referencia

Los hooks en `.claude/settings.json` son el mecanismo central que convierte las reglas del equipo en restricciones técnicas aplicadas automáticamente. Sin hooks, las reglas son sugerencias; con hooks, son bloqueos.

---

## Qué es un Hook en Claude Code

Un hook es un comando de shell que Claude Code ejecuta automáticamente antes (`PreToolUse`) o después (`PostToolUse`) de que un agente use una herramienta. También existe el evento `Stop` (al terminar la sesión).

### Anatomía de un hook

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "NombreDeLaHerramienta",
        "hooks": [
          {
            "type": "command",
            "shell": "powershell",
            "command": "... script que valida ...",
            "statusMessage": "Mensaje visible al usuario mientras ejecuta..."
          }
        ]
      }
    ]
  }
}
```

### Cómo recibe datos el hook

El hook recibe por stdin un JSON con la estructura:

```json
{
  "tool_input": {
    "command": "git push ...",
    "... otros parámetros de la herramienta ..."
  },
  "tool_response": {
    "output": "... resultado de la herramienta (solo en PostToolUse) ..."
  }
}
```

### Cómo bloquea el hook

Para bloquear la ejecución, el hook devuelve a stdout un JSON con `continue: false`:

```json
{
  "continue": false,
  "stopReason": "Mensaje descriptivo del bloqueo para el agente"
}
```

Para pasar sin bloquear, devuelve `{}` o un JSON vacío.

Para inyectar un mensaje al contexto del agente sin bloquear:

```json
{
  "systemMessage": "Mensaje informativo que el agente verá en su contexto"
}
```

---

## Los Tres Tipos de Hooks en MiniTask-Demo-v3

### PreToolUse — Validación antes de ejecutar

Bloquean operaciones prohibidas. Si el hook devuelve `continue: false`, la herramienta **no se ejecuta**.

### PostToolUse — Registro después de ejecutar

Registran el resultado de operaciones en el dashboard o inyectan recordatorios. La herramienta ya ejecutó; el hook reacciona al resultado.

### Stop — Al finalizar la sesión

Se ejecuta cuando el agente termina su turno. En MiniTask-Demo-v3 se usa para mostrar el resumen de gates.

---

## Hook 1: Protección de Ramas (PreToolUse → Bash)

**Propósito:** Bloquear `git commit` y `git push` directos a `main` o `develop`.

```json
{
  "matcher": "Bash",
  "hooks": [
    {
      "type": "command",
      "shell": "powershell",
      "command": "$d=$input|ConvertFrom-Json; $c=$d.tool_input.command; if($c -match 'git\\s+commit|git\\s+push'){ $b=git branch --show-current 2>$null; if($b -eq 'main' -or $b -eq 'develop'){ @{continue=$false; stopReason=\"ERROR: No commits/push directos a '$b'. El equipo sintetico trabaja en ramas feature/*\"}|ConvertTo-Json -Compress; exit 1 } }",
      "statusMessage": "Verificando rama git — solo feature/* permitido..."
    }
  ]
}
```

**Lógica:**
1. Lee el comando Bash que el agente intenta ejecutar
2. Si contiene `git commit` o `git push`, verifica la rama actual
3. Si la rama es `main` o `develop`, bloquea con mensaje de error
4. Cualquier otra rama (como `feature/*`) pasa sin problema

**Para adaptar:** Cambiar los nombres de ramas protegidas en la condición `-eq 'main' -or $b -eq 'develop'`.

---

## Hook 2: GATE 2 — Verificar smoke.spec.ts antes del PR (PreToolUse → repo_create_pull_request)

**Propósito:** Bloquear la creación de un PR si los tests E2E no existen en el repositorio remoto.

```json
{
  "matcher": "mcp__azure-devops__repo_create_pull_request",
  "hooks": [
    {
      "type": "command",
      "shell": "powershell",
      "command": "$d=$input|ConvertFrom-Json; $branch=$d.tool_input.sourceRefName -replace 'refs/heads/',''; $PAT=[System.Environment]::GetEnvironmentVariable('AZURE_DEVOPS_EXT_PAT'); $b64=[Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(':'+$PAT)); $headers=@{Authorization=\"Basic $b64\"}; try { $null=Invoke-RestMethod -Uri \"https://dev.azure.com/ORG/PROYECTO/_apis/git/repositories/REPO_GUID/_apis/git/items?path=/tests/E2ETests/specs/smoke.spec.ts&versionDescriptor.version=$branch&versionDescriptor.versionType=branch&api-version=7.0\" -Headers $headers -Method Get -ErrorAction Stop; @{}|ConvertTo-Json -Compress } catch { @{continue=$false; stopReason=\"GATE 2 BLOQUEADO: smoke.spec.ts no encontrado en la rama '$branch'. El dev-agent debe crear los tests E2E antes de abrir el PR.\"}|ConvertTo-Json -Compress; exit 1 }",
      "statusMessage": "GATE 2 — verificando smoke.spec.ts en el repo remoto..."
    }
  ]
}
```

**Lógica:**
1. Extrae el nombre de la rama fuente del PR
2. Hace una llamada a la API de Azure DevOps para verificar si `smoke.spec.ts` existe en esa rama
3. Si no existe (HTTP 404), bloquea la creación del PR con un mensaje claro

**Para adaptar:**
- Reemplazar `ORG`, `PROYECTO`, `REPO_GUID` con los valores reales
- Cambiar la ruta del archivo a verificar según el stack de testing del proyecto
- Cambiar el matcher si la herramienta de gestión de repositorios es diferente

---

## Hook 3: Proteger Cierre de US (PreToolUse → wit_update_work_item)

**Propósito:** Bloquear que cualquier agente que no sea el supervisor marque una US como `Closed`.

```json
{
  "matcher": "mcp__azure-devops__wit_update_work_item",
  "hooks": [
    {
      "type": "command",
      "shell": "powershell",
      "command": "$d=$input|ConvertFrom-Json; $fields=$d.tool_input.fields; $state=$null; if($fields.'System.State'){$state=$fields.'System.State'}; if($state -eq 'Closed'){ @{continue=$false; stopReason='REGLA VIOLADA: Solo el supervisor puede marcar US como Closed. El ciclo es: New -> Active (dev-agent) -> Resolved (code-review) -> Closed (supervisor).'}|ConvertTo-Json -Compress; exit 1 }",
      "statusMessage": "Verificando transicion de estado — solo supervisor puede cerrar..."
    }
  ]
}
```

**Lógica:**
1. Lee el campo `System.State` de la actualización del work item
2. Si el estado destino es `Closed`, bloquea la operación
3. El supervisor es la excepción — esto se gestiona a nivel de instrucciones del agente supervisor, no del hook

**Importante:** Este hook bloquea a TODOS los agentes incluyendo al supervisor. Para que el supervisor pueda cerrar, el hook debe verificar también quién es el agente que ejecuta. En MiniTask-Demo-v3 esto se gestiona por confianza y contexto del agente supervisor.

**Alternativa más sofisticada:** Leer una variable de entorno `CURRENT_AGENT` que cada agente establezca antes de actuar, y solo bloquear si `CURRENT_AGENT != 'supervisor'`.

---

## Hook 4: Verificar Resultado de git push (PostToolUse → Bash)

**Propósito:** Detectar fallos silenciosos de `git push` e inyectar un recordatorio al agente.

```json
{
  "matcher": "Bash",
  "hooks": [
    {
      "type": "command",
      "shell": "powershell",
      "command": "$d=$input|ConvertFrom-Json; $cmd=$d.tool_input.command; $out=$d.tool_response.output; if($cmd -match 'git.*push' -and ($out -match 'error|denied|rejected|could not read|fatal' -or [string]::IsNullOrWhiteSpace($out))){ @{systemMessage=\"ATENCION: git push pudo haber fallado o no produjo output. Verificar con repo_get_branch_by_name que el objectId del remote coincide con el commit local antes de continuar.\"}|ConvertTo-Json -Compress }",
      "statusMessage": "Verificando resultado del git push..."
    }
  ]
}
```

**Lógica:**
1. Verifica si el comando era un `git push`
2. Si el output contiene palabras de error o está vacío, inyecta un mensaje de alerta
3. El agente ve el mensaje y debe verificar que el push llegó al remote

---

## Hook 5: Registrar Work Items en Dashboard (PostToolUse → wit_create_work_item)

**Propósito:** Actualizar el dashboard visual cada vez que se crea un work item.

```json
{
  "matcher": "mcp__azure-devops__wit_create_work_item",
  "hooks": [
    {
      "type": "command",
      "shell": "powershell",
      "command": "try { $d=$input|ConvertFrom-Json; $resp=$d.tool_response; $wi=$resp|ConvertFrom-Json; ... & 'ruta/scripts/update-state.ps1' -Action workitem -WorkItemId $wi.id -WorkItemType $mappedType -WorkItemTitle $title -WorkItemState $state ... } catch {}",
      "statusMessage": "Dashboard: registrando nuevo work item..."
    }
  ]
}
```

**Patrón general:** Los hooks PostToolUse de registro llaman a un script externo que actualiza un archivo de estado (`state.json`). El dashboard lee ese archivo cada N segundos.

> ⚠️ Siempre envolver en `try {} catch {}` para que un fallo del dashboard no interrumpa el trabajo del agente.

---

## Hook 6: Recordatorio post-merge (PostToolUse → repo_update_pull_request)

**Propósito:** Al mergear un PR, inyectar un recordatorio para verificar que el pipeline se disparó.

```json
{
  "matcher": "mcp__azure-devops__repo_update_pull_request",
  "hooks": [
    {
      "type": "command",
      "shell": "powershell",
      "command": "$d=$input|ConvertFrom-Json; $status=$d.tool_input.status; if($status -eq 'completed'){ @{systemMessage=\"PR mergeado. ACCION REQUERIDA: Verificar en 30 segundos que el pipeline se disparo automaticamente en main. Si no arranca, ejecutar trigger manual.\"}|ConvertTo-Json -Compress }",
      "statusMessage": "Dashboard: actualizando PR + recordatorio pipeline..."
    }
  ]
}
```

---

## Hook 7: Resumen de Gates al Finalizar (Stop)

**Propósito:** Mostrar el estado de todos los gates al terminar cada sesión de agente.

```json
{
  "Stop": [
    {
      "hooks": [
        {
          "type": "command",
          "shell": "powershell",
          "command": "@{systemMessage=\"--- ESTADO DE GATES ---\nGATE 0: [criterios]\nGATE 1: [criterios]\n...\"}|ConvertTo-Json -Compress",
          "statusMessage": "Mostrando estado de gates..."
        }
      ]
    }
  ]
}
```

---

## settings.local.json — Permisos de Sesión

Este archivo permite operaciones específicas que no deben estar en el `settings.json` principal.

```json
{
  "permissions": {
    "allow": [
      "Bash(npm install:*)",
      "Bash(npm run:*)",
      "WebFetch(domain:tu-app.azurewebsites.net)",
      "mcp__azure-devops__repo_get_repo_by_name_or_id"
    ]
  }
}
```

> ⚠️ `settings.local.json` NO debe commitearse al repositorio. Agregar al `.gitignore`.

---

## Patrones Reutilizables

### Patrón: Bloqueo por estado destino

```powershell
$d=$input|ConvertFrom-Json
$newState=$d.tool_input.fields.'System.State'
if($newState -eq 'EstadoProhibido'){
    @{continue=$false; stopReason="Solo [ROL] puede hacer esta transición"}|ConvertTo-Json -Compress
    exit 1
}
```

### Patrón: Verificar archivo en repositorio remoto

```powershell
$branch=$d.tool_input.sourceRefName -replace 'refs/heads/',''
try {
    Invoke-RestMethod -Uri "https://api.github.com/repos/ORG/REPO/contents/RUTA?ref=$branch" `
        -Headers @{Authorization="Bearer $TOKEN"} -Method Get -ErrorAction Stop
    @{}|ConvertTo-Json -Compress  # pasa
} catch {
    @{continue=$false; stopReason="ARCHIVO no encontrado en '$branch'"}|ConvertTo-Json -Compress
    exit 1
}
```

### Patrón: Registro en estado compartido

```powershell
try {
    $d=$input|ConvertFrom-Json
    $resp=$d.tool_response|ConvertFrom-Json
    # ... extraer datos ...
    & 'scripts/update-state.ps1' -Param1 $valor1 -Param2 $valor2
} catch {}  # silencioso — el fallo del registro no interrumpe al agente
```

### Patrón: Inyectar recordatorio condicional

```powershell
$d=$input|ConvertFrom-Json
$resultado=$d.tool_response.output
if($resultado -match 'condicion'){
    @{systemMessage="RECORDATORIO: verificar X antes de continuar"}|ConvertTo-Json -Compress
}
```

---

## Checklist para configurar hooks en un proyecto nuevo

```
[ ] Proteger ramas principales (main, develop) contra commits/pushes directos
[ ] Verificar prerequisitos antes de crear PRs (ej: tests E2E existentes)
[ ] Proteger transiciones de estado críticas (ej: solo supervisor puede cerrar)
[ ] Detectar fallos silenciosos en operaciones críticas (git push)
[ ] Registrar operaciones en dashboard/log si existe
[ ] Inyectar recordatorios contextuales en pasos propensos a olvidos
[ ] Mostrar resumen de estado al finalizar la sesión (Stop hook)
[ ] Envolver hooks de registro en try/catch para no bloquear al agente
[ ] Verificar settings.local.json en .gitignore
```
