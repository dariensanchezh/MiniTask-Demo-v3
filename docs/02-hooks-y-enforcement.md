# Hooks y Enforcement Automático — Referencia

Los hooks en `.claude/settings.json` convierten las reglas del equipo en restricciones técnicas aplicadas automáticamente. Sin hooks, las reglas son sugerencias. Con hooks, son bloqueos.

---

## Cómo Funciona un Hook

Un hook es un comando de shell que Claude Code ejecuta antes (`PreToolUse`) o después (`PostToolUse`) de que un agente use una herramienta. También existe `Stop` (al terminar el turno del agente).

### Anatomía de un hook en settings.json

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "NombreDeLaHerramienta",
        "hooks": [
          {
            "type": "command",
            "shell": "bash",
            "command": "script que valida y devuelve JSON a stdout",
            "statusMessage": "Texto visible al usuario mientras ejecuta..."
          }
        ]
      }
    ],
    "PostToolUse": [ ... ],
    "Stop": [ ... ]
  }
}
```

**`matcher`** acepta el nombre exacto de la herramienta (`Bash`, `Edit`, `mcp__github__create_pull_request`, etc.) o `"*"` para todas.

### Datos que recibe el hook por stdin

```json
{
  "tool_input":    { "...parámetros que el agente pasó a la herramienta..." },
  "tool_response": { "...resultado de la herramienta (solo en PostToolUse)..." }
}
```

### Cómo responde el hook por stdout

| Respuesta | Efecto |
|-----------|--------|
| `{"continue": false, "stopReason": "mensaje"}` | Bloquea la herramienta. El agente ve el mensaje. |
| `{}` o JSON vacío | La herramienta continúa sin cambios. |
| `{"systemMessage": "texto"}` | Inyecta un mensaje en el contexto del agente sin bloquear. |

---

## Los Tres Eventos de Hook

### PreToolUse — Validar antes de ejecutar

El hook corre **antes** de que la herramienta se ejecute. Si devuelve `continue: false`, la herramienta **no se ejecuta**. Usar para: bloquear operaciones prohibidas, verificar prerequisitos, validar parámetros.

### PostToolUse — Reaccionar después de ejecutar

El hook corre **después**. La herramienta ya ejecutó; el hook reacciona al resultado. Usar para: detectar fallos silenciosos, inyectar recordatorios contextuales, registrar eventos.

### Stop — Al finalizar el turno

Corre cuando el agente termina su turno. Usar para: mostrar resumen de estado, recordar próximos pasos obligatorios.

---

## Patrones de Hook Reutilizables

### Patrón 1: Bloquear operación en rama protegida

Impide que cualquier agente haga commit o push directo a ramas protegidas.

```json
{
  "matcher": "Bash",
  "hooks": [{
    "type": "command",
    "shell": "bash",
    "command": "INPUT=$(cat); CMD=$(echo $INPUT | python3 -c \"import sys,json; d=json.load(sys.stdin); print(d['tool_input'].get('command',''))\"); if echo \"$CMD\" | grep -qE 'git (commit|push)'; then BRANCH=$(git branch --show-current 2>/dev/null); if [ \"$BRANCH\" = \"main\" ] || [ \"$BRANCH\" = \"develop\" ]; then echo '{\"continue\":false,\"stopReason\":\"No commits/push directos a ramas protegidas. Usar feature/*\"}'; exit 1; fi; fi",
    "statusMessage": "Verificando rama — solo feature/* permitido..."
  }]
}
```

**Para adaptar:** Cambiar `main` y `develop` por los nombres de tus ramas protegidas.

**Versión PowerShell:**
```powershell
$d=$input|ConvertFrom-Json
$c=$d.tool_input.command
if($c -match 'git\s+commit|git\s+push'){
    $b=git branch --show-current 2>$null
    if($b -eq 'main' -or $b -eq 'develop'){
        @{continue=$false; stopReason="No commits/push directos a '$b'. Usar feature/*"}|ConvertTo-Json -Compress
        exit 1
    }
}
```

---

### Patrón 2: Verificar prerequisito antes de crear PR

Bloquea la creación de un PR si un archivo obligatorio no existe en la rama fuente. Ejemplo: verificar que los tests E2E existen.

**Para GitHub:**
```json
{
  "matcher": "mcp__github__create_pull_request",
  "hooks": [{
    "type": "command",
    "shell": "bash",
    "command": "INPUT=$(cat); BRANCH=$(echo $INPUT | python3 -c \"import sys,json; d=json.load(sys.stdin); print(d['tool_input'].get('head',''))\"); STATUS=$(curl -s -o /dev/null -w \"%{http_code}\" -H \"Authorization: Bearer $GITHUB_TOKEN\" \"https://api.github.com/repos/ORG/REPO/contents/RUTA/archivo.ts?ref=$BRANCH\"); if [ \"$STATUS\" != \"200\" ]; then echo '{\"continue\":false,\"stopReason\":\"BLOQUEADO: archivo.ts no encontrado en la rama. Crearlo antes de abrir el PR.\"}'; exit 1; fi",
    "statusMessage": "Verificando prerequisitos antes de crear el PR..."
  }]
}
```

**Para Azure DevOps:**
```powershell
$d=$input|ConvertFrom-Json
$branch=$d.tool_input.sourceRefName -replace 'refs/heads/',''
$PAT=[System.Environment]::GetEnvironmentVariable('AZURE_DEVOPS_EXT_PAT')
$b64=[Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes(':'+$PAT))
$headers=@{Authorization="Basic $b64"}
try {
    Invoke-RestMethod -Uri "https://dev.azure.com/ORG/PROYECTO/_apis/git/repositories/REPO_GUID/items?path=/ruta/archivo.ts&versionDescriptor.version=$branch&versionDescriptor.versionType=branch&api-version=7.0" -Headers $headers -ErrorAction Stop
    @{}|ConvertTo-Json -Compress
} catch {
    @{continue=$false; stopReason="BLOQUEADO: archivo.ts no encontrado en '$branch'. Crearlo antes de abrir el PR."}|ConvertTo-Json -Compress
    exit 1
}
```

**Para adaptar:** Cambiar `ORG`, `REPO`, `REPO_GUID`, `PROYECTO` y la ruta del archivo a verificar.

---

### Patrón 3: Proteger transición de estado en work items

Bloquea que agentes no autorizados hagan una transición específica. Ejemplo: solo el supervisor puede marcar `Closed`.

```powershell
$d=$input|ConvertFrom-Json
$newState=$d.tool_input.fields.'System.State'
if($newState -eq 'Closed'){
    @{continue=$false; stopReason="Solo el supervisor puede marcar Closed. Flujo: New → Active (dev-agent) → Resolved (code-review) → Closed (supervisor)."}|ConvertTo-Json -Compress
    exit 1
}
```

**Nota:** Este hook bloquea a todos los agentes incluyendo al supervisor. La forma de que el supervisor pueda cerrar es que el hook verifique una variable de entorno que indique el rol actual:

```powershell
$d=$input|ConvertFrom-Json
$newState=$d.tool_input.fields.'System.State'
$currentAgent=[System.Environment]::GetEnvironmentVariable('CURRENT_AGENT')
if($newState -eq 'Closed' -and $currentAgent -ne 'supervisor'){
    @{continue=$false; stopReason="Solo el supervisor puede marcar Closed."}|ConvertTo-Json -Compress
    exit 1
}
```

Cada agente establece `$env:CURRENT_AGENT = 'nombre-agente'` al inicio de su sesión.

---

### Patrón 4: Detectar fallos silenciosos de git push

`git push` puede fallar sin error visible si el Credential Manager no está configurado en contexto no interactivo.

```powershell
$d=$input|ConvertFrom-Json
$cmd=$d.tool_input.command
$out=$d.tool_response.output
if($cmd -match 'git.*push' -and ($out -match 'error|denied|rejected|fatal' -or [string]::IsNullOrWhiteSpace($out))){
    @{systemMessage="ATENCION: git push puede haber fallado. Verificar que el objectId del remote coincide con el commit local antes de continuar."}|ConvertTo-Json -Compress
}
```

**Versión bash:**
```bash
INPUT=$(cat)
CMD=$(echo $INPUT | python3 -c "import sys,json; print(json.load(sys.stdin)['tool_input'].get('command',''))")
OUT=$(echo $INPUT | python3 -c "import sys,json; print(json.load(sys.stdin).get('tool_response',{}).get('output',''))")
if echo "$CMD" | grep -q "git.*push"; then
    if echo "$OUT" | grep -qiE "error|denied|rejected|fatal" || [ -z "$OUT" ]; then
        echo '{"systemMessage":"ATENCION: git push puede haber fallado. Verificar en el remote antes de continuar."}'
    fi
