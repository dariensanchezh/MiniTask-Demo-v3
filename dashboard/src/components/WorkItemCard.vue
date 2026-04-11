<script setup lang="ts">
import type { WorkItem } from '../types/state'
import StatusBadge from './StatusBadge.vue'

defineProps<{ item: WorkItem }>()

const TYPE_ICONS: Record<string, string> = {
  Epic: '⬡',
  Feature: '◈',
  UserStory: '◻',
}

const AGENT_COLORS: Record<string, string> = {
  'po-analista': '#22c55e',
  'dev-agent': '#3b82f6',
  'code-review': '#f97316',
  'qa-tester': '#a855f7',
  'supervisor': '#64748b',
}
</script>

<template>
  <div :class="['wi-card', `wi--${item.state.toLowerCase()}`]">
    <div class="wi-header">
      <span class="wi-type-icon" :title="item.type">{{ TYPE_ICONS[item.type] ?? '◻' }}</span>
      <span class="wi-id">#{{ item.id }}</span>
      <StatusBadge :variant="item.state" />
    </div>
    <div class="wi-title">{{ item.title }}</div>
    <div class="wi-footer">
      <span v-if="item.storyPoints" class="wi-sp">{{ item.storyPoints }} SP</span>
      <span
        v-if="item.assignedAgent"
        class="wi-agent"
        :style="{ color: AGENT_COLORS[item.assignedAgent] ?? '#64748b' }"
      >{{ item.assignedAgent }}</span>
    </div>
  </div>
</template>

<style scoped>
.wi-card {
  background: var(--bg-card);
  border: 1px solid var(--border);
  border-radius: 8px;
  padding: 10px 12px;
  transition: border-color 0.15s ease;
}

.wi-card:hover { border-color: var(--border-light); }

.wi--active   { border-left: 3px solid #3b82f6; }
.wi--resolved { border-left: 3px solid #f59e0b; }
.wi--closed   { border-left: 3px solid #22c55e; opacity: 0.75; }
.wi--new      { border-left: 3px solid #4a5568; }

.wi-header {
  display: flex;
  align-items: center;
  gap: 6px;
  margin-bottom: 6px;
}

.wi-type-icon {
  font-size: 14px;
  color: var(--text-muted);
}

.wi-id {
  font-family: var(--font-mono);
  font-size: 11px;
  color: var(--text-muted);
  flex: 1;
}

.wi-title {
  font-size: 12px;
  font-weight: 500;
  color: var(--text-primary);
  line-height: 1.4;
  margin-bottom: 8px;
}

.wi-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
}

.wi-sp {
  font-size: 11px;
  font-weight: 600;
  background: #1e293b;
  color: #94a3b8;
  padding: 1px 6px;
  border-radius: 4px;
}

.wi-agent {
  font-size: 10px;
  font-weight: 500;
  font-family: var(--font-mono);
}
</style>
