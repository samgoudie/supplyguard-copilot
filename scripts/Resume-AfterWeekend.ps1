[CmdletBinding()]
param(
    [string]$AzureConfigDirectory = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) '.azure-capstone-auth')
)

$ErrorActionPreference = 'Stop'
if (!(Test-Path $AzureConfigDirectory -PathType Container)) {
    throw "Azure CLI profile not found: $AzureConfigDirectory. Supply -AzureConfigDirectory for a signed-in profile."
}
$env:AZURE_CONFIG_DIR = $AzureConfigDirectory
$subscription = '837e8181-490b-4b26-88de-1e3a895924e0'
$group = 'rg-supplyguard-dev-def4'

function Invoke-Azure {
    param([string[]]$Arguments)
    $result = & az @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Azure CLI failed: az $($Arguments -join ' ')" }
    return $result
}

$account = Invoke-Azure @('account', 'show', '--subscription', $subscription, '-o', 'json') | ConvertFrom-Json
if ($account.tenantId -ne 'b1687307-eff6-4c06-98a5-b11dd5b1c503') {
    throw 'Unexpected Azure tenant. Sign in to the original SupplyGuard directory.'
}

Write-Host 'Restoring SQL to Standard S0 and its original 250 GB maximum size...'
Invoke-Azure @('sql', 'db', 'update', '--subscription', $subscription, '-g', $group,
    '-s', 'sql-supplyguard-dev-def4', '-n', 'SupplyGuard',
    '--edition', 'Standard', '--service-objective', 'S0', '--max-size', '250GB', '-o', 'none')
$database = Invoke-Azure @('sql', 'db', 'show', '--subscription', $subscription, '-g', $group,
    '-s', 'sql-supplyguard-dev-def4', '-n', 'SupplyGuard', '-o', 'json') | ConvertFrom-Json
if ($database.status -ne 'Online' -or $database.currentServiceObjectiveName -ne 'S0' -or
    $database.maxSizeBytes -ne 268435456000) {
    throw 'SQL has not reached the original Online/S0/250 GB configuration. Applications remain stopped.'
}

Write-Host 'Starting the workflow and web application...'
Invoke-Azure @('functionapp', 'start', '--subscription', $subscription, '-g', $group, '-n', 'func-supplyguard-dev-def4')
Invoke-Azure @('webapp', 'start', '--subscription', $subscription, '-g', $group, '-n', 'app-supplyguard-dev-def4')

$url = 'https://app-supplyguard-dev-def4.azurewebsites.net'
$healthy = $false
for ($attempt = 1; $attempt -le 12; $attempt++) {
    try {
        $response = Invoke-WebRequest "$url/healthz" -TimeoutSec 30
        if ($response.StatusCode -eq 200) { $healthy = $true; break }
    }
    catch {
        Write-Warning "Liveness attempt $attempt failed: $($_.Exception.Message)"
    }
    Start-Sleep -Seconds 10
}
if (!$healthy) { throw "Applications started but liveness is unconfirmed. Inspect $url before continuing." }
$anonymous = Invoke-WebRequest "$url/api/workspace" -SkipHttpErrorCheck -TimeoutSec 30
if ($anonymous.StatusCode -ne 401) { throw "Unexpected anonymous workspace status: $($anonymous.StatusCode)" }
Write-Host "Liveness confirmed and anonymous access denied. Open $url and sign in to verify the workspace and saved cases."
