[CmdletBinding()]
param([string]$BaseUri = 'http://127.0.0.1:5246')
$ErrorActionPreference = 'Stop'
if (([uri]$BaseUri).Host -notin @('localhost','127.0.0.1')) { throw 'Use an isolated local Replay app only.' }
function Assert([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw "FAILED: $Message" }
    Write-Output "PASS: $Message"
}
$workspace = Invoke-RestMethod "$BaseUri/api/workspace"
Assert ($workspace.runtime.profile -match 'Replay') 'Only local Replay verification'
$before = @($workspace.cases) | ConvertTo-Json -Depth 50 -Compress
$config = Invoke-RestMethod "$BaseUri/api/news/configuration"
Assert (!$config.available -and $config.topics.Count -eq 6) 'No live news connection or example feed is fabricated'
$request = @{topic='all';days=7}|ConvertTo-Json
$r = Invoke-WebRequest "$BaseUri/api/news/briefings" -Method Post -ContentType application/json -Body $request -SkipHttpErrorCheck
Assert ($r.StatusCode -eq 400) 'Missing same-origin header rejected'
$r = Invoke-WebRequest "$BaseUri/api/news/briefings" -Method Post -ContentType application/json -Body $request -Headers @{Origin='https://untrusted.invalid';'X-SupplyGuard-Request'='1'} -SkipHttpErrorCheck
Assert ($r.StatusCode -eq 400) 'Cross-origin paid-news request rejected'
$headers = @{Origin=$BaseUri;'X-SupplyGuard-Request'='1'}
$r = Invoke-WebRequest "$BaseUri/api/news/briefings" -Method Post -ContentType application/json -Body $request -Headers $headers -SkipHttpErrorCheck
Assert ($r.StatusCode -eq 503) 'Disconnected local news cannot make a paid call or return fallback stories'
Assert (($r.Headers['Cache-Control'] -join ',') -match 'no-store') 'Briefings are not shared or proxy cached'
$r = Invoke-WebRequest "$BaseUri/api/news/briefings" -Method Post -ContentType application/json -Body ((' '*40000)+$request) -Headers $headers -SkipHttpErrorCheck
Assert ($r.StatusCode -eq 413) 'Oversized news request rejected'
$after = @((Invoke-RestMethod "$BaseUri/api/workspace").cases)|ConvertTo-Json -Depth 50 -Compress
Assert ($before -ceq $after) 'News endpoints do not change case or approval records'
