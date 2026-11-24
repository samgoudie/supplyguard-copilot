param([string]$Dotnet = 'dotnet')

$ErrorActionPreference = 'Stop'
if (Get-NetTCPConnection -State Listen -LocalPort 10000 -ErrorAction SilentlyContinue) {
    throw 'Azurite test port 10000 is already in use.'
}

$root = Split-Path $PSScriptRoot -Parent
$name = 'supplyguard-azurite-test-' + [guid]::NewGuid().ToString('N')
$previousEnabled = $env:SUPPLYGUARD_TEST_AZURITE
$previousDotnetRoot = $env:DOTNET_ROOT
$previousPath = $env:PATH
$created = $false
try {
    if ([IO.Path]::IsPathRooted($Dotnet)) {
        $env:DOTNET_ROOT = Split-Path $Dotnet -Parent
        $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    }
    docker run -d --name $name -p '127.0.0.1:10000:10000' `
        mcr.microsoft.com/azure-storage/azurite:latest azurite --blobHost 0.0.0.0 --skipApiVersionCheck | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not start the disposable Azurite container.' }
    $created = $true
    $ready = $false
    for ($i = 0; $i -lt 30; $i++) {
        $client = [System.Net.Sockets.TcpClient]::new()
        try {
            $client.Connect('127.0.0.1', 10000)
            $ready = $true
            break
        }
        catch { Start-Sleep -Seconds 1 }
        finally { $client.Dispose() }
    }
    if (-not $ready) { throw 'Azurite did not become ready within 30 seconds.' }
    $env:SUPPLYGUARD_TEST_AZURITE = '1'
    & $Dotnet test (Join-Path $root 'tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj') `
        --configuration Release --no-restore --filter 'FullyQualifiedName~ScenarioPlanningTests' --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Scenario ownership tests failed.' }
}
finally {
    $env:SUPPLYGUARD_TEST_AZURITE = $previousEnabled
    $env:DOTNET_ROOT = $previousDotnetRoot
    $env:PATH = $previousPath
    if ($created) {
        docker stop $name | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not stop Azurite test container $name; clean it up manually." }
        docker rm $name | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not remove Azurite test container $name; clean it up manually." }
    }
}
