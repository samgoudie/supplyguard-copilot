param([string]$Dotnet = 'dotnet', [switch]$SkipTests, [string]$SchedulerArtifactsPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if ([IO.Path]::IsPathRooted($Dotnet)) {
    $env:DOTNET_ROOT = Split-Path $Dotnet -Parent
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
}
Push-Location $root
try {
    & $Dotnet --list-sdks
    if ($LASTEXITCODE -ne 0) { throw 'A .NET 8 SDK is required. See README.' }
    Push-Location (Join-Path $root 'frontend')
    try {
        if (Test-Path 'package-lock.json') { npm ci --no-audit --no-fund } else { npm install --no-audit --no-fund }
        if ($LASTEXITCODE -ne 0) { throw 'Frontend dependency restore failed.' }
        npm run build
        if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed.' }
        if (-not $SkipTests) {
            npm test
            if ($LASTEXITCODE -ne 0) { throw 'Frontend summary/navigation tests failed.' }
        }
    } finally { Pop-Location }
    Copy-Item (Join-Path $root 'docs\architecture\supplyguard-architecture.svg') (Join-Path $root 'src\SupplyGuard.Api\wwwroot\architecture.svg') -Force
    $project = Join-Path $root 'src\SupplyGuard.Api\SupplyGuard.Api.csproj'
    & $Dotnet build $project --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'API build failed.' }
    $functionProject = Join-Path $root 'src\SupplyGuard.Functions\SupplyGuard.Functions.csproj'
    if (Test-Path $functionProject) {
        & $Dotnet build $functionProject --configuration Release --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Function build failed.' }
    }
    if ($SchedulerArtifactsPath) {
        $sdkVersion = & $Dotnet --version
        if ($LASTEXITCODE -ne 0 -or $sdkVersion -notmatch '^(\d+)\.' -or [int]$Matches[1] -lt 10) {
            throw 'The Scheduler build requires the .NET 10 SDK or newer.'
        }
        $schedulerProject = Join-Path $root 'src\SupplyGuard.Functions.Scheduler\SupplyGuard.Functions.Scheduler.csproj'
        & $Dotnet build $schedulerProject --configuration Release --artifacts-path $SchedulerArtifactsPath --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Scheduler Function build failed.' }
    }
    if (-not $SkipTests) {
        python -m unittest discover -s fabric -p 'test_*.py'
        if ($LASTEXITCODE -ne 0) { throw 'Fabric scenario model tests failed. Python 3 is required.' }
        & (Join-Path $root 'scripts\Test-FabricOrchestration.ps1')
        $tests = @(Get-ChildItem (Join-Path $root 'tests') -Recurse -Filter '*.csproj' -ErrorAction SilentlyContinue)
        if ($tests.Count -eq 0) { throw 'No test project found; cannot report validation complete.' }
        foreach ($test in $tests) {
            & $Dotnet test $test.FullName --configuration Release --nologo
            if ($LASTEXITCODE -ne 0) { throw "Tests failed: $($test.Name)" }
        }
    }
} finally { Pop-Location }
