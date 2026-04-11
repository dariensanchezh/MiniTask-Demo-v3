<script setup lang="ts">
import type { Gate } from '../types/state'

defineProps<{ gates: Gate[] }>()

const ICONS: Record<string, string> = {
  passed: '✓',
  blocked: '✗',
  pending: '–',
}

const SHORT_LABELS: Record<string, string> = {
  GATE_0: 'GATE 0',
  GATE_1: 'GATE 1',
  GATE_2: 'GATE 2',
  GATE_3: 'GATE 3',
  GATE_FINAL: 'FINAL',
}

const DESCRIPTIONS: Record<string, string> = {
  GATE_0: 'Prerequisites',
  GATE_1: 'Backlog listo',
  GATE_2: 'Código aprobado',
  GATE_3: 'Deploy exitoso',
  GATE_FINAL: 'QA y cierre',
}

function formatTime(iso: string | null): string {
  if (!iso) return ''
  return new Date(iso).toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit' })
}
</script>

<template>
  <div class="gate-bar">
    <template v-for="(gate, idx) in gates" :key="gate.key">
      <div :class="['gate-node', `gate--${gate.status}`]">
        <div class="gate-icon">{{ ICONS[gate.status] }}</div>
        <div class="gate-info">
          <div class="gate-label">{{ SHORT_LABELS[gate.key] ?? gate.key }}</div>
          <div class="gate-desc">{{ DESCRIPTIONS[gate.key] ?? '' }}</div>
          <div v-if="gate.verifiedAt" class="gate-time">{{ formatTime(gate.verifiedAt) }}</div>
          <div v-if="gate.blockedReason" class="gate-blocked-reason" :title="gate.blockedReason">
            {{ gate.blockedReason }}
          </div>
        </div>
        <div class="gate-criteria">
          <span
            v-for="c in gate.criteria"
            :key="c.id"
            :class="['criterion-dot', c.met ? 'met' : 'unmet']"
            :title="c.description"
          />
        </div>
      </div>
      <div v-if="idx < gates.length - 1" :class="['gate-arrow', `arrow--${gate.status}`]">▶</div>
    </template>
  </div>
</template>

<style scoped>
.gate-bar {
  display: flex;
  align-items: center;
  gap: 0;
  width: 100%;
  overflow-x: auto;
  padding: 4px 0;
}

.gate-node {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 12px 16px;
  border-radius: 10px;
  border: 1px solid var(--border);
  background: var(--bg-card);
  min-width: 110px;
  flex: 1;
  transition: all 0.2s ease;
  text-align: center;
}

.gate--passed  { border-color: #22c55e; background: #0d2818; }
.gate--blocked { border-color: #ef4444; background: #2d0a0a; }
.gate--pending { border-color: var(--border); }

.gate-icon {
  font-size: 20px;
  font-weight: 700;
  margin-bottom: 4px;
}
.gate--passed  .gate-icon { color: #4ade80; }
.gate--blocked .gate-icon { color: #f87171; }
.gate--pending .gate-icon { color: #4a5568; }

.gate-label {
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.05em;
  text-transform: uppercase;
  color: var(--text-secondary);
}
.gate--passed  .gate-label { color: #4ade80; }
.gate--blocked .gate-label { color: #f87171; }

.gate-desc {
  font-size: 11px;
  color: var(--text-muted);
  margin-top: 2px;
}

.gate-time {
  font-size: 10px;
  color: var(--text-muted);
  font-family: var(--font-mono);
  margin-top: 4px;
}

.gate-blocked-reason {
  font-size: 10px;
  color: #f87171;
  margin-top: 4px;
  max-width: 100px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.gate-criteria {
  display: flex;
  gap: 3px;
  margin-top: 6px;
  flex-wrap: wrap;
  justify-content: center;
}

.criterion-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  display: inline-block;
}
.criterion-dot.met   { background: #4ade80; }
.criterion-dot.unmet { background: #374151; border: 1px solid #4a5568; }

.gate-arrow {
  font-size: 12px;
  padding: 0 6px;
  color: var(--text-muted);
  flex-shrink: 0;
}
.arrow--passed { color: #4ade80; }
.arrow--blocked { color: #f87171; }
</style>
