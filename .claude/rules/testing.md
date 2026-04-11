# Reglas de Testing — E2E Playwright + Unit Tests xUnit

## E2E Playwright — fixture según tipo de US

La elección de fixture es obligatoria según el tipo de User Story:

| Tipo de US | Fixture correcto | Fixture incorrecto |
|-----------|-----------------|-------------------|
| US de API (backend) | `request.newContext()` | `{ page }` |
| US de Frontend (UI) | `{ page }` con `page.goto()` + `page.locator()` | `request.newContext()` |

> ⚠️ Usar `request.newContext()` para US de Frontend NO valida la interfaz visual — prueba la API, no la UI.

## E2E Playwright — reglas generales

- Existe un TC por cada criterio de aceptación de cada US del sprint (happy path + error path)
- Cada test tiene comentario indicando a qué US y criterio pertenece
- `afterAll` limpia todos los recursos creados en producción durante los tests
- Tests son independientes entre sí (no dependen del orden de ejecución)
- `smoke.spec.ts` cubre **TODAS** las US del sprint, no solo un subconjunto
- Usar `createdTaskIds: number[]` para trackear IDs y limpiarlos en `afterAll`

## E2E Playwright — playwright.config.ts obligatorio

```typescript
export default defineConfig({
  testDir: './specs',
  timeout: 30000,
  retries: 1,
  reporter: [
    ['list'],
    ['json', { outputFile: 'playwright-results.json' }],
    ['junit', { outputFile: 'playwright-junit.xml' }]  // ← obligatorio para PublishTestResults
  ],
  outputDir: 'test-results',   // ← directorio de screenshots
  use: {
    baseURL: 'https://app-minitask-v3.azurewebsites.net',
    screenshot: 'on',           // ← captura en cada test (pase o falle) — evidencia UAT
    extraHTTPHeaders: {
      'Accept': 'application/json',
      'Content-Type': 'application/json',
    },
  },
});
```

## Unit Tests xUnit — patrón Guid (crítico)

**Problema:** `Guid.NewGuid()` dentro del lambda crea una BD nueva por cada request HTTP.

| Escenario | Patrón | Por qué |
|-----------|--------|---------|
| Test de 1 solo request | `Guid.NewGuid()` **dentro** del lambda | Correcto — aislamiento entre tests |
| Test multi-request (POST + GET en secuencia) | `Guid.NewGuid()` **fuera** del lambda, en clase separada | Mismo nombre de BD en todos los requests del test |

```csharp
// ✅ Tests de un request: Guid DENTRO del lambda
public class TaskApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    public TaskApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddDbContext<AppDbContext>(opt =>
                    opt.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()))
        )).CreateClient();
    }
}

// ✅ Tests multi-request: Guid FUERA del lambda, clase separada
public class TaskFilterApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    public TaskFilterApiTests(WebApplicationFactory<Program> factory)
    {
        var dbName = "FilterTestDb_" + Guid.NewGuid();  // ← capturado una vez
        _client = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddDbContext<AppDbContext>(opt =>
                    opt.UseInMemoryDatabase(dbName)))
        ).CreateClient();
    }
}
```

> **Diagnóstico rápido:** Si un test de filtro devuelve siempre vacío aunque el POST devuelve 201, es el problema del Guid dentro del lambda.

## Unit Tests xUnit — reglas generales

- Todos los tests pasan en verde localmente antes de abrir el PR
- Usar `builder.UseEnvironment("Testing")` para desactivar la inicialización de BD en tests
- No mezclar tests de un request con tests multi-request en la misma clase
