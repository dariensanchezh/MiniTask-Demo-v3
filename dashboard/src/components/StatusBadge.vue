<script setup lang="ts">
import type { GateStatus, WorkItemState, PipelineStageStatus, AgentId } from '../types/state'

type BadgeVariant = GateStatus | WorkItemState | PipelineStageStatus | AgentId | 'pr-active' | 'pr-approved' | 'pr-merged' | 'pr-abandoned'

const props = defineProps<{
  variant: BadgeVariant
  label?: string
}>()

const LABELS: Record<string, string> = {
  pending: 'Pendiente',
  passed: 'Pasado',
  blocked: 'Bloqueado',
  New: 'New',
  Active: 'Active',
  Resolved: 'Resolved',
  Closed: 'Closed',
  notStarted: 'No iniciado',
  running: 'Corriendo',
  succeeded: 'OK',
  failed: 'Fallo',
  skipped: 'Saltado',
  'pr-active': 'Abierto',
  'pr-approved': 'Aprobado',
  'pr-merged': 'Mergeado',
  'pr-abandoned': 'Abandonado',
  'po-analista': 'po-analista',
  'dev-agent': 'dev-agent',
  'code-review': 'code-review',
  'qa-tester': 'qa-tester',
  'supervisor': 'supervisor',
}

const displayLabel = props.label ?? LABELS[props.variant] ?? props.variant
</script>

<template>
  <span :class="['badge', `badge--${variant}`]">{{ displayLabel }}</span>
</template>

<style scoped>
.badge {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 9999px;
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.03em;
  text-transform: uppercase;
  white-space: nowrap;
}

/* Gate status */
.badge--passed      { background: #14532d; color: #4ade80; }
.badge--blocked     { background: #450a0a; color: #f87171; }
.badge--pending     { background: #1e293b; color: #64748b; }

/* WI state */
.badge--New         { background: #1e293b; color: #64748b; }
.badge--Active      { background: #1e3a5f; color: #60a5fa; }
.badge--Resolved    { background: #451a03; color: #fbbf24; }
.badge--Closed      { background: #14532d; color: #4ade80; }

/* Pipeline stage */
.badge--notStarted  { background: #1e293b; color: #64748b; }
.badge--running     { background: #451a03; color: #fbbf24; }
.badge--succeeded   { background: #14532d; color: #4ade80; }
.badge--failed      { background: #450a0a; color: #f87171; }
.badge--skipped     { background: #1e293b; color: #64748b; }

/* PR status */
.badge--pr-active   { background: #1e3a5f; color: #60a5fa; }
.badge--pr-approved { background: #14532d; color: #4ade80; }
.badge--pr-merged   { background: #3b0764; color: #c084fc; }
.badge--pr-abandoned{ background: #1e293b; color: #64748b; }

/* Agent */
.badge--po-analista  { background: #14532d; color: #4ade80; }
.badge--dev-agent    { background: #1e3a5f; color: #60a5fa; }
.badge--code-review  { background: #431407; color: #fb923c; }
.badge--qa-tester    { background: #3b0764; color: #c084fc; }
.badge--supervisor   { background: #1e293b; color: #94a3b8; }
</style>
