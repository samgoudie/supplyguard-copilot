param(
    [string]$Dotnet = 'dotnet',
    [int]$Port = 11433,
    [switch]$AcceptSqlServerEula
)

$ErrorActionPreference = 'Stop'
if (-not $AcceptSqlServerEula) {
    throw 'SQL Server requires acceptance of its licence terms. Review https://aka.ms/useterms and pass -AcceptSqlServerEula.'
}
if ($Port -lt 1 -or $Port -gt 65535) { throw 'The SQL test port must be between 1 and 65535.' }
if (Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue) {
    throw "SQL test port $Port is already in use."
}

$root = Split-Path $PSScriptRoot -Parent
$name = 'supplyguard-sql-test-' + [guid]::NewGuid().ToString('N')
$previousPassword = $env:MSSQL_SA_PASSWORD
$previousConnection = $env:SUPPLYGUARD_TEST_SQL_CONNECTION
$previousDotnetRoot = $env:DOTNET_ROOT
$previousPath = $env:PATH
$created = $false
try {
    $env:MSSQL_SA_PASSWORD = 'Aa1!' + [guid]::NewGuid().ToString('N')
    if ([IO.Path]::IsPathRooted($Dotnet)) {
        $env:DOTNET_ROOT = Split-Path $Dotnet -Parent
        $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    }
    docker run -d --name $name -p "127.0.0.1:${Port}:1433" -e ACCEPT_EULA=Y -e MSSQL_PID=Developer `
        --env MSSQL_SA_PASSWORD mcr.microsoft.com/mssql/server:2022-latest | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not start the disposable SQL Server container.' }
    $created = $true
    $ready = $false
    for ($i = 0; $i -lt 90; $i++) {
        $logs = docker logs $name 2>&1 | Out-String
        if ($logs -match 'SQL Server is now ready for client connections') { $ready = $true; break }
        Start-Sleep -Seconds 2
    }
    if (-not $ready) { throw 'SQL Server did not become ready within three minutes.' }
    $env:SUPPLYGUARD_TEST_SQL_CONNECTION =
        "Server=127.0.0.1,$Port;Database=master;User ID=sa;Password=$env:MSSQL_SA_PASSWORD;Encrypt=True;TrustServerCertificate=True;Connect Timeout=10"
    & $Dotnet test (Join-Path $root 'tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj') `
        --configuration Release --no-restore --filter 'FullyQualifiedName~WorkflowOwnershipSqlTests' --nologo
    if ($LASTEXITCODE -ne 0) { throw 'SQL workflow ownership tests failed.' }
}
finally {
    $env:MSSQL_SA_PASSWORD = $previousPassword
    $env:SUPPLYGUARD_TEST_SQL_CONNECTION = $previousConnection
    $env:DOTNET_ROOT = $previousDotnetRoot
    $env:PATH = $previousPath
    if ($created) {
        docker stop $name | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not stop SQL test container $name; clean it up manually." }
        docker rm $name | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not remove SQL test container $name; clean it up manually." }
    }
}
