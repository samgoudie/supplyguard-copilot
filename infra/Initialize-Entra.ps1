$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$session = Join-Path $root '.copilot-azure\sessions\def425ab-4ce0-4230-8d4f-4ce6801b751d'
New-Item -ItemType Directory -Path $session -Force | Out-Null
$audit = Join-Path $session 'deploy-audit.log'
function Graph([string]$Method, [string]$Path, $Body = $null) {
    $parameters = @{
        Method = $Method
        Uri = "https://graph.microsoft.com/v1.0/$Path"
        Headers = @{ Authorization = "Bearer $script:token" }
        ContentType = 'application/json'
    }
    if ($null -ne $Body) { $parameters.Body = $Body | ConvertTo-Json -Depth 20 }
    Add-Content $audit "$([DateTimeOffset]::UtcNow.ToString('o')) | Graph $Method $Path | started"
    try {
        $result = Invoke-RestMethod @parameters
        Add-Content $audit "$([DateTimeOffset]::UtcNow.ToString('o')) | Graph $Method $Path | succeeded"
        return $result
    } catch {
        Add-Content $audit "$([DateTimeOffset]::UtcNow.ToString('o')) | Graph $Method $Path | failed"
        throw
    }
}
$script:token = az account get-access-token --resource-type ms-graph --query accessToken -o tsv
if ($LASTEXITCODE -ne 0) { throw 'Graph token acquisition failed.' }
$registrations = @{}
foreach ($kind in @('Web','Workflow')) {
    $name = "SupplyGuard Copilot $kind def4"
    $existing = Graph GET "applications?`$filter=displayName eq '$name'&`$select=id,appId,displayName"
    if ($existing.value.Count -gt 1) { throw "Ambiguous app registration: $name" }
    $application = $existing.value | Select-Object -First 1
    if (-not $application) {
        $body = @{ displayName=$name; signInAudience='AzureADMyOrg' }
        if ($kind -eq 'Web') {
            $body.web = @{ redirectUris=@('https://app-supplyguard-dev-def4.azurewebsites.net/signin-oidc'); logoutUrl='https://app-supplyguard-dev-def4.azurewebsites.net/signout-callback-oidc' }
        }
        $application = Graph POST 'applications' $body
    }
    Graph PATCH "applications/$($application.id)" @{
        identifierUris=@("api://$($application.appId)")
        api=@{ requestedAccessTokenVersion=1 }
    } | Out-Null
    $servicePrincipals = Graph GET "servicePrincipals?`$filter=appId eq '$($application.appId)'&`$select=id,appId"
    if ($servicePrincipals.value.Count -eq 0) {
        Graph POST 'servicePrincipals' @{appId=$application.appId} | Out-Null
    }
    $registrations[$kind] = $application
}
$cache = Join-Path $session 'web-credential.dpapi.xml'
if (-not (Test-Path $cache)) {
    $secret = Graph POST "applications/$($registrations.Web.id)/addPassword" @{
        passwordCredential=@{displayName='SupplyGuard capstone';endDateTime=[DateTimeOffset]::UtcNow.AddMonths(3).ToString('o')}
    }
    ConvertTo-SecureString $secret.secretText -AsPlainText -Force | Export-Clixml $cache
    $secret = $null
}
$registrationFile = Join-Path $session 'entra-registrations.json'
@{
    webObjectId=$registrations.Web.id
    webClientId=$registrations.Web.appId
    functionObjectId=$registrations.Workflow.id
    functionClientId=$registrations.Workflow.appId
    apiAudience="api://$($registrations.Web.appId)"
    functionAudience="api://$($registrations.Workflow.appId)"
} | ConvertTo-Json | Set-Content $registrationFile
Write-Output 'Entra registrations ready; credential cached using current-user Windows encryption. No credential output.'
