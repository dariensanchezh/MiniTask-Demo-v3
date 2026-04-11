<script setup lang="ts">
import type { Sprint } from '../types/state'

const props = defineProps<{
  sprints: Sprint[]
  selected: 1 | 2 | 3
}>()

const emit = defineEmits<{
  (e: 'select', n: 1 | 2 | 3): void
}>()

function gatePassedCount(sprint: Sprint): number {
  return Object.values(sprint.gates).filter(g => g.status === 'passed').length
}
</script>

<template>
  <div class="sprint-selector">
    <button
      v-for="sprint in sprints"
      :key="sprint.number"
      :class="['sprint-tab', { active: sprint.number === selected }]"
      @click="emit('select', sprint.number as 1 | 2 | 3)"
    >
      <span class="tab-name">{{ sprint.name }}</span>
      <span class="tab-meta">{{ gatePassedCount(sprint) }}/5 gates · {{ sprint.totalStoryPoints }} SP</span>
    </button>
  </div>
</template>

<style scoped>
.sprint-selector {
  display: flex;
  gap: 4px;
}

.sprint-tab {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  padding: 8px 16px;
  border: 1px solid var(--border);
  border-radius: 8px;
  background: var(--bg-card);
  color: var(--text-secondary);
  cursor: pointer;
  transition: all 0.15s ease;
  min-width: 180px;
}

.sprint-tab:hover {
  border-color: var(--border-light);
  background: var(--bg-card-hover);
  color: var(--text-primary);
}

.sprint-tab.active {
  border-color: #3b82f6;
  background: #1e3a5f;
  color: #e2e8f0;
}

.tab-name {
  font-weight: 600;
  font-size: 13px;
}

.tab-meta {
  font-size: 11px;
  color: var(--text-muted);
  margin-top: 2px;
}

.sprint-tab.active .tab-meta {
  color: #93c5fd;
}
</style>
