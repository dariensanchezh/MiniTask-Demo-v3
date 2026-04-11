<script setup lang="ts">
import { onMounted } from 'vue'
import { useDashboardStore } from './stores/dashboard'
import SprintSelector from './components/SprintSelector.vue'
import GateStatus from './components/GateStatus.vue'
import WorkItemBoard from './components/WorkItemBoard.vue'
import PipelinePanel from './components/PipelinePanel.vue'
import ActivityFeed from './components/ActivityFeed.vue'
import StatusBadge from './components/StatusBadge.vue'

const store = useDashboardStore()

onMounted(() => {
  // selectSprint from state.activeSprint if available
  if (store.state?.activeSprint) {
    store.selectSprint(store.state.activeSprint)
  }
})

function formatLastUpdated(date: Date | null): string {
  if (!date) return '–'
  return date.toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}
</script>

<template>
  <div class="app">
    <!-- Header -->
    <header class="app-header">
      <div class="header-left">
        <div class="logo">
          <span class="logo-icon">⬡</span>
          <div>
            <div class="logo-title">MiniTask Sprint Dashboard</div>
            <div class="logo-sub">Equipo Sintético de Desarrollo · QUISIT</div>
          </div>
        </div>
      </div>
      <div class="header-right">
        <span class="refresh-info">
          Actualizado: {{ formatLastUpdated(store.lastFetchedAt) }}
          · próximo en {{ store.secondsUntilRefresh }}s
        </span>
        <button class="refresh-btn" @click="store.fetchState()">↻ Actualizar</button>
        <span v-if="store.error" class="error-chip">Error: {{ store.error }}</span>
      </div>
    </header>

    <div v-if="!store.state" class="loading">
      <div class="loading-spinner" />
      <span>Cargando state.json…</span>
    </div>

    <main v-else class="app-main">
      <!-- Sprint selector -->
      <section class="section-sprint">
        <SprintSelector
          :sprints="store.state.sprints"
          :selected="store.selectedSprint"
          @select="store.selectSprint"
        />
        <!-- Progress bar -->
        <div class="progress-bar-wrap">
          <div class="progress-label">
            Progreso Sprint {{ store.selectedSprint }}
            <span class="progress-pct">{{ store.sprintProgress }}%</span>
          </div>
          <div class="progress-track">
            <div class="progress-fill" :style="{ width: `${store.sprintProgress}%` }" />
          </div>
        </div>
      </section>

      <!-- Gates -->
      <section class="section-gates card">
        <div class="section-title">Phase Gates</div>
        <GateStatus :gates="store.gates" />
      </section>

      <!-- Middle row: work items + pipeline + PR -->
      <section class="section-mid">
        <div class="card work-items-card">
          <div class="section-title">
            Work Items
            <span class="section-count">{{ store.workItems.filter(w => w.type === 'UserStory').length }} US</span>
          </div>
          <WorkItemBoard :work-items="store.workItems" />
        </div>

        <div class="right-column">
          <div class="card pipeline-card">
            <div class="section-title">Pipeline CI/CD</div>
            <PipelinePanel :pipeline="store.pipeline" :pr-url="store.pullRequest?.url" />
          </div>

          <div v-if="store.pullRequest" class="card pr-card">
            <div class="section-title">Pull Request</div>
            <div class="pr-info">
              <div class="pr-title">{{ store.pullRequest.title }}</div>
              <div class="pr-meta">
                <span class="pr-branch">{{ store.pullRequest.sourceBranch }}</span>
                <span class="pr-arrow">→</span>
                <span class="pr-branch">{{ store.pullRequest.targetBranch }}</span>
              </div>
              <div class="pr-footer">
                <StatusBadge :variant="`pr-${store.pullRequest.status}`" />
                <span class="pr-author">por {{ store.pullRequest.createdBy }}</span>
                <a v-if="store.pullRequest.url" :href="store.pullRequest.url" target="_blank" rel="noopener" class="pr-link">Ver PR ↗</a>
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- Activity feed -->
      <section class="card section-feed">
        <div class="section-title">
          Activity Feed
          <span class="section-count">{{ store.activityFeed.length }} eventos</span>
        </div>
        <ActivityFeed :events="store.activityFeed" />
      </section>
    </main>
  </div>
