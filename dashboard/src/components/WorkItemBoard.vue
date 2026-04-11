<script setup lang="ts">
import { computed } from 'vue'
import type { WorkItem, WorkItemState } from '../types/state'
import WorkItemCard from './WorkItemCard.vue'

const props = defineProps<{ workItems: WorkItem[] }>()

const COLUMNS: { state: WorkItemState; label: string }[] = [
  { state: 'New',      label: 'New' },
  { state: 'Active',   label: 'Active' },
  { state: 'Resolved', label: 'Resolved' },
  { state: 'Closed',   label: 'Closed' },
]

const userStories = computed(() =>
  props.workItems.filter(wi => wi.type === 'UserStory')
)

function columnItems(state: WorkItemState) {
  return userStories.value.filter(wi => wi.state === state)
}

const COLUMN_COLORS: Record<WorkItemState, string> = {
  New:      '#4a5568',
  Active:   '#3b82f6',
  Resolved: '#f59e0b',
  Closed:   '#22c55e',
}
</script>

<template>
  <div class="board">
    <div
      v-for="col in COLUMNS"
      :key="col.state"
      class="column"
    >
      <div class="column-header">
        <span class="column-dot" :style="{ background: COLUMN_COLORS[col.state] }" />
        <span class="column-label">{{ col.label }}</span>
        <span class="column-count">{{ columnItems(col.state).length }}</span>
      </div>
      <div class="column-body">
        <WorkItemCard
          v-for="item in columnItems(col.state)"
          :key="item.id"
          :item="item"
        />
        <div v-if="columnItems(col.state).length === 0" class="column-empty">
          —
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.board {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 10px;
  height: 100%;
}

.column {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.column-header {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 0 4px 8px;
  border-bottom: 1px solid var(--border);
  margin-bottom: 8px;
}

.column-dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  flex-shrink: 0;
}

.column-label {
  font-size: 12px;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  color: var(--text-secondary);
  flex: 1;
}

.column-count {
  font-size: 11px;
  font-weight: 600;
  background: var(--border);
  color: var(--text-secondary);
  padding: 1px 6px;
  border-radius: 9999px;
}

.column-body {
  display: flex;
  flex-direction: column;
  gap: 6px;
  overflow-y: auto;
  flex: 1;
}

.column-empty {
  color: var(--text-muted);
  font-size: 20px;
  text-align: center;
  padding: 16px 0;
}
</style>
