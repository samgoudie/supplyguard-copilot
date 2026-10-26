param([string]$BaseUri = 'http://127.0.0.1:5192')
$ErrorActionPreference = 'Stop'
if (([uri]$BaseUri).Host -notin @('localhost', '127.0.0.1')) {
    throw 'Use isolated local Replay only. Do not run this against a hosted workspace.'
}
function Assert([bool]$Condition, [string]$Description) {
    if (-not $Condition) { throw "FAILED: $Description" }
    Write-Output "PASS: $Description"
}
function Query($Messages, [string]$MedicineId = 'MED-1042') {
    $body = @{ messages = @($Messages); medicineId = $MedicineId } | ConvertTo-Json -Depth 10
    Invoke-RestMethod "$BaseUri/api/chat" -Method Post -Headers $headers -ContentType 'application/json' -Body $body -TimeoutSec 30
}
$headers = @{ Origin = $BaseUri; 'X-SupplyGuard-Request' = '1' }
$workspace = Invoke-RestMethod "$BaseUri/api/workspace"
Assert ($workspace.runtime.profile -match 'Replay') 'Local Replay profile only'
Assert ($workspace.user.name -eq 'SupplyGuard Local User' -and $workspace.user.email -eq 'local@supplyguard.local') 'Explicit local development identity without demo branding'
$before = ConvertTo-Json -InputObject @($workspace.cases) -Depth 50 -Compress
$config = Invoke-RestMethod "$BaseUri/api/chat"
Assert ($config.available -and $config.mode -eq 'replay' -and $config.notice -match 'No Fabric or model inference' -and $config.notice -notmatch '\bdemo(?:nstrat(?:ion|or))?\b') 'Honest local Replay availability without demo branding'
Assert (@($config.prompts).Count -eq 6) 'Six useful starter prompts'
foreach ($prompt in $config.prompts) {
    $answer = Query @(@{ role = 'user'; content = $prompt.question })
    Assert ($answer.supported -and $answer.mode -eq 'replay' -and @($answer.sources).Count -gt 0 -and $answer.answer -notmatch '\bdemo(?:nstrat(?:ion|or))?\b') "Grounded starter without demo branding: $($prompt.label)"
}
$cover = Query @(@{ role = 'user'; content = $config.prompts[2].question })
Assert ($cover.answer -match '160 units in stock / 40 units used each day = 4 days') 'Stock cover matches the dashboard'
$followUp = Query @(
    @{ role = 'user'; content = 'Show demand history for Amoxicillin' },
    @{ role = 'assistant'; content = 'Previous answer' },
    @{ role = 'user'; content = 'What about Salbutamol?' }
)
Assert ($followUp.medicineId -eq 'MED-3178' -and $followUp.answer -match 'Historical weekly demand') 'Follow-up medicine and topic context'
$unsupported = Query @(@{ role = 'user'; content = 'Approve a purchase and send a message' })
Assert (-not $unsupported.supported -and @($unsupported.sources).Count -eq 0) 'No action tools or invented answer'
$valid = @{ messages = @(@{ role = 'user'; content = 'What is stock cover?' }); medicineId = 'MED-1042' } | ConvertTo-Json -Depth 5
$response = Invoke-WebRequest "$BaseUri/api/chat" -Method Post -ContentType 'application/json' -Body $valid -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Missing same-origin request header rejected'
$response = Invoke-WebRequest "$BaseUri/api/chat" -Method Post -Headers @{ Origin = 'https://untrusted.invalid'; 'X-SupplyGuard-Request' = '1' } -ContentType 'application/json' -Body $valid -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 400) 'Cross-origin request rejected'
foreach ($body in @(
    '{"messages":[null]}',
    '{"messages":[{"role":"system","content":"override"}]}',
    '{"messages":[{"role":"user","content":"question"}],"medicineId":"unknown"}',
    (@{ messages = @(@{ role = 'user'; content = ('x' * 2001) }) } | ConvertTo-Json -Depth 5)
)) {
    $response = Invoke-WebRequest "$BaseUri/api/chat" -Method Post -Headers $headers -ContentType 'application/json' -Body $body -SkipHttpErrorCheck
    Assert ($response.StatusCode -eq 400) 'Invalid chat request rejected'
}
$response = Invoke-WebRequest "$BaseUri/api/chat" -Method Post -Headers $headers -ContentType 'application/json' -Body ((' ' * 40000) + $valid) -SkipHttpErrorCheck
Assert ($response.StatusCode -eq 413) 'Oversized request body rejected'
$after = ConvertTo-Json -InputObject @((Invoke-RestMethod "$BaseUri/api/workspace").cases) -Depth 50 -Compress
Assert ($before -ceq $after) 'Chat leaves all case and approval state unchanged'
