param([string]$BaseUri = 'http://127.0.0.1:5189')
$ErrorActionPreference = 'Stop'
if (([uri]$BaseUri).Host -notin @('localhost', '127.0.0.1')) {
    throw 'Use isolated local Replay only; this script must not mutate a hosted workspace.'
}
function Assert([bool]$Condition, [string]$Description) {
    if (-not $Condition) { throw "FAILED: $Description" }
    Write-Output "PASS: $Description"
}
$workspace = Invoke-RestMethod "$BaseUri/api/workspace" -TimeoutSec 30
Assert ($workspace.runtime.profile -match 'Replay|Development|Local') 'Local Replay profile'
Assert (@($workspace.medicines).Count -eq 6) 'Six medicines'
$warnings = 0
foreach ($medicine in $workspace.medicines) {
    $outlook = $medicine.outlook
    Assert (@($outlook.history).Count -eq 26 -and @($outlook.forecast).Count -eq 26) "$($medicine.product.name): 26 history and 26 forecast weeks"
    Assert ($outlook.backtests[0].horizonWeeks -eq 6 -and $outlook.backtests[1].horizonWeeks -eq 8) "$($medicine.product.name): six/eight-week backtests"
    $stock = [decimal]$medicine.stock.onHand
    foreach ($week in $outlook.forecast) {
        $stock += [decimal]$week.plannedReceipts - [decimal]$week.demand
        Assert ([Math]::Abs($stock - [decimal]$week.netStock) -lt 0.15) "$($medicine.product.name) week $($week.week): conserved stock"
    }
    $shortage = $outlook.forecast | Where-Object netStock -le 0 | Select-Object -First 1
    if ($shortage.week -ge 6 -and $shortage.week -le 8) { $warnings++ }
    Write-Output "$($medicine.product.name): first shortfall week $($shortage.week); model errors $($outlook.backtests.modelWape -join ', ')%"
}
Assert ($warnings -gt 0) 'Portfolio demonstrates warnings in six-to-eight-week window'
$headers = @{ Origin = $BaseUri; 'X-SupplyGuard-Request' = '1' }
$case = Invoke-RestMethod "$BaseUri/api/cases" -Method Post -Headers $headers -ContentType 'application/json' -Body '{"scenario":"normal-shortage","medicineId":"MED-3178"}'
Assert ($case.product.code -eq 'MED-3178' -and $case.stock.onHand -eq 45) 'Current-stock case remains bound to selected Salbutamol'
Invoke-RestMethod "$BaseUri/api/cases/$($case.id)/investigate" -Method Post -Headers $headers -ContentType 'application/json' -Body (@{ version = $case.version } | ConvertTo-Json) | Out-Null
$end = [DateTime]::UtcNow.AddSeconds(60)
do {
    $item = (Invoke-RestMethod "$BaseUri/api/workspace").cases | Where-Object id -eq $case.id
    if ($item.status -notmatch 'investigat|queued|running') { break }
    Start-Sleep -Milliseconds 300
} while ([DateTime]::UtcNow -lt $end)
Assert ($item.status -eq 'awaitingApproval' -and -not $item.error) 'Existing investigation still completes without changing forecasting rules'
Assert ($item.forecast.daysUntilStockout -eq 3 -and $null -eq $item.receipt) 'Snapshot forecast is distinct; no automatic approval or execution'
