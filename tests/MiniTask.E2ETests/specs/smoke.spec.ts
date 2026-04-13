import { test, expect, APIRequestContext } from '@playwright/test';

// Sprint 1 - API REST E2E Tests
// Covers: US-01 to US-06

let apiContext: APIRequestContext;
const createdTaskIds: number[] = [];

test.beforeAll(async ({ playwright }) => {
  apiContext = await playwright.request.newContext({
    baseURL: 'https://app-minitask-v3.azurewebsites.net',
    extraHTTPHeaders: {
      'Accept': 'application/json',
      'Content-Type': 'application/json',
    },
  });
});

test.afterAll(async () => {
  // Cleanup: delete all tasks created during tests
  for (const id of createdTaskIds) {
    await apiContext.delete(`/api/tasks/${id}`).catch(() => {
      // Ignore errors during cleanup
    });
  }
  await apiContext.dispose();
});

// TC-01: US-01 - Health endpoint
test('TC-01: GET /health returns 200 with status ok and version 1.0', async () => {
  const response = await apiContext.get('/health');
  expect(response.status()).toBe(200);

  const body = await response.json();
  expect(body.status).toBe('ok');
  expect(body.version).toBe('1.0');
});

// TC-02: US-02 - Create task with title and description
test('TC-02: POST /api/tasks with title and description returns 201 with Pending status', async () => {
  const response = await apiContext.post('/api/tasks', {
    data: { title: 'E2E Task Sprint1', description: 'Descripcion E2E' },
  });
  expect(response.status()).toBe(201);

  const body = await response.json();
  expect(body.id).toBeGreaterThan(0);
  expect(body.title).toBe('E2E Task Sprint1');
  expect(body.description).toBe('Descripcion E2E');
  expect(body.status).toBe('Pending');

  createdTaskIds.push(body.id);
});

// TC-03: US-02 - Create task without title returns 400
test('TC-03: POST /api/tasks without title returns 400', async () => {
  const response = await apiContext.post('/api/tasks', {
    data: { title: '', description: 'Sin titulo' },
  });
  expect(response.status()).toBe(400);
});

// TC-04: US-03 - List all tasks returns 200 array
test('TC-04: GET /api/tasks returns 200 with array', async () => {
  const response = await apiContext.get('/api/tasks');
  expect(response.status()).toBe(200);

  const body = await response.json();
  expect(Array.isArray(body)).toBe(true);
});

// TC-05: US-04 - Get existing task returns 200 with all fields
test('TC-05: GET /api/tasks/{id} existing returns 200 with all fields', async () => {
  // Create a task first
  const createResponse = await apiContext.post('/api/tasks', {
    data: { title: 'Task for detail test', description: 'Detail description' },
  });
  expect(createResponse.status()).toBe(201);
  const created = await createResponse.json();
  createdTaskIds.push(created.id);

  // Get by id
  const response = await apiContext.get(`/api/tasks/${created.id}`);
  expect(response.status()).toBe(200);

  const body = await response.json();
  expect(body.id).toBe(created.id);
  expect(body.title).toBe('Task for detail test');
  expect(body.description).toBe('Detail description');
  expect(body.status).toBe('Pending');
});

// TC-06: US-04 - Get non-existent task returns 404
test('TC-06: GET /api/tasks/99999 returns 404', async () => {
  const response = await apiContext.get('/api/tasks/99999');
  expect(response.status()).toBe(404);
});

// TC-07: US-05 - PATCH with valid status returns 200 updated
test('TC-07: PATCH /api/tasks/{id} with valid status returns 200 with updated status', async () => {
  // Create task
  const createResponse = await apiContext.post('/api/tasks', {
    data: { title: 'Task to patch' },
  });
  expect(createResponse.status()).toBe(201);
  const created = await createResponse.json();
  createdTaskIds.push(created.id);

  // Patch status
  const patchResponse = await apiContext.patch(`/api/tasks/${created.id}`, {
    data: { status: 'InProgress' },
  });
  expect(patchResponse.status()).toBe(200);

  const updated = await patchResponse.json();
  expect(updated.status).toBe('InProgress');
});

// TC-08: US-05 - PATCH with invalid status returns 400
test('TC-08: PATCH /api/tasks/{id} with invalid status returns 400', async () => {
  // Create task
  const createResponse = await apiContext.post('/api/tasks', {
    data: { title: 'Task for invalid patch' },
  });
  expect(createResponse.status()).toBe(201);
  const created = await createResponse.json();
  createdTaskIds.push(created.id);

  // Patch with invalid status
  const patchResponse = await apiContext.patch(`/api/tasks/${created.id}`, {
    data: { status: 'EstadoInvalido' },
  });
  expect(patchResponse.status()).toBe(400);
});

// TC-09: US-06 - DELETE existing task returns 204
test('TC-09: DELETE /api/tasks/{id} existing returns 204', async () => {
  // Create task
  const createResponse = await apiContext.post('/api/tasks', {
    data: { title: 'Task to delete' },
  });
  expect(createResponse.status()).toBe(201);
  const created = await createResponse.json();
  // Don't add to createdTaskIds since we're deleting it here

  const deleteResponse = await apiContext.delete(`/api/tasks/${created.id}`);
  expect(deleteResponse.status()).toBe(204);
});

// TC-10: US-06 - DELETE non-existent task returns 404
test('TC-10: DELETE /api/tasks/99999 returns 404', async () => {
  const response = await apiContext.delete('/api/tasks/99999');
  expect(response.status()).toBe(404);
});
