using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniTask.API.Data;
using MiniTask.API.Models;
using Xunit;

namespace MiniTask.UnitTests;

// Tests de un solo request: Guid DENTRO del lambda
// Program.cs ya usa InMemory en Testing; solo necesitamos dbName unico por test
public class TaskApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public TaskApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient()
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(opt =>
                    opt.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));
            });
        }).CreateClient();
    }

    // US-01: GET /health
    [Fact]
    public async Task Health_Returns200WithStatusOk()
    {
        var client = CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.Equal("1.0", body.Version);
    }

    // US-02: POST /api/tasks con title → 201
    [Fact]
    public async Task CreateTask_WithTitle_Returns201()
    {
        var client = CreateClient();
        var payload = new { title = "Mi tarea", description = "Descripcion de prueba" };
        var response = await client.PostAsJsonAsync("/api/tasks", payload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(task);
        Assert.True(task.Id > 0);
        Assert.Equal("Mi tarea", task.Title);
        Assert.Equal("Descripcion de prueba", task.Description);
        Assert.Equal("Pending", task.Status);
    }

    // US-02: POST /api/tasks sin title → 400
    [Fact]
    public async Task CreateTask_WithoutTitle_Returns400()
    {
        var client = CreateClient();
        var payload = new { title = "", description = "Sin titulo" };
        var response = await client.PostAsJsonAsync("/api/tasks", payload);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // US-03: GET /api/tasks lista vacia → 200 + []
    [Fact]
    public async Task GetTasks_EmptyDb_Returns200EmptyArray()
    {
        var client = CreateClient();
        var response = await client.GetAsync("/api/tasks");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tasks = await response.Content.ReadFromJsonAsync<TaskItem[]>();
        Assert.NotNull(tasks);
        Assert.Empty(tasks);
    }

    // US-04: GET /api/tasks/99999 → 404
    [Fact]
    public async Task GetTask_NonExistent_Returns404()
    {
        var client = CreateClient();
        var response = await client.GetAsync("/api/tasks/99999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // US-06: DELETE /api/tasks/99999 → 404
    [Fact]
    public async Task DeleteTask_NonExistent_Returns404()
    {
        var client = CreateClient();
        var response = await client.DeleteAsync("/api/tasks/99999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // US-05: PATCH con status invalido → 400
    [Fact]
    public async Task PatchTask_InvalidStatus_Returns400()
    {
        var client = CreateClient();
        var payload = new { status = "Invalido" };
        var request = new HttpRequestMessage(new HttpMethod("PATCH"), "/api/tasks/1")
        {
            Content = JsonContent.Create(payload)
        };
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private record HealthResponse(string Status, string Version);
}

// Tests multi-request: Guid FUERA del lambda
public class TaskApiMultiRequestTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TaskApiMultiRequestTests(WebApplicationFactory<Program> factory)
    {
        var dbName = "MultiTestDb_" + Guid.NewGuid();
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(opt =>
                    opt.UseInMemoryDatabase(dbName));
            });
        }).CreateClient();
    }

    // US-03: GET /api/tasks con tareas existentes
    [Fact]
    public async Task GetTasks_WithExistingTasks_ReturnsAll()
    {
        var payload = new { title = "Tarea lista", description = "Para listar" };
        var postResponse = await _client.PostAsJsonAsync("/api/tasks", payload);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        var getResponse = await _client.GetAsync("/api/tasks");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var tasks = await getResponse.Content.ReadFromJsonAsync<TaskItem[]>();
        Assert.NotNull(tasks);
        Assert.NotEmpty(tasks);
    }

    // US-04: GET /api/tasks/{id} existente → 200 con campos completos
    [Fact]
    public async Task GetTask_ExistingId_Returns200WithAllFields()
    {
        var payload = new { title = "Tarea detalle", description = "Ver detalle" };
        var postResponse = await _client.PostAsJsonAsync("/api/tasks", payload);
        var created = await postResponse.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(created);

        var getResponse = await _client.GetAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var task = await getResponse.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(task);
        Assert.Equal(created.Id, task.Id);
        Assert.Equal("Tarea detalle", task.Title);
        Assert.Equal("Ver detalle", task.Description);
        Assert.Equal("Pending", task.Status);
    }

    // US-05: PATCH status valido → 200
    [Fact]
    public async Task PatchTask_ValidStatus_Returns200Updated()
    {
        var payload = new { title = "Tarea a actualizar" };
        var postResponse = await _client.PostAsJsonAsync("/api/tasks", payload);
        var created = await postResponse.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(created);

        var patchPayload = new { status = "InProgress" };
        var request = new HttpRequestMessage(new HttpMethod("PATCH"), $"/api/tasks/{created.Id}")
        {
            Content = JsonContent.Create(patchPayload)
        };
        var patchResponse = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

        var updated = await patchResponse.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(updated);
        Assert.Equal("InProgress", updated.Status);
    }

    // US-06: DELETE existente → 204
    [Fact]
    public async Task DeleteTask_ExistingId_Returns204()
    {
        var payload = new { title = "Tarea a eliminar" };
        var postResponse = await _client.PostAsJsonAsync("/api/tasks", payload);
        var created = await postResponse.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(created);

        var deleteResponse = await _client.DeleteAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}