</template>

<style scoped>
.app {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
}

/* ── Header ── */
.app-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 14px 24px;
  border-bottom: 1px solid var(--border);
  background: var(--bg-card);
  gap: 16px;
  flex-wrap: wrap;
}

.header-left { display: flex; align-items: center; }
.header-right { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }

.logo { display: flex; align-items: center; gap: 12px; }
.logo-icon { font-size: 28px; color: #3b82f6; }
.logo-title { font-size: 16px; font-weight: 700; color: var(--text-primary); }
.logo-sub { font-size: 11px; color: var(--text-muted); }

.refresh-info { font-size: 11px; color: var(--text-muted); font-family: var(--font-mono); }

.refresh-btn {
  padding: 5px 12px;
  border: 1px solid var(--border-light);
  border-radius: 6px;
  background: transparent;
  color: var(--text-secondary);
  font-size: 12px;
  cursor: pointer;
  transition: all 0.15s;
}
.refresh-btn:hover { background: var(--bg-card-hover); color: var(--text-primary); }

.error-chip {
  font-size: 11px;
  background: #450a0a;
  color: #f87171;
  padding: 3px 8px;
  border-radius: 6px;
}

/* ── Loading ── */
.loading {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 12px;
  color: var(--text-muted);
  font-size: 14px;
}
.loading-spinner {
  width: 20px;
  height: 20px;
  border: 2px solid var(--border);
  border-top-color: #3b82f6;
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}
@keyframes spin { to { transform: rotate(360deg); } }

/* ── Main layout ── */
.app-main {
  flex: 1;
  padding: 20px 24px;
  display: flex;
  flex-direction: column;
  gap: 16px;
  max-width: 1600px;
  width: 100%;
  margin: 0 auto;
}

/* ── Cards ── */
.card {
  background: var(--bg-card);
  border: 1px solid var(--border);
  border-radius: 12px;
  padding: 16px 20px;
}

.section-title {
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: var(--text-secondary);
  margin-bottom: 12px;
  display: flex;
  align-items: center;
  gap: 8px;
}

.section-count {
  font-size: 11px;
  background: var(--border);
  color: var(--text-muted);
  padding: 1px 6px;
  border-radius: 9999px;
  font-weight: 500;
  letter-spacing: 0;
  text-transform: none;
}

/* ── Sprint selector + progress ── */
.section-sprint {
  display: flex;
  align-items: center;
  gap: 24px;
  flex-wrap: wrap;
}

.progress-bar-wrap { flex: 1; min-width: 200px; }

.progress-label {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 12px;
  color: var(--text-secondary);
  margin-bottom: 6px;
}

.progress-pct { font-weight: 700; color: #3b82f6; }

.progress-track {
  height: 6px;
  background: var(--border);
  border-radius: 3px;
  overflow: hidden;
}

.progress-fill {
  height: 100%;
  background: linear-gradient(90deg, #3b82f6, #22c55e);
  border-radius: 3px;
  transition: width 0.5s ease;
}

/* ── Middle row ── */
.section-mid {
  display: grid;
  grid-template-columns: 1fr 280px;
  gap: 16px;
  align-items: start;
}

.work-items-card { min-height: 300px; }

.right-column {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.pipeline-card { }

/* ── PR card ── */
.pr-info { display: flex; flex-direction: column; gap: 8px; }

.pr-title {
  font-size: 13px;
  font-weight: 500;
  color: var(--text-primary);
  line-height: 1.4;
}

.pr-meta {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 11px;
}

.pr-branch {
  font-family: var(--font-mono);
  background: #1e293b;
  color: #60a5fa;
  padding: 1px 6px;
  border-radius: 4px;
}

.pr-arrow { color: var(--text-muted); }

.pr-footer {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.pr-author { font-size: 11px; color: var(--text-muted); }

.pr-link {
  font-size: 11px;
  color: #60a5fa;
  text-decoration: none;
}
.pr-link:hover { text-decoration: underline; }

@media (max-width: 900px) {
  .section-mid { grid-template-columns: 1fr; }
}
</style>
