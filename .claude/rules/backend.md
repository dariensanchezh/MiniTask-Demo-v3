# Reglas de Backend — .NET 9 Minimal API

## Servir SPA + assets estáticos

- **NUNCA** usar `UseStaticFiles` con `PhysicalFileProvider` custom en Azure App Service Linux (siempre llama `next()` sin servir el archivo)
- **NUNCA** usar `builder.WebHost.UseWebRoot()` — incompatible con `WebApplicationFactory` (lanza `NotSupportedException`)
- **SIEMPRE** usar el patrón `MapFallback` con `File.Exists()` + `SendFileAsync` + switch de MIME types
- `MapFallback` debe bloquear explícitamente rutas `/api/*`, `/health`, `/swagger`, `/debug-paths` devolviendo 404

## Filtros en GET /api/tasks

- **SIEMPRE** hacer `ToListAsync()` primero, luego filtrar sobre la lista en memoria
- **NUNCA** usar `AsQueryable().Where(t => t.Title.Contains(title))` — EF Core InMemory no evalúa `Contains` correctamente sobre `IQueryable` con variable capturada
- Patrón correcto:
  ```csharp
  IEnumerable<TaskItem> tasks = await db.Tasks.ToListAsync();
  if (!string.IsNullOrWhiteSpace(title))
      tasks = tasks.Where(t => t.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
  ```

## Seguridad y configuración

- Sin `AllowAnyOrigin` en producción sin justificación documentada
- Sin secrets hardcodeados en `Program.cs` ni en ningún archivo del repo
- Inicialización de BD (`EnsureCreated`) solo en entornos no-Testing
- Sin regresiones en endpoints existentes al añadir nuevos

## Modelo de datos canónico — TaskItem

`TaskItem` tiene exactamente **4 campos**. No agregar campos sin una US que lo justifique:

```csharp
public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Pending";
}
```

Estados válidos de `Status`: `"Pending"` | `"InProgress"` | `"Done"`

> ⚠️ No existe `CreatedAt` ni ningún otro campo adicional. El code-review NO debe exigir campos que no estén en las US ni en CLAUDE.md.

## Diagnóstico de problemas de archivos estáticos

Al primer síntoma de assets no cargando (JS/CSS sirviéndose como `text/html`), añadir endpoint temporal `/debug-paths` que devuelva `WebRootPath`, `BaseDirectory`, `GetCurrentDirectory()` y lista de archivos en wwwroot. Permite diagnosticar en 1 deploy en vez de 5+.
