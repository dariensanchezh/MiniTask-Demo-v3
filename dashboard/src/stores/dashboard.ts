import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { useStatePolling } from '../composables/useStatePolling'

export const useDashboardStore = defineStore('dashboard', () => {
  const { state, error, lastFetchedAt, secondsUntilRefresh, fetchState } = useStatePolling()
  const selectedSprint = ref<1 | 2 | 3>(1)

  const activeSprint = computed(() => {
    const num = selectedSprint.value
    return state.value?.sprints.find(s => s.number === num) ?? null
  })

  const gates = computed(() => {
    if (!activeSprint.value) return []
    return Object.values(activeSprint.value.gates)
  })

  const workItems = computed(() => activeSprint.value?.workItems ?? [])

  const pipeline = computed(() => activeSprint.value?.pipeline ?? null)

  const pullRequest = computed(() => activeSprint.value?.pullRequest ?? null)

  const activityFeed = computed(() => state.value?.activityFeed ?? [])

  const sprintProgress = computed(() => {
    if (!activeSprint.value) return 0
    const total = activeSprint.value.totalStoryPoints
    if (total === 0) return 0
    const closed = activeSprint.value.workItems
      .filter(wi => wi.type === 'UserStory' && wi.state === 'Closed')
      .reduce((sum, wi) => sum + (wi.storyPoints ?? 0), 0)
    return Math.round((closed / total) * 100)
  })

  function selectSprint(n: 1 | 2 | 3) {
    selectedSprint.value = n
  }

  return {
    state,
    error,
    lastFetchedAt,
    secondsUntilRefresh,
    fetchState,
    selectedSprint,
    selectSprint,
    activeSprint,
    gates,
    workItems,
    pipeline,
    pullRequest,
    activityFeed,
    sprintProgress,
  }
})
