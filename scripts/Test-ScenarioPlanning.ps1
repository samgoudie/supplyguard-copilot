[CmdletBinding()]
param([string]$BaseUri = 'http://127.0.0.1:5221')
$ErrorActionPreference = 'Stop'
if (([uri]$BaseUri).Host -notin @('localhost','127.0.0.1')) { throw 'Use an isolated local Replay app only.' }
function Assert([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw "FAILED: $Message" }
    Write-Output "PASS: $Message"
}
$workspace = Invoke-RestMethod "$BaseUri/api/workspace"
Assert ($workspace.runtime.profile -match 'Replay') 'Only local Replay verification'
$before = @($workspace.cases) | ConvertTo-Json -Depth 50 -Compress
$config = Invoke-RestMethod "$BaseUri/api/scenario-runs/configuration"
Assert (!$config.available -and !$config.historyAvailable -and $config.notice -match 'not connected') 'No hosted Fabric connection or fallback is fabricated'
$headers = @{ Origin=$BaseUri; 'X-SupplyGuard-Request'='1' }
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs/preflight" -Method Post -Body '{}' -ContentType 'application/json' -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Managed-identity preflight also requires the same-origin header'
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs/preflight" -Method Post -Body '{}' -ContentType 'application/json' -Headers $headers -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 503) 'Unconfigured preflight cannot start compute or claim a connection'
$request = @{
    runId=('a'*32); name='Local boundary check'; preset='cyber-outage'; medicineIds=@('MED-1042')
    baselineReleaseId=('sg-'+('b'*24)); baselineSha256=('c'*64); startDay=1; durationDays=30
    demandIncreasePercent=0; receiptReductionPercent=100; recovery='lost'; computeConsent=$true
} | ConvertTo-Json -Depth 5
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs" -Method Post -Body $request -ContentType 'application/json' -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Missing same-origin header rejected'
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs" -Method Post -Body $request -ContentType 'application/json' -Headers @{Origin='https://untrusted.invalid';'X-SupplyGuard-Request'='1'} -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Cross-origin submission rejected'
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs" -Method Post -Body $request -ContentType 'application/json' -Headers $headers -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 503) 'Disconnected runner cannot accept a paid run'
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs" -Method Post -Body ((' '*40000)+$request) -ContentType 'application/json' -Headers $headers -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 413) 'Oversized run request rejected'
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs/not-an-id" -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Invalid run path rejected'
$response = Invoke-WebRequest "$BaseUri/api/scenario-runs" -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 503) 'Unavailable persisted history is explicit, not an empty success'
$after = @((Invoke-RestMethod "$BaseUri/api/workspace").cases) | ConvertTo-Json -Depth 50 -Compress
Assert ($before -ceq $after) 'Scenario boundary checks do not change case or approval data'
