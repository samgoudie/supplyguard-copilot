param(
    [string]$BaseUri = 'http://localhost:5080',
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\artifacts\local-validation')
)
$ErrorActionPreference = 'Stop'
if (([uri]$BaseUri).Host -notin @('localhost','127.0.0.1')) {
    throw 'This script is for the explicit local Replay profile only; do not bypass Azure sign-in.'
}
$headers = @{ 'X-SupplyGuard-Request' = '1'; 'Origin' = $BaseUri }
function Invoke-Api([string]$Path, [object]$Body=$null) {
    if ($null -eq $Body) { return Invoke-RestMethod "$BaseUri$Path" -TimeoutSec 30 }
    return Invoke-RestMethod "$BaseUri$Path" -Method Post -Headers $headers -ContentType 'application/json' -Body ($Body | ConvertTo-Json -Depth 20) -TimeoutSec 90
}
function Assert([bool]$Condition, [string]$Description) {
    if (-not $Condition) { throw "FAILED: $Description" }
    Write-Output "PASS: $Description"
}
function Get-Case([string]$Id) {
    return (Invoke-Api '/api/workspace').cases | Where-Object id -eq $Id | Select-Object -First 1
}
function Wait-Investigation([string]$Id) {
    $end = [datetime]::UtcNow.AddSeconds(120)
    do {
        $case = Get-Case $Id
        if ($case.status -notmatch 'running|queued|investigat') { return $case }
        Start-Sleep -Milliseconds 500
    } while ([datetime]::UtcNow -lt $end)
    throw "Investigation timed out: $Id"
}
function Assert-Denied([string]$Path, [object]$Body, [string]$Description) {
    $status = $null
    try {
        Invoke-Api $Path $Body | Out-Null
    } catch {
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode } else { throw }
    }
    Assert ($status -in @(400,403,409,422)) "$Description (HTTP $status)"
}
$workspace = Invoke-Api '/api/workspace'
Assert ($workspace.runtime.profile -match 'Replay|Development|Local') 'Explicit local/replay runtime is disclosed'
Assert (@($workspace.scenarios).Count -ge 4) 'Four source scenarios available'
$scenarioMedicines = @{
    'normal-shortage' = 'MED-1042'
    'stale-supplier' = 'MED-2057'
    'incompatible-formulation' = 'MED-4289'
    'no-alternative' = 'MED-5391'
}
$results = [System.Collections.Generic.List[object]]::new()
foreach ($scenario in @('normal-shortage','stale-supplier','incompatible-formulation','no-alternative')) {
    $case = Invoke-Api '/api/cases' @{ scenario = $scenario; medicineId = $scenarioMedicines[$scenario] }
    Assert ($case.evidence.Count -gt 0) "$scenario persists source evidence before investigation"
    Assert ($null -eq $case.proposal) "$scenario does not fabricate a proposal at creation"
    Invoke-Api "/api/cases/$($case.id)/investigate" @{ version=$case.version } | Out-Null
    $case = Wait-Investigation $case.id
    Assert (-not $case.error) "$scenario investigation has no hidden runtime failure"
    $results.Add($case)
    if ($scenario -eq 'normal-shortage') {
        Assert ($null -ne $case.proposal) 'Normal scenario produces proposal'
        Assert (@($case.specialists | Where-Object status -match 'complet').Count -eq 5) 'All five specialist outputs exist'
        $names = @($case.specialists.name)
        Assert (@('Prediction','Criticality','Sourcing','Allocation','Communication' | Where-Object { $_ -notin $names }).Count -eq 0) 'Specialist names match the browser contract'
        Assert ($null -ne $case.communication.english -and $null -ne $case.communication.norwegian) 'Both language drafts exist'
        $allocated = ($case.allocation | Measure-Object allocated -Sum).Sum
        $supply = ($case.candidates | Where-Object eligible | Measure-Object availableUnits -Sum).Sum
        Assert ($allocated -le ($case.stock.onHand + $supply)) 'Allocation does not exceed known supply'
        Assert-Denied "/api/cases/$($case.id)/execute" @{version=$case.version;proposalHash=$case.proposal.hash} 'Unapproved execution rejected'
        Assert-Denied "/api/cases/$($case.id)/decision" @{version=$case.version;proposalHash='tampered';decision='approve';note='Synthetic smoke test'} 'Tampered proposal hash rejected'
        $case = Invoke-Api "/api/cases/$($case.id)/decision" @{version=$case.version;proposalHash=$case.proposal.hash;decision='approve';note='Synthetic fixture reviewed; no clinical endorsement.'}
        $case = Invoke-Api "/api/cases/$($case.id)/execute" @{version=$case.version;proposalHash=$case.proposal.hash}
        Assert ($case.receipt.simulated -eq $true) 'Approved execution produces explicitly simulated receipt'
        $receiptId = $case.receipt.id
        $again = Invoke-Api "/api/cases/$($case.id)/execute" @{version=$case.version;proposalHash=$case.proposal.hash}
        Assert ($again.receipt.id -eq $receiptId) 'Repeat execution is idempotent'
        $results.Add($case)
    }
    if ($scenario -eq 'no-alternative') {
        Assert ($case.status -match 'escalat|review|block|incomplete') 'No-alternative case explicitly escalates'
        Assert ($null -eq $case.proposal -and @($case.candidates | Where-Object eligible).Count -eq 0) 'No-alternative case cannot fabricate an actionable proposal'
    }
    if ($scenario -in @('stale-supplier','incompatible-formulation')) {
        Assert (@($case.candidates | Where-Object { -not $_.eligible }).Count -gt 0) "$scenario exposes rejected evidence"
        Assert ($null -eq $case.proposal) "$scenario cannot produce an actionable proposal from rejected evidence"
    }
    if ($scenario -eq 'stale-supplier') {
        $status = $null
        try {
            Invoke-Api '/api/cases' @{ scenario = 'incompatible-formulation'; medicineId = $scenarioMedicines[$scenario] } | Out-Null
        } catch {
            if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode } else { throw }
        }
        Assert ($status -eq 409) 'A second current case for the same medicine is rejected'
    }
}
$case = Invoke-Api '/api/cases' @{scenario='normal-shortage'; medicineId=$scenarioMedicines['normal-shortage']}
Invoke-Api "/api/cases/$($case.id)/investigate" @{version=$case.version} | Out-Null
$case = Wait-Investigation $case.id
$case = Invoke-Api "/api/cases/$($case.id)/decision" @{version=$case.version;proposalHash=$case.proposal.hash;decision='approve';note='Synthetic invalidation fixture'}
$oldHash = $case.proposal.hash
$case = Invoke-Api "/api/cases/$($case.id)/invalidate" @{version=$case.version}
Assert-Denied "/api/cases/$($case.id)/execute" @{version=$case.version;proposalHash=$oldHash} 'Changed source invalidates old approval'
Assert (@($case.specialists | Where-Object {
    $_.status -ne 'queued' -or $_.executionMode -ne 'Not run' -or $null -ne $_.model -or
    $null -ne $_.toolsUsed -or $null -ne $_.metrics
}).Count -eq 0) 'Invalidation clears previous specialist execution metadata'
Assert ($case.metrics.modelCalls -eq 0 -and $case.metrics.toolCalls -eq 0) 'Invalidation clears previous run counters'
$results.Add($case)
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$summary = @{profile=$workspace.runtime.profile;runAt=[datetime]::UtcNow.ToString('o');isSynthetic=$true;cases=$results;note='Local Replay engineering validation only. Not live model evaluation or clinical assurance.'}
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'journeys.json'), ($summary | ConvertTo-Json -Depth 40))
Write-Output "Local journey evidence: $([IO.Path]::GetFullPath($OutputDirectory))"
