<#
.SYNOPSIS
  Actualiza state.json del sprint dashboard de forma atomica y thread-safe.

.DESCRIPTION
  Lee state.json, aplica la mutacion indicada por -Action, y escribe de vuelta
  usando un archivo temporal + rename atomico (NTFS). Un archivo .lock previene
  escrituras concurrentes de multiples agentes.

.PARAMETER Action
  Tipo de actualizacion: workitem | pullrequest | pipeline | gate | activity

.PARAMETER Agent
  ID del agente que dispara la actualizacion (obligatorio siempre).

.PARAMETER ActivityDescription
  Texto legible del evento para el feed de actividad.

.PARAMETER ActiveSprint
  Numero de sprint activo (1, 2 o 3). Default: 1.
#>
param(
    [Parameter(Mandatory)]
    [ValidateSet('workitem','pullrequest','pipeline','gate','activity')]
    [string]$Action,

    # workitem
    [int]$WorkItemId,
    [string]$WorkItemType,
    [string]$WorkItemTitle,
    [string]$WorkItemState,
    [int]$StoryPoints,
    [int]$Sprint,
    [int]$ParentId,
    [string]$AssignedAgent,

    # pullrequest
    [int]$PrId,
    [string]$PrTitle,
    [string]$PrSourceBranch,
    [string]$PrTargetBranch,
    [string]$PrStatus,
    [string]$PrCreatedBy,
    [string]$PrReviewedBy,
    [string]$PrMergedAt,

    # pipeline
    [int]$RunId,
    [string]$BuildNumber,
    [string]$Branch,
    [string]$PipelineStatus,
    [string]$StageName,
    [string]$StageStatus,

    # gate
    [string]$GateKey,
    [string]$GateStatus,
    [string]$BlockedReason,
    [string]$VerifiedBy,
    [string]$CriterionId,
    [bool]$CriterionMet,

    # obligatorios
    [Parameter(Mandatory)]
    [string]$Agent,
    [string]$ActivityDescription = '',
    [int]$ActiveSprint = 1
)

Set-StrictMode -Off
$ErrorActionPreference = 'Stop'

$ScriptDir  = $PSScriptRoot
$StateFile  = Join-Path $ScriptDir '..\public\state.json'
$StateFile  = [System.IO.Path]::GetFullPath($StateFile)
$LockFile   = "$StateFile.lock"
$TmpFile    = "$StateFile.tmp"
$MaxRetries = 15
$RetryMs    = 300

# ── Acquire lock ──────────────────────────────────────────────────────────────
$acquired = $false
for ($i = 0; $i -lt $MaxRetries; $i++) {
    try {
        $null = New-Item -Path $LockFile -ItemType File -ErrorAction Stop
        $acquired = $true
        break
    } catch {
        Start-Sleep -Milliseconds $RetryMs
    }
}
if (-not $acquired) {
    Write-Error "update-state.ps1: no se pudo adquirir el lock tras $MaxRetries intentos"
    exit 1
}

