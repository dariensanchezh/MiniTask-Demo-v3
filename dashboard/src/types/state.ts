export type AgentId =
  | 'po-analista'
  | 'dev-agent'
  | 'code-review'
  | 'qa-tester'
  | 'supervisor'

export type GateKey =
  | 'GATE_0'
  | 'GATE_1'
  | 'GATE_2'
  | 'GATE_3'
  | 'GATE_FINAL'

export type GateStatus = 'pending' | 'passed' | 'blocked'

export type WorkItemType = 'Epic' | 'Feature' | 'UserStory'

export type WorkItemState = 'New' | 'Active' | 'Resolved' | 'Closed'

export type PipelineStageStatus =
  | 'notStarted'
  | 'running'
  | 'succeeded'
  | 'failed'
  | 'skipped'

export type PullRequestStatus = 'active' | 'approved' | 'merged' | 'abandoned'

export interface GateCriterion {
  id: string
  description: string
  met: boolean
}

export interface Gate {
  key: GateKey
  label: string
  status: GateStatus
  criteria: GateCriterion[]
  verifiedAt: string | null
  verifiedBy: AgentId | null
  blockedReason: string | null
}

export interface WorkItem {
  id: number
  type: WorkItemType
  title: string
  state: WorkItemState
  storyPoints: number | null
  sprint: number
  parentId: number | null
  assignedAgent: AgentId | null
  updatedAt: string
}

export interface PipelineStage {
  name: string
  status: PipelineStageStatus
  startedAt: string | null
  finishedAt: string | null
  url: string | null
}

export interface PipelineRun {
  runId: number | null
  buildNumber: string | null
  branch: string
  status: PipelineStageStatus
  stages: PipelineStage[]
  startedAt: string | null
  finishedAt: string | null
  url: string | null
}

export interface PullRequest {
  id: number
  title: string
  sourceBranch: string
  targetBranch: string
  status: PullRequestStatus
  createdBy: AgentId
  reviewedBy: AgentId | null
  createdAt: string
  mergedAt: string | null
  url: string | null
}

export interface ActivityEvent {
  id: string
  timestamp: string
  agent: AgentId
  action: string
  category: 'workitem' | 'pullrequest' | 'pipeline' | 'gate' | 'qa' | 'system'
  meta: Record<string, string | number | boolean | null>
}

export interface Sprint {
  number: 1 | 2 | 3
  name: string
  featureTitle: string
  totalStoryPoints: number
  gates: Record<GateKey, Gate>
  workItems: WorkItem[]
  pipeline: PipelineRun
  pullRequest: PullRequest | null
}

export interface DashboardState {
  schemaVersion: string
  project: string
  organization: string
  lastUpdatedAt: string
  lastUpdatedBy: AgentId
  activeSprint: 1 | 2 | 3
  sprints: Sprint[]
  activityFeed: ActivityEvent[]
}
