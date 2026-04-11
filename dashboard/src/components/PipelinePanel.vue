<script setup lang="ts">
import type { PipelineRun, PipelineStageStatus } from '../types/state'
import StatusBadge from './StatusBadge.vue'

defineProps<{ pipeline: PipelineRun | null; prUrl?: string | null }>()

const STAGE_ICONS: Record<PipelineStageStatus, string> = {
  notStarted: '○',
  running:    '◉',
  succeeded:  '●',
  failed:     '✗',
  skipped:    '⊘',
}

const STAGE_COLORS: Record<PipelineStageStatus, string> = {
  notStarted: '#4a5568',
  running:    '#f59e0b',
  succeeded:  '#22c55e',
  failed:     '#ef4444',
  skipped:    '#4a5568',
}

function formatTime(iso: string | null): string {
  if (!iso) return ''
  return new Date(iso).toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit' })
}

function duration(start: string | null, end: string | null): string {
  if (!start) return ''
  const from = new Date(start).getTime()
  const to = end ? new Date(end).getTime() : Date.now()
  const secs = Math.round((to - from) / 1000)
  if (secs < 60) return `${secs}s`
  return `${Math.floor(secs / 60)}m ${secs % 60}s`
}
</script>

<template>
  <div class="pipeline-panel">
    <div v-if="!pipeline || !pipeline.runId" class="pipeline-empty">
      Sin ejecuciones aún
    </div>
    <template v-else>
      <div class="pipeline-header">
        <span class="pipeline-run">Run #{{ pipeline.runId }}</span>
        <span class="pipeline-branch">{{ pipeline.branch }}</span>
        <StatusBadge :variant="pipeline.status" />
      </div>
      <div class="pipeline-stages">
        <div
          v-for="stage in pipeline.stages"
          :key="stage.name"
          :class="['stage-row', `stage--${stage.status}`]"
        >
          <span
            class="stage-icon"
            :style="{ color: STAGE_COLORS[stage.status] }"
          >{{ STAGE_ICONS[stage.status] }}</span>
          <span class="stage-name">{{ stage.name }}</span>
          <span class="stage-meta">
            <template v-if="stage.startedAt">{{ formatTime(stage.startedAt) }}</template>
            <template v-if="stage.startedAt"> · {{ duration(stage.startedAt, stage.finishedAt) }}</template>
          </span>
        </div>
      </div>
      <div v-if="pipeline.url" class="pipeline-link">
        <a :href="pipeline.url" target="_blank" rel="noopener">Ver en Azure DevOps ↗</a>
      </div>
      <div v-if="pipeline.finishedAt" class="pipeline-total">
        Total: {{ duration(pipeline.startedAt, pipeline.finishedAt) }}
      </div>
    </template>
  </div>
</template>

<style scoped>
.pipeline-panel {
  display: flex;
  flex-direction: column;
  gap: 10px;
  height: 100%;
}

.pipeline-empty {
  color: var(--text-muted);
  font-size: 13px;
  text-align: center;
  padding: 24px 0;
}

.pipeline-header {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.pipeline-run {
  font-family: var(--font-mono);
  font-size: 13px;
  font-weight: 600;
  color: var(--text-primary);
}

.pipeline-branch {
  font-family: var(--font-mono);
  font-size: 11px;
  background: #1e293b;
  color: #60a5fa;
  padding: 2px 6px;
  border-radius: 4px;
}

.pipeline-stages {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.stage-row {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 8px;
  border-radius: 6px;
  background: var(--bg);
  border: 1px solid transparent;
  transition: border-color 0.15s;
}

.stage--running   { border-color: #78350f; background: #1c1208; }
.stage--succeeded { border-color: #14532d; background: #0a1a10; }
.stage--failed    { border-color: #450a0a; background: #1a0808; }

.stage-icon {
  font-size: 14px;
  width: 16px;
  text-align: center;
  flex-shrink: 0;
}

.stage-name {
  font-size: 12px;
  font-weight: 500;
  color: var(--text-primary);
  flex: 1;
  font-family: var(--font-mono);
}

.stage-meta {
  font-size: 10px;
  color: var(--text-muted);
  font-family: var(--font-mono);
}

.pipeline-link a {
  font-size: 11px;
  color: #60a5fa;
  text-decoration: none;
}
.pipeline-link a:hover { text-decoration: underline; }

.pipeline-total {
  font-size: 11px;
  color: var(--text-muted);
  font-family: var(--font-mono);
}
</style>