fi
```

---

### Patrón 5: Inyectar recordatorio contextual post-acción

Después de una acción específica, recordar al agente un siguiente paso obligatorio que se olvida frecuentemente.

```powershell
$d=$input|ConvertFrom-Json
$status=$d.tool_input.status
if($status -eq 'completed'){
    @{systemMessage="PR mergeado. Verificar en 30s que el pipeline se disparó automáticamente. Si no arrancó, lanzarlo manualmente."}|ConvertTo-Json -Compress
}
```

---

### Patrón 6: Resumen de estado al finalizar el turno (Stop)

```json
{
  "Stop": [{
    "hooks": [{
      "type": "command",
      "shell": "bash",
      "command": "echo '{\"systemMessage\":\"--- CHECKLIST DE CIERRE ---\\nGATE 2: PR mergeado + tests verdes\\nGATE 3: pipeline en main verde + health 200\\nGATE FINAL: QA passed + sprint cerrado\"}'",
      "statusMessage": "Mostrando checklist de cierre..."
    }]
  }]
}
```

---

## settings.local.json — Permisos de Sesión

Para permitir operaciones específicas sin modificar el `settings.json` principal (que está commiteado):

```json
{
  "permissions": {
    "allow": [
      "Bash(npm install:*)",
      "Bash(npm run:*)",
      "Bash(dotnet test:*)",
      "WebFetch(domain:tu-app.ejemplo.com)",
      "mcp__github__get_pull_request"
    ]
  }
}
```

> ⚠️ `settings.local.json` contiene permisos específicos de la máquina del desarrollador. **Agregar al `.gitignore`** — no commitear.

---

## Checklist para Configurar Hooks en un Proyecto Nuevo

```
[ ] Proteger ramas principales contra commits/pushes directos
[ ] Verificar prerequisitos obligatorios antes de crear PRs
[ ] Proteger transiciones de estado críticas (ej: solo supervisor puede cerrar)
[ ] Detectar fallos silenciosos en operaciones críticas (git push, llamadas HTTP)
[ ] Inyectar recordatorios en pasos donde los agentes se olvidan del siguiente paso
[ ] Mostrar checklist de cierre en el hook Stop
[ ] Usar try/catch en hooks de efecto secundario para que no bloqueen al agente
[ ] Verificar que settings.local.json está en .gitignore
[ ] Probar cada hook manualmente antes de confiar en él
```

---

## Buenas Prácticas

**Ser quirúrgico:** Cada hook debe bloquear solo la operación específica prohibida. Un hook que bloquea categorías enteras de herramientas rompe el flujo de trabajo.

**Mensajes accionables:** El `stopReason` debe decirle al agente exactamente qué hacer para resolver el bloqueo, no solo qué salió mal.

**Fallar silenciosamente en efectos secundarios:** Los hooks que hacen logging o notificaciones deben envolver su lógica en `try/catch`. Un fallo de registro no debe interrumpir el trabajo del agente.

**No confiar solo en instrucciones:** Si una regla es crítica (ej: no cerrar US sin QA), implementarla como hook. Los agentes pueden olvidar instrucciones; los hooks no.

**Verificar post-push siempre:** El Git Credential Manager falla silenciosamente en contexto no interactivo. El hook de PostToolUse en Bash detecta este caso y alerta al agente para que verifique el remote.
