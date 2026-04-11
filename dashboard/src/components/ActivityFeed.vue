<script setup lang="ts">
import type { ActivityEvent, AgentId } from '../types/state'

defineProps<{ events: ActivityEvent[] }>()

const AGENT_COLORS: Record<AgentId, string> = {
  'po-analista': '#22c55e',
  'dev-agent':   '#3b82f6',
  'code-review': '#f97316',
  'qa-tester':   '#a855f7',
  'supervisor':  '#64748b',
}

const CATEGORY_ICONS: Record<string, string> = {
  workitem:    '📋',
  pullrequest: '🔀',
  pipeline:    '⚙️',
  gate:        '🚦',
  qa:          '🧪',
  system:      '🔧',
}

function formatTimestamp(iso: string): string {
  const d = new Date(iso)
  return d.toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}
</script>

<template>
  <div class="feed">
    <div v-if="events.length === 0" class="feed-empty">
      Sin actividad aún — los agentes actualizarán este feed en tiempo real.
    </div>
    <div
      v-for="event in events"
      :key="event.id"
      class="feed-event"
    >
      <span class="event-time">{{ formatTimestamp(event.timestamp) }}</span>
      <span class="event-category">{{ CATEGORY_ICONS[event.category] ?? '•' }}</span>
      <span
        class="event-agent"
        :style="{ color: AGENT_COLORS[event.agent] ?? '#64748b' }"
      >[{{ event.agent }}]</span>
      <span class="event-action">{{ event.action }}</span>
    </div>
  </div>
</template>

<style scoped>
.feed {
  display: flex;
  flex-direction: column;
  gap: 2px;
  overflow-y: auto;
  max-height: 220px;
  padding-right: 4px;
}

.feed-empty {
  color: var(--text-muted);
  font-size: 12px;
  font-style: italic;
  padding: 12px 0;
  text-align: center;
}

.feed-event {
  display: flex;
  align-items: baseline;
  gap: 8px;
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 12px;
  line-height: 1.5;
  transition: background 0.1s;
}

.feed-event:hover { background: var(--bg-card); }

.event-time {
  font-family: var(--font-mono);
  font-size: 11px;
  color: var(--text-muted);
  flex-shrink: 0;
  min-width: 70px;
}

.event-category {
  font-size: 12px;
  flex-shrink: 0;
}

.event-agent {
  font-family: var(--font-mono);
  font-size: 11px;
  font-weight: 600;
  flex-shrink: 0;
}

.event-action {
  color: var(--text-secondary);
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
</style>