try {
    # ── Read ──────────────────────────────────────────────────────────────────
    $raw   = Get-Content -Path $StateFile -Raw -Encoding UTF8
    $state = $raw | ConvertFrom-Json

    # ── Resolve sprint ────────────────────────────────────────────────────────
    $sprintNum = if ($Sprint -gt 0) { $Sprint } else { $ActiveSprint }
    $sprintObj = $state.sprints | Where-Object { $_.number -eq $sprintNum } | Select-Object -First 1

    if (-not $sprintObj) {
        Write-Warning "Sprint $sprintNum no encontrado en state.json. Usando sprint 1."
        $sprintObj = $state.sprints[0]
    }

    # ── Apply mutation ────────────────────────────────────────────────────────
    switch ($Action) {

        'workitem' {
            $existing = $sprintObj.workItems | Where-Object { $_.id -eq $WorkItemId } | Select-Object -First 1
            if ($existing) {
                if ($WorkItemState)  { $existing.state        = $WorkItemState }
                if ($AssignedAgent)  { $existing.assignedAgent = $AssignedAgent }
                if ($WorkItemTitle)  { $existing.title        = $WorkItemTitle }
                if ($StoryPoints -gt 0) { $existing.storyPoints = $StoryPoints }
                $existing.updatedAt = (Get-Date -Format 'o')
            } else {
                $newItem = [PSCustomObject]@{
                    id            = $WorkItemId
                    type          = if ($WorkItemType) { $WorkItemType } else { 'UserStory' }
                    title         = if ($WorkItemTitle) { $WorkItemTitle } else { "Work Item $WorkItemId" }
                    state         = if ($WorkItemState) { $WorkItemState } else { 'New' }
                    storyPoints   = if ($StoryPoints -gt 0) { $StoryPoints } else { $null }
                    sprint        = $sprintNum
                    parentId      = if ($ParentId -gt 0) { $ParentId } else { $null }
                    assignedAgent = if ($AssignedAgent) { $AssignedAgent } else { $null }
                    updatedAt     = (Get-Date -Format 'o')
                }
                # PowerShell arrays are fixed-size; use += to expand
                $sprintObj.workItems = @($sprintObj.workItems) + $newItem
            }
        }

        'pullrequest' {
            if ($sprintObj.pullRequest -and $sprintObj.pullRequest.id -eq $PrId) {
                # Update existing PR
                if ($PrStatus)     { $sprintObj.pullRequest.status     = $PrStatus }
                if ($PrReviewedBy) { $sprintObj.pullRequest.reviewedBy = $PrReviewedBy }
                if ($PrMergedAt)   { $sprintObj.pullRequest.mergedAt   = $PrMergedAt }
            } else {
                $sprintObj.pullRequest = [PSCustomObject]@{
                    id           = $PrId
                    title        = if ($PrTitle) { $PrTitle } else { "PR #$PrId" }
                    sourceBranch = if ($PrSourceBranch) { $PrSourceBranch } else { '' }
                    targetBranch = if ($PrTargetBranch) { $PrTargetBranch } else { 'develop' }
                    status       = if ($PrStatus) { $PrStatus } else { 'active' }
                    createdBy    = if ($PrCreatedBy) { $PrCreatedBy } else { $Agent }
                    reviewedBy   = if ($PrReviewedBy) { $PrReviewedBy } else { $null }
                    createdAt    = (Get-Date -Format 'o')
                    mergedAt     = if ($PrMergedAt) { $PrMergedAt } else { $null }
                    url          = "https://dev.azure.com/QUISIT/MiniTask-Demo-v3/_git/MiniTask-Demo-v3/pullrequest/$PrId"
                }
            }
        }

        'pipeline' {
            if ($RunId -gt 0)       { $sprintObj.pipeline.runId       = $RunId }
            if ($BuildNumber)       { $sprintObj.pipeline.buildNumber  = $BuildNumber }
            if ($Branch)            { $sprintObj.pipeline.branch       = $Branch }
            if ($PipelineStatus)    { $sprintObj.pipeline.status       = $PipelineStatus }
            if (-not $sprintObj.pipeline.startedAt -and $PipelineStatus -eq 'running') {
                $sprintObj.pipeline.startedAt = (Get-Date -Format 'o')
            }
            if ($PipelineStatus -in @('succeeded','failed')) {
                $sprintObj.pipeline.finishedAt = (Get-Date -Format 'o')
            }
            if ($StageName -and $StageStatus) {
                $stage = $sprintObj.pipeline.stages | Where-Object { $_.name -eq $StageName } | Select-Object -First 1
                if ($stage) {
                    $stage.status = $StageStatus
                    if ($StageStatus -eq 'running' -and -not $stage.startedAt) {
                        $stage.startedAt = (Get-Date -Format 'o')
                    }
                    if ($StageStatus -in @('succeeded','failed','skipped')) {
                        $stage.finishedAt = (Get-Date -Format 'o')
                    }
                }
            }
        }

        'gate' {
            if ($GateKey -and $sprintObj.gates.$GateKey) {
                $gate = $sprintObj.gates.$GateKey
                if ($GateStatus)     { $gate.status       = $GateStatus }
                if ($VerifiedBy)     { $gate.verifiedBy   = $VerifiedBy }
                if ($BlockedReason)  { $gate.blockedReason = $BlockedReason }
                $gate.verifiedAt = (Get-Date -Format 'o')

                # Optionally mark a specific criterion
                if ($CriterionId) {
                    $criterion = $gate.criteria | Where-Object { $_.id -eq $CriterionId } | Select-Object -First 1
                    if ($criterion) { $criterion.met = $CriterionMet }
                }

                # If passed, mark all criteria as met automatically
                if ($GateStatus -eq 'passed') {
                    foreach ($c in $gate.criteria) { $c.met = $true }
                }
            }
        }

        'activity' {
            # Only appends to activity feed — no other mutation
        }
    }

    # ── Append activity event ─────────────────────────────────────────────────
    if ($ActivityDescription) {
        $eventId = [System.Guid]::NewGuid().ToString('N').Substring(0, 12)
        $event = [PSCustomObject]@{
            id        = $eventId
            timestamp = (Get-Date -Format 'o')
            agent     = $Agent
            action    = $ActivityDescription
            category  = $Action
            meta      = [PSCustomObject]@{}
        }
        $allEvents = @($event) + @($state.activityFeed | Select-Object -First 99)
        $state.activityFeed = $allEvents
    }

    # ── Update root metadata ──────────────────────────────────────────────────
    $state.lastUpdatedAt = (Get-Date -Format 'o')
    $state.lastUpdatedBy = $Agent
    $state.activeSprint  = $ActiveSprint

    # ── Atomic write: temp file + rename ─────────────────────────────────────
    $state | ConvertTo-Json -Depth 20 | Set-Content -Path $TmpFile -Encoding UTF8 -NoNewline
    Move-Item -Path $TmpFile -Destination $StateFile -Force

    Write-Host "update-state.ps1: OK [$Action] por $Agent en Sprint $sprintNum"

} finally {
    # ── Always release lock ───────────────────────────────────────────────────
    Remove-Item -Path $LockFile -Force -ErrorAction SilentlyContinue
}
