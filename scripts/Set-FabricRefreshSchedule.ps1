#Requires -Version 7.0
[CmdletBinding()]
param(
    [switch]$Execute,
    [switch]$Disable,
    [guid]$ScheduleId,
    [string]$PublicationEvidence,
    [string]$AcceptanceEvidence
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot -Parent
$workspace = '20eee20c-3de0-4ff4-9e49-fa97788979cf'
$notebook = '104326f7-54e8-4bd5-8e79-f8cc78375884'
$base = "https://api.fabric.microsoft.com/v1/workspaces/$workspace/items/$notebook/jobs/RunNotebook/schedules"
$folder = Join-Path $root '.artifacts\fabric'
$record = Join-Path $folder 'refresh-schedule.json'
$source = [IO.File]::ReadAllText((Join-Path $root 'fabric\scenario.py'))
$wrapper = [IO.File]::ReadAllText((Join-Path $root 'fabric\notebook.py'))
$hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
    [Text.Encoding]::UTF8.GetBytes($source+"`n"+$wrapper+"`noutlook-demo"))).ToLowerInvariant()
$body = @{
    enabled = $true
    configuration = @{
        type = 'Daily'; localTimeZoneId = 'UTC'; times = @('04:00', '16:00')
        startDateTime = [DateTime]::UtcNow.AddMinutes(2).ToString('yyyy-MM-ddTHH:mm:ssZ')
    }
}
if (!$Execute) {
    @{ sourceHash = $hash; action = $(if ($Disable) { 'disable' } else { 'create' }); request = $body } |
        ConvertTo-Json -Depth 6
    return
}
$account = az account show -o json --only-show-errors | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or $account.id -ne '837e8181-490b-4b26-88de-1e3a895924e0' -or
    $account.tenantId -ne 'b1687307-eff6-4c06-98a5-b11dd5b1c503') { throw 'Unexpected Azure context.' }
$token = az account get-access-token --resource https://api.fabric.microsoft.com --query accessToken -o tsv --only-show-errors
if ($LASTEXITCODE -ne 0) { throw 'Fabric authentication unavailable.' }
$headers = @{ Authorization = "Bearer $token" }
if ($Disable) {
    if ($ScheduleId -eq [guid]::Empty) { throw 'Supply the exact schedule ID to disable.' }
    $existing = Invoke-RestMethod "$base/$ScheduleId" -Headers $headers -TimeoutSec 30
    if ($existing.id -ne $ScheduleId.ToString()) { throw 'Schedule identity mismatch.' }
    $null = Invoke-RestMethod "$base/$ScheduleId" -Method Patch -Headers $headers -ContentType 'application/json' `
        -Body '{"enabled":false}' -TimeoutSec 30
    $after = Invoke-RestMethod "$base/$ScheduleId" -Headers $headers -TimeoutSec 30
    if ($after.enabled -ne $false) { throw 'Schedule disable was not confirmed.' }
    Write-Output "Schedule $ScheduleId is disabled. Active jobs and the chat capacity were not stopped."
    return
}
$phase = ((Get-Content (Join-Path $root '.azure\deployment-plan.md') -Raw) -split '(?m)^---[ \t]*\r?$', 2)[0]
if ($phase -notmatch '(?m)^Status: Validated[ \t]*\r?$' -or
    $phase -notmatch "(?m)^Publication source hash: $hash[ \t]*\r?$") {
    throw 'The current automation phase must validate these exact source bytes.'
}
if (!$PublicationEvidence -or !$AcceptanceEvidence) { throw 'Publication and scenario acceptance evidence are required.' }
$publication = Get-Content -LiteralPath $PublicationEvidence -Raw | ConvertFrom-Json
$acceptance = Get-Content -LiteralPath $AcceptanceEvidence -Raw | ConvertFrom-Json
if ($publication.status -ne 'Published' -or $publication.sourceHash -ne $hash -or
    !$publication.full.sqlReleaseVerified -or !$publication.full.automaticRefresh -or
    !$acceptance.scenarioCompleted -or !$acceptance.existingCasesUnchanged -or
    !$acceptance.existingScenariosUnchanged -or $acceptance.baselineReleaseId -ne $publication.full.releaseId) {
    throw 'Complete current-source publication and bounded scenario acceptance are not proven.'
}
$list = Invoke-RestMethod $base -Headers $headers -TimeoutSec 30
if ($list.continuationToken -or @($list.value).Count -ne 0) {
    throw 'Existing schedules require explicit reconciliation; no duplicate schedule was created.'
}
if (Test-Path $record) { throw 'A schedule attempt is already recorded; reconcile it instead of creating another.' }
$null = New-Item -ItemType Directory -Path $folder -Force
@{ status = 'Submitting'; sourceHash = $hash; startedAt = [DateTimeOffset]::UtcNow; request = $body } |
    ConvertTo-Json -Depth 6 | Set-Content $record
$response = Invoke-RestMethod $base -Method Post -Headers $headers -ContentType 'application/json' `
    -Body ($body | ConvertTo-Json -Depth 6) -TimeoutSec 60
$id = [guid]$response.id
if ($id -eq [guid]::Empty) { throw 'Schedule creation outcome is uncertain; inspect the item schedules without resubmitting.' }
@{ status = 'CreatedAwaitingVerification'; sourceHash = $hash; scheduleId = $id; request = $body } |
    ConvertTo-Json -Depth 6 | Set-Content $record
try {
    $after = Invoke-RestMethod "$base/$id" -Headers $headers -TimeoutSec 30
    if (!$after.enabled -or $after.configuration.type -ne 'Daily' -or $after.configuration.localTimeZoneId -ne 'UTC' -or
        (@($after.configuration.times | Sort-Object) -join ',') -ne '04:00,16:00') {
        throw 'Schedule configuration readback differs.'
    }
} catch {
    $failure = $_
    $null = Invoke-RestMethod "$base/$id" -Method Patch -Headers $headers -ContentType 'application/json' `
        -Body '{"enabled":false}' -TimeoutSec 30
    $disabled = Invoke-RestMethod "$base/$id" -Headers $headers -TimeoutSec 30
    if ($disabled.enabled -ne $false) { throw "CRITICAL: unverified schedule $id could not be confirmed disabled." }
    @{ status = 'DisabledAfterFailedVerification'; scheduleId = $id; sourceHash = $hash } |
        ConvertTo-Json | Set-Content $record
    throw $failure
}
@{ status = 'Enabled'; sourceHash = $hash; scheduleId = $id; notebookId = $notebook;
   workspaceId = $workspace; checkedAt = [DateTimeOffset]::UtcNow; configuration = $after.configuration;
   baselineReleaseId = $publication.full.releaseId } |
    ConvertTo-Json -Depth 6 | Set-Content $record
Write-Output "Native Fabric schedule $id is enabled at 04:00 and 16:00 UTC. No capacity resume or scaling is scheduled."
