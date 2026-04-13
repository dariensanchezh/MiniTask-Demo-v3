using Microsoft.EntityFrameworkCore;
using MiniTask.API.Data;
using MiniTask.API.Models;

var builder = WebApplication.CreateBuilder(args);

var isTesting = builder.Environment.EnvironmentName == "Testing";
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (isTesting)
        options.UseInMemoryDatabase("TestDb_Default");
    else
        options.UseSqlite("Data Source=minitask.db");
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Initialize database only outside Testing environment
if (app.Environment.EnvironmentName != "Testing")
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();

// --- Health endpoint (US-01) ---
app.MapGet("/health", () => Results.Ok(new { status = "ok", version = "1.0" }));

// --- API endpoints (US-02 to US-06) ---

// US-03: List tasks
app.MapGet("/api/tasks", async (AppDbContext db) =>
{
    var tasks = await db.Tasks.ToListAsync();
    return Results.Ok(tasks);
});

// US-04: Get task by id
app.MapGet("/api/tasks/{id:int}", async (int id, AppDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id);
    return task is null ? Results.NotFound() : Results.Ok(task);
});

// US-02: Create task
app.MapPost("/api/tasks", async (TaskItem input, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Title))
        return Results.BadRequest(new { error = "El campo 'title' es obligatorio." });

    var task = new TaskItem
    {
        Title = input.Title,
        Description = input.Description,
        Status = "Pending"
    };

    db.Tasks.Add(task);
    await db.SaveChangesAsync();

    return Results.Created($"/api/tasks/{task.Id}", task);
});

// US-05: Update task status
app.MapMethods("/api/tasks/{id:int}", new[] { "PATCH" }, async (int id, TaskStatusUpdate update, AppDbContext db) =>
{
    var validStatuses = new[] { "Pending", "InProgress", "Done" };

    if (!validStatuses.Contains(update.Status))
        return Results.BadRequest(new { error = $"Estado invalido. Valores validos: {string.Join(", ", validStatuses)}" });

    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();

    task.Status = update.Status;
    await db.SaveChangesAsync();

    return Results.Ok(task);
});

// US-06: Delete task
app.MapDelete("/api/tasks/{id:int}", async (int id, AppDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();

    db.Tasks.Remove(task);
    await db.SaveChangesAsync();

    return Results.NoContent();
});

// --- Static files fallback (SPA) ---
app.MapFallback(async (HttpContext context) =>
{
    var path = context.Request.Path.Value ?? "/";

    // Block API routes, health, swagger
    if (path.StartsWith("/api/") || path == "/health" || path.StartsWith("/swagger"))
    {
        context.Response.StatusCode = 404;
        return;
    }

    var wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot");

    // Try to serve exact file
    var filePath = Path.Combine(wwwroot, path.TrimStart('/'));
    if (File.Exists(filePath))
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var mimeType = ext switch
        {
            ".js" => "application/javascript",
            ".css" => "text/css",
            ".html" => "text/html",
            ".json" => "application/json",
            ".png" => "image/png",
            ".svg" => "image/svg+xml",
            ".ico" => "image/x-icon",
            _ => "application/octet-stream"
        };
        context.Response.ContentType = mimeType;
        await context.Response.SendFileAsync(filePath);
        return;
    }

    // Fallback to index.html for SPA routing
    var indexPath = Path.Combine(wwwroot, "index.html");
    if (File.Exists(indexPath))
    {
        context.Response.ContentType = "text/html";
        await context.Response.SendFileAsync(indexPath);
        return;
    }

    context.Response.StatusCode = 404;
});

app.Run();

record TaskStatusUpdate(string Status);

public partial class Program { }
