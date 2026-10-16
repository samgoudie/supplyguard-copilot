$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$session = Join-Path $root '.copilot-azure\sessions\def425ab-4ce0-4230-8d4f-4ce6801b751d'
$credential = Import-Clixml (Join-Path $session 'web-credential.dpapi.xml')
if ($credential -isnot [Security.SecureString]) { throw 'Expected a Windows-protected credential.' }
$secret = [System.Net.NetworkCredential]::new('', $credential).Password
$body = @{clientSecret=@{value=$secret}} | ConvertTo-Json -Compress
$pipeName = "supplyguard-secret-$([guid]::NewGuid().ToString('N'))"
$pipe = [IO.Pipes.NamedPipeServerStream]::new($pipeName, [IO.Pipes.PipeDirection]::Out, 1,
    [IO.Pipes.PipeTransmissionMode]::Byte, ([IO.Pipes.PipeOptions]::Asynchronous -bor [IO.Pipes.PipeOptions]::CurrentUserOnly))
try {
    $connection = $pipe.WaitForConnectionAsync()
    $arguments = @('deployment','group','create','-g','rg-supplyguard-dev-def4','-n','supplyguard-secret',
        '--template-file',"`"$(Join-Path $PSScriptRoot 'modules\seed-secret.bicep')`"",
        '--parameters',"@\\.\pipe\$pipeName",'--query','properties.provisioningState','--only-show-errors','-o','tsv')
    Add-Content (Join-Path $session 'deploy-audit.log') "$([DateTimeOffset]::UtcNow.ToString('o')) | az deployment group create supplyguard-secret via memory-only parameter pipe | started"
    $process = Start-Process -FilePath (Get-Command az).Source -ArgumentList $arguments -PassThru -NoNewWindow
    if (-not $connection.Wait([TimeSpan]::FromSeconds(90))) { throw 'Secret parameter pipe connection timed out.' }
    $writer = [IO.StreamWriter]::new($pipe, [Text.UTF8Encoding]::new($false))
    $writer.Write($body)
    $writer.Dispose()
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw 'Key Vault secret ARM deployment failed.' }
    Add-Content (Join-Path $session 'deploy-audit.log') "$([DateTimeOffset]::UtcNow.ToString('o')) | az deployment group create supplyguard-secret | succeeded"
} finally {
    $pipe.Dispose()
}
$secret = $null
$body = $null
Write-Output 'OIDC credential seeded into Key Vault; no credential output.'
