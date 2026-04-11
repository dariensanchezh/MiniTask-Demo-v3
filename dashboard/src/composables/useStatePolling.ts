import { ref, onMounted, onUnmounted } from 'vue'
import type { DashboardState } from '../types/state'

const POLL_INTERVAL_MS = 15_000

export function useStatePolling() {
  const state = ref<DashboardState | null>(null)
  const error = ref<string | null>(null)
  const lastFetchedAt = ref<Date | null>(null)
  const secondsUntilRefresh = ref(15)
  let pollTimer: ReturnType<typeof setInterval> | null = null
  let countdownTimer: ReturnType<typeof setInterval> | null = null

  async function fetchState() {
    try {
      const res = await fetch(`/state.json?t=${Date.now()}`)
      if (!res.ok) throw new Error(`HTTP ${res.status}`)
      state.value = await res.json() as DashboardState
      lastFetchedAt.value = new Date()
      error.value = null
    } catch (e) {
      error.value = e instanceof Error ? e.message : 'Error desconocido'
    }
    secondsUntilRefresh.value = POLL_INTERVAL_MS / 1000
  }

  onMounted(() => {
    fetchState()
    pollTimer = setInterval(fetchState, POLL_INTERVAL_MS)
    countdownTimer = setInterval(() => {
      secondsUntilRefresh.value = Math.max(0, secondsUntilRefresh.value - 1)
    }, 1000)
  })

  onUnmounted(() => {
    if (pollTimer) clearInterval(pollTimer)
    if (countdownTimer) clearInterval(countdownTimer)
  })

  return { state, error, lastFetchedAt, secondsUntilRefresh, fetchState }
}
