# Reglas de Pipeline — Azure Pipelines (azure-pipelines.yml)

## Estructura obligatoria: 4 stages en orden

```
BuildFrontend → BuildAndTest → Deploy → E2ETests
```

- `BuildAndTest` depende de `BuildFrontend`
- `Deploy` depende de `BuildAndTest`, solo corre en `main`
- `E2ETests` depende de `Deploy`, solo corre en `main`

## Stage BuildFrontend — paso crítico de copia

El step de build Vue **DEBE** copiar el output a `wwwroot` antes de publicar el artefacto:

```yaml
- script: |
    cd frontend
    npm install
    npm run build
    mkdir -p ../src/MiniTask.API/wwwroot
    cp -r dist/. ../src/MiniTask.API/wwwroot/
  displayName: 'Build Vue frontend and copy to wwwroot'
```

> ⚠️ `npm run build` genera en `frontend/dist`. Si no se copia a `wwwroot`, el `PublishPipelineArtifact` falla con "Path does not exist".

## Stage E2ETests — warm-up obligatorio

El warm-up step debe ir **ANTES** de instalar Playwright:

```yaml
- script: |
    echo "Waiting for app to be ready after deploy..."
    for i in $(seq 1 12); do
      STATUS=$(curl -s -o /dev/null -w "%{http_code}" https://app-minitask-v3.azurewebsites.net/health)
      if [ "$STATUS" = "200" ]; then
        echo "App ready after $i attempt(s)"
        break
      fi
      echo "Attempt $i: HTTP $STATUS - retrying in 10s..."
      sleep 10
    done
  displayName: 'Wait for app warm-up'
```

> ⚠️ Sin warm-up, los primeros tests E2E fallan intermitentemente porque Azure App Service reinicia tras recibir el ZIP Deploy.

## Stage E2ETests — screenshots y resultados

```yaml
- task: PublishTestResults@2
  condition: always()
  inputs:
    testResultsFormat: 'JUnit'
    testResultsFiles: 'tests/MiniTask.E2ETests/playwright-junit.xml'
    testRunTitle: 'Playwright E2E - $(Build.BuildNumber)'

- task: PublishPipelineArtifact@1
  condition: always()        # ← siempre publicar, incluso si tests fallan
  inputs:
    targetPath: 'tests/MiniTask.E2ETests/test-results'
    artifact: 'playwright-screenshots'
    publishLocation: 'pipeline'
  displayName: 'Publish Playwright screenshots'
```

## Versiones fijas

```yaml
variables:
  dotnetVersion: '9.0.x'
  nodeVersion: '20.x'
```

## Checklist pre-merge para pipeline

- [ ] 4 stages presentes y en el orden correcto
- [ ] `BuildFrontend` incluye `mkdir -p` + `cp -r dist/.` antes de `PublishPipelineArtifact`
- [ ] `E2ETests` tiene warm-up step antes de `npm install`
- [ ] Screenshots publicados con `condition: always()`
- [ ] Reporter JUnit configurado (`playwright-junit.xml`)
- [ ] Versiones de Node y .NET especificadas con valores exactos
- [ ] `Deploy` y `E2ETests` tienen `condition` que verifica rama `main`

## IDs operativos del pipeline

| Recurso | ID |
|---------|-----|
| Pipeline definition | *(obtener tras primer run con `pipelines_get_build_definitions`)* |
| Agent queue | *(obtener con `pipelines_get_builds`)* |

## Trigger manual del pipeline

Si el pipeline no arranca en 30 segundos tras un merge a `main`:

```bash
# Reemplazar PIPELINE_ID y QUEUE_ID con los IDs reales del proyecto
curl -X POST "https://dev.azure.com/QUISIT/MiniTask-Demo-v3/_apis/build/builds?api-version=7.0" \
  -H "Authorization: Basic $(echo -n ':$PAT' | base64 -w 0)" \
  -H "Content-Type: application/json" \
  -d '{"definition":{"id":PIPELINE_ID},"sourceBranch":"refs/heads/main","queue":{"id":QUEUE_ID}}'
```
