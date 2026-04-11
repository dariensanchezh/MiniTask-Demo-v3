# Reglas de Frontend — Vue 3 + Vite + TypeScript

## Componentes

- **SIEMPRE** usar `<script setup lang="ts">` (Composition API — no Options API)
- Sin `any` sin justificación explícita en TypeScript
- Sin `console.log` ni código de debug en ningún componente
- Estados de carga / error / vacío manejados en todos los componentes que hacen fetch

## Llamadas a la API

- Manejo de errores con `try/catch` en **todas** las llamadas a la API
- Validación frontend **antes** de llamar a la API (no delegar solo al backend)
- Mostrar mensaje de error visible al usuario si la llamada falla

## Filtros y estado reactivo

- Los filtros de UI usan `computed` reactivo sobre `store.tasks` — **no re-fetch** al cambiar filtros
- El store (Pinia) centraliza toda la lógica de estado y llamadas HTTP
- Patrón correcto para filtros combinados:
  ```ts
  const filtered = computed(() =>
    store.tasks
      .filter(t => !filterStatus.value || t.status === filterStatus.value)
      .filter(t => !filterText.value || t.title.toLowerCase().includes(filterText.value.toLowerCase()))
  )
  ```

## CSS y clases semánticas requeridas

Los tests E2E dependen de estas clases — **no renombrar sin actualizar `smoke.spec.ts`**:

| Elemento | Clase CSS requerida |
|----------|-------------------|
| Tarjeta de tarea | `.task-card` |
| Tarea con estado Done | `.task-card.task-done` (opacidad reducida) |
| Badge Pending | `.badge-pending` |
| Badge InProgress | `.badge-inprogress` |
| Badge Done | `.badge-done` |
| Selector de estado | `select.status-select` |
| Selector de filtro | `.filter-select` |
| Input de búsqueda | `input.filter-input` |
| Mensaje de error validación | `.error-msg` |
| Input título nuevo | `input#title` |

## Mensajes de texto requeridos (literales exactos)

Los tests E2E buscan estos textos exactos — **no modificar sin actualizar `smoke.spec.ts`**:

- Lista vacía: `"No hay tareas registradas aún"`
- Sin resultados de filtro: `"No hay tareas que coincidan con los filtros."`
- Botón crear: `"Crear tarea"`
- Botón eliminar: `"Eliminar"`
