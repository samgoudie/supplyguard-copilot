[CmdletBinding()]
param(
    [string]$BaseUri = 'http://127.0.0.1:5262',
    [switch]$Historical,
    [string]$FixtureDirectory
)
$ErrorActionPreference = 'Stop'
if (([uri]$BaseUri).Host -notin @('localhost', '127.0.0.1')) { throw 'Use an isolated local fixture app only.' }
function Assert([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw "FAILED: $Message" }
    Write-Output "PASS: $Message"
}
function Post([string]$Path, $Body) {
    Invoke-WebRequest "$BaseUri$Path" -Method Post -ContentType application/json `
        -Headers @{ Origin = $BaseUri; 'X-SupplyGuard-Request' = '1' } `
        -Body ($Body | ConvertTo-Json -Depth 10 -Compress) -SkipHttpErrorCheck
}
$history = Invoke-RestMethod "$BaseUri/api/workspace/history"
Assert ($history.runtime.profile -match 'Replay' -and $history.dataSource.provider -eq 'LocalFixture') 'Explicit local fixture, not a hosted Fabric execution'
Assert ($history.readOnly -eq $true -and $history.medicines.Count -eq 50) 'Explicit historical endpoint provides a complete read-only snapshot'
$before = @($history.cases) | ConvertTo-Json -Depth 60 -Compress
$current = Invoke-WebRequest "$BaseUri/api/workspace" -SkipHttpErrorCheck
if ($Historical) {
    Assert ($current.StatusCode -eq 200) 'Old verified synthetic observations do not expire'
    Assert ($history.dataSource.health -eq 'historical') 'Explicit history remains a read-only view, not an expired dataset'
    $snapshot = $current.Content | ConvertFrom-Json
    Assert (([DateTimeOffset]$snapshot.dataSource.observedAt) -lt [DateTimeOffset]::UtcNow.AddDays(-1)) 'The normal endpoint really accepted an old snapshot'
    Assert ($snapshot.dataSource.observedAt -eq $history.dataSource.observedAt) 'The original observation date is preserved rather than restamped'
    if ($FixtureDirectory) {
        $manifest = Get-Content (Join-Path $FixtureDirectory 'latest.json') -Raw | ConvertFrom-Json
        if ($manifest.blobName -notmatch '^release-sg-[0-9a-f]{24}\.json$') { throw 'Unsafe fixture name.' }
        $file = Join-Path (Resolve-Path $FixtureDirectory).Path $manifest.blobName
        $bytes = [IO.File]::ReadAllBytes($file)
        try {
            [IO.File]::WriteAllBytes($file, [byte[]]($bytes + [byte]10))
            $damaged = Invoke-WebRequest "$BaseUri/api/workspace/history" -SkipHttpErrorCheck
            Assert ($damaged.StatusCode -eq 503) 'Historical mode never serves corrupted evidence or a cached success fallback'
            $damagedCurrent = Invoke-WebRequest "$BaseUri/api/workspace" -SkipHttpErrorCheck
            Assert ($damagedCurrent.StatusCode -eq 503) 'Non-expiring snapshots still reject corrupted content'
        } finally { [IO.File]::WriteAllBytes($file, $bytes) }
    }
    $after = @((Invoke-RestMethod "$BaseUri/api/workspace/history").cases) | ConvertTo-Json -Depth 60 -Compress
    Assert ($before -ceq $after) 'Read-only and integrity checks leave the isolated case ledger unchanged'
}
Assert ($current.StatusCode -eq 200) 'The full planning schema is accepted by the strict verified-snapshot reader'
$workspace = $current.Content | ConvertFrom-Json
Assert (!$workspace.readOnly) 'Current workspace is explicitly actionable rather than historical'
$stable = $early = $urgent = $shortage = 0
foreach ($medicine in $workspace.medicines) {
    $first = @($medicine.outlook.forecast | Where-Object netStock -le 0 | Select-Object -First 1)
    if ($medicine.stock.onHand -eq 0) { $shortage++ }
    elseif (!$first.Count) { $stable++ }
    elseif ($first[0].week -le 3) { $urgent++ }
    elseif ($first[0].week -in 6, 7, 8) { $early++ }
    else { throw 'A generated risk missed the specified warning window.' }
}
Assert ($stable -eq 35 -and $early -eq 10 -and $urgent -eq 3 -and $shortage -eq 2) 'Actual stock/forecast outputs meet the 35 stable, 10 early, 3 urgent and 2 existing-shortage mix'
$medicine = $workspace.medicines | Where-Object { $_.planning.signals.kind -contains 'manufacturer-notice' } | Select-Object -First 1
$wrong = Post '/api/cases' @{ scenario = 'fabric-scenario'; medicineId = $medicine.id; datasetReleaseId = 'outdated-release' }
Assert ($wrong.StatusCode -eq 409) 'Case creation remains bound to the displayed dataset release'
$created = Post '/api/cases' @{ scenario = 'fabric-scenario'; medicineId = $medicine.id; datasetReleaseId = $workspace.dataSource.releaseId }
Assert ($created.StatusCode -eq 200) 'A local draft case pins the current prospective source'
$case = $created.Content | ConvertFrom-Json
$start = Post "/api/cases/$($case.id)/investigate" @{ version = $case.version }
Assert ($start.StatusCode -eq 202) 'Local Replay investigation accepts the source-bound draft'
for ($attempt = 0; $attempt -lt 20; $attempt++) {
    Start-Sleep -Milliseconds 250
    $case = (Invoke-RestMethod "$BaseUri/api/workspace").cases | Where-Object id -eq $case.id
    if ($case.status -notin 'open', 'investigating') { break }
}
$expected = @($medicine.outlook.forecast | Where-Object netStock -le 0 | Select-Object -First 1)[0].week * 7
Assert ($case.status -in 'awaitingApproval', 'escalated') 'The isolated investigation completes without external actions'
Assert ($case.forecast.daysUntilStockout -eq $expected) 'Dashboard and case investigation use the same receipt-aware shortfall horizon'
Assert ($case.forecast.method -match 'receipt-aware' -and $null -eq $case.receipt) 'Draft investigation does not approve or record an intervention'
$answer = Post '/api/chat' @{ medicineId = $medicine.id; messages = @(@{ role = 'user'; content = 'What is the stock cover?' }) }
Assert ($answer.StatusCode -eq 200 -and ($answer.Content | ConvertFrom-Json).medicineId -eq $medicine.id) 'Local chat uses the selected new dataset rather than the six-medicine catalogue'
