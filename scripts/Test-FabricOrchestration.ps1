#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Publish-FabricScenario.ps1" -Administrator 'offline-test' `
    -PublisherObjectId '00000000-0000-0000-0000-000000000000'

function Assert([bool]$Condition, [string]$Description) {
    if (!$Condition) { throw "FAILED: $Description" }
    Write-Host "PASS: $Description"
}
function Assert-Throws([scriptblock]$Action, [string]$Message) {
    try { & $Action } catch {
        if ($_.Exception.Message -like "*$Message*") { return }
        throw
    }
    throw "FAILED: Expected error containing '$Message'."
}
function Start-Sleep { param($Seconds) }
function Save-State { }
function Get-Token { throw 'Offline tests must never acquire a token.' }
$script:AutomaticRefresh = $true
$fullDefinition = New-NotebookDefinition 'full' '11111111-1111-1111-1111-111111111111' '22222222-2222-2222-2222-222222222222'
$pilotDefinition = New-NotebookDefinition 'pilot' '11111111-1111-1111-1111-111111111111' '22222222-2222-2222-2222-222222222222'
$fullCode = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($fullDefinition.parts[0].payload)) | ConvertFrom-Json
$pilotCode = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($pilotDefinition.parts[0].payload)) | ConvertFrom-Json
Assert (($fullCode.cells[0].source -join '') -match 'automatic_refresh = True') 'A scheduled full notebook uses runtime-generated snapshot times'
Assert (($pilotCode.cells[0].source -join '') -match 'automatic_refresh = False') 'A pilot can never promote an automatic operational release'
$script:AutomaticRefresh = $false
$hash = 'a' * 64
Assert-Throws { Assert-CurrentPublicationPlan "Status: Ready for Validation`n---`nStatus: Validated`nPublication source hash: $hash" $hash } 'current publication phase'
Assert-Throws { Assert-CurrentPublicationPlan "Status: Validated`nPublication source hash: $('b' * 64)" $hash } 'source hash'
Assert-CurrentPublicationPlan "Status: Validated`nPublication source hash: $hash" $hash
Write-Host 'PASS: Publication approval is current-phase and exact-source-bound; historical approval cannot publish the new schema'
$script:calls = [Collections.Generic.List[string]]::new()
function Invoke-Fabric {
    param($Method, $Path, $Body)
    $script:calls.Add("$Method $Path")
    & $script:respond $Method $Path $Body
}

$operationId = '00112233-4455-6677-8899-aabbccddeeff'
$script:respond = {
    param($Method, $Path, $Body)
    if ($Path.EndsWith('/result')) { return @{data=@{id='created-item'}} }
    return @{data=@{status='Succeeded'}}
}
$operation = @{status=202; headers=@{
    'x-ms-operation-id'=@($operationId)
    Location=@("https://wabi-us-central-b-primary-redirect.analysis.windows.net/operations/$operationId")
}}
$result = Wait-Operation $operation
Assert ($result.id -eq 'created-item') 'Creation returns its operation result'
Assert ($script:calls.Count -eq 2 -and
    $script:calls[0] -eq "GET ${fabricBase}operations/$operationId" -and
    $script:calls[1] -eq "GET ${fabricBase}operations/$operationId/result") 'Regional Location never becomes an authenticated polling target'
$script:calls.Clear()
$null = Wait-Operation $operation -NoResult
Assert ($script:calls.Count -eq 1) 'Definition update awaits completion without fetching a nonexistent result'
$script:calls.Clear()
$result = Wait-Operation @{status=201; data=@{id='synchronous-item'}}
Assert ($result.id -eq 'synchronous-item' -and !$script:calls.Count) 'Synchronous creation needs no operation polling'
Assert-Throws { Wait-Operation @{status=202; headers=@{'x-ms-operation-id'='not-a-guid'}} } 'valid operation ID'
$script:respond = { @{data=@{status='Failed'; error=@{message='test failure'}}} }
Assert-Throws { Wait-Operation $operation } 'Fabric operation failed'

$workspace = '11111111-1111-1111-1111-111111111111'
$notebook = '22222222-2222-2222-2222-222222222222'
$jobId = '33333333-3333-3333-3333-333333333333'
$script:jobLocation = "https://untrusted.invalid/jobs/instances/$jobId"
$script:nestedExitValue = $true
$script:respond = {
    param($Method, $Path, $Body)
    if ($Method -eq 'POST') { return @{headers=@{Location=@($script:jobLocation); 'Retry-After'=@('0')}} }
    if ($Path.EndsWith('?beta=true')) {
        $details = @{exitValue=(@{runMode='pilot'; privateReadWriteVerified=$true
            rowCounts=@{inventory_daily=1080; demand_daily=1080}} | ConvertTo-Json -Compress)}
        if ($script:nestedExitValue) { return @{data=@{properties=$details}} }
        return @{data=$details}
    }
    return @{data=@{status='Completed'}}
}
$script:calls.Clear()
$proof = Run-Notebook $workspace $notebook 'pilot'
Assert ($proof.runMode -eq 'pilot') 'Notebook completion requires validation evidence'
Assert ($script:calls[1] -eq "GET ${fabricBase}workspaces/$workspace/items/$notebook/jobs/instances/$jobId") 'Job polling uses known workspace/item IDs and the validated job GUID'
$script:nestedExitValue = $false
$proof = Run-Notebook $workspace $notebook 'pilot'
Assert ($proof.runMode -eq 'pilot') 'Both documented root and actual notebook-specific exit-value shapes are supported'
$script:jobLocation = 'https://untrusted.invalid/jobs/instances/not-a-guid'
Assert-Throws { Run-Notebook $workspace $notebook 'pilot' } 'valid job ID'
$script:cancelled = $false
$script:respond = {
    param($Method, $Path, $Body)
    if ($Path.EndsWith('/cancel')) { $script:cancelled = $true; return @{status=202} }
    if ($Method -eq 'POST') { return @{headers=@{Location=@("https://untrusted.invalid/jobs/instances/$jobId"); 'Retry-After'=@('0')}} }
    return @{data=@{status=$(if ($script:cancelled) { 'Cancelled' } else { 'InProgress' })}}
}
$script:calls.Clear()
Assert-Throws { Run-Notebook $workspace $notebook 'pilot' 6>$null } 'its scoped job is now Cancelled'
Assert ($script:cancelled -and @($script:calls | Where-Object { $_ -eq "POST workspaces/$workspace/items/$notebook/jobs/instances/$jobId/cancel" }).Count -eq 1) 'A timed-out publication cancels only its owned notebook job without stopping shared chat capacity'
Assert-Throws { Send-Request 'GET' 'https://untrusted.invalid/' $null 'https://api.fabric.microsoft.com' } 'Unexpected authenticated request target'
Write-Host 'All offline Fabric orchestration checks passed.'
