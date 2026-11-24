#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Administrator,
    [Parameter(Mandatory)][guid]$PublisherObjectId,
    [string]$AsOf = [DateTime]::UtcNow.ToString('yyyy-MM-dd'),
    [switch]$Execute,
    [switch]$Resume,
    [switch]$ProvisionOnly,
    [switch]$CapacityBillingVerified,
    [switch]$AutomaticRefresh,
    [switch]$PreserveActiveCapacity,
    [switch]$ExistingOnly
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot -Parent
$subscription = '837e8181-490b-4b26-88de-1e3a895924e0'
$tenant = 'b1687307-eff6-4c06-98a5-b11dd5b1c503'
$group = 'rg-supplyguard-dev-def4'
$capacityName = 'fabsgdevdef4'
$capacityId = "/subscriptions/$subscription/resourceGroups/$group/providers/Microsoft.Fabric/capacities/$capacityName"
$lakeId = "/subscriptions/$subscription/resourceGroups/$group/providers/Microsoft.Storage/storageAccounts/stsglakedevdef4"
$fabricBase = 'https://api.fabric.microsoft.com/v1/'
$outputFolder = Join-Path $root '.artifacts\fabric'
$null = New-Item -ItemType Directory -Path $outputFolder -Force
$statePath = Join-Path $outputFolder ("run-"+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfff')+'.json')
$state = [ordered]@{ startedAt=[DateTime]::UtcNow.ToString('o'); asOf=$AsOf; capacityResourceId=$capacityId }
$tokenCache = @{}
$capacityMayExist = $false
$initiallyActive = $false

function Save-State {
    $state | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $statePath -Encoding utf8NoBOM
}

function Assert-CurrentPublicationPlan([string]$Content, [string]$ExpectedSourceHash) {
    $current = ($Content -split '(?m)^---[ \t]*\r?$', 2)[0]
    if ($current -notmatch '(?m)^Status: Validated[ \t]*\r?$') {
        throw 'The current publication phase must be Validated; historical approvals cannot authorise a new publication.'
    }
    $validatedHash = [regex]::Match($current, '(?m)^Publication source hash: ([0-9a-f]{64})[ \t]*\r?$').Groups[1].Value
    if ($validatedHash -cne $ExpectedSourceHash) {
        throw 'The current publication plan must validate the exact generator source hash before execution.'
    }
}

function Get-Token([string]$Resource) {
    if (!$tokenCache.ContainsKey($Resource) -or $tokenCache[$Resource].expires -lt [DateTimeOffset]::UtcNow.AddMinutes(5)) {
        $raw = az account get-access-token --resource $Resource --tenant $tenant -o json --only-show-errors
        if ($LASTEXITCODE -ne 0) { throw "Cannot acquire an access token for $Resource." }
        $value = $raw | ConvertFrom-Json
        $tokenCache[$Resource] = @{ token=$value.accessToken; expires=[DateTimeOffset]::FromUnixTimeSeconds([long]$value.expires_on) }
    }
    return $tokenCache[$Resource].token
}

function Send-Request([string]$Method, [string]$Url, $Body, [string]$Audience, [int[]]$Allowed = @(200,201,202,204)) {
    $uri = [uri]$Url
    $expectedHost = if ($Audience -eq 'https://api.fabric.microsoft.com') { 'api.fabric.microsoft.com' } else { 'management.azure.com' }
    if ($uri.Scheme -ne 'https' -or $uri.Host -ne $expectedHost) { throw "Unexpected authenticated request target: $($uri.Host)." }
    for ($attempt=0; $attempt -lt 5; $attempt++) {
        $args = @{
            Method=$Method; Uri=$Url; Headers=@{Authorization="Bearer $(Get-Token $Audience)"}
            SkipHttpErrorCheck=$true; TimeoutSec=120
        }
        if ($null -ne $Body) { $args.Body=$Body | ConvertTo-Json -Depth 80 -Compress; $args.ContentType='application/json' }
        $response = Invoke-WebRequest @args
        if ([int]$response.StatusCode -eq 429) {
            $wait = if ($response.Headers['Retry-After']) { [int]$response.Headers['Retry-After'][0] } else { 30 }
            Start-Sleep -Seconds ([Math]::Min(120, [Math]::Max(1,$wait)))
            continue
        }
        if ([int]$response.StatusCode -notin $Allowed) {
            throw "$Method $Url returned HTTP $($response.StatusCode): $($response.Content)"
        }
        $content = if ($response.Content) { $response.Content | ConvertFrom-Json -AsHashtable } else { $null }
        return @{status=[int]$response.StatusCode; headers=$response.Headers; data=$content}
    }
    throw "Rate-limit retries exhausted for $Method $Url."
}

function Invoke-Fabric([string]$Method, [string]$Path, $Body = $null) {
    $url = if ($Path.StartsWith('https://')) { $Path } else { $fabricBase+$Path }
    return Send-Request $Method $url $Body 'https://api.fabric.microsoft.com'
}

function Wait-Operation($Response, [switch]$NoResult) {
    if ($Response.status -ne 202) { return $Response.data }
    $operationId = [string]@($Response.headers['x-ms-operation-id'])[0]
    $parsedId = [guid]::Empty
    if (![guid]::TryParse($operationId, [ref]$parsedId)) { throw 'Fabric did not return a valid operation ID.' }
    $url = "${fabricBase}operations/$parsedId"
    for ($i=0; $i -lt 60; $i++) {
        Start-Sleep -Seconds 15
        $operation = (Invoke-Fabric 'GET' $url).data
        if ($operation.status -eq 'Succeeded') {
            if ($NoResult) { return }
            return (Invoke-Fabric 'GET' "$url/result").data
        }
        if ($operation.status -in @('Failed','Cancelled','Canceled')) {
            throw "Fabric operation failed: $($operation | ConvertTo-Json -Depth 8 -Compress)"
        }
    }
    throw "Fabric operation timed out: $url."
}

function Get-ArmCapacity {
    return Send-Request 'GET' "https://management.azure.com${capacityId}?api-version=2023-11-01" $null 'https://management.azure.com/' @(200,404)
}

function Pause-Capacity {
    $resource = Get-ArmCapacity
    if ($resource.status -eq 404) { $state.capacityState='Absent'; Save-State; return }
    if ($resource.data.sku.name -ne 'F2' -or $resource.data.tags.application -ne 'SupplyGuard') {
        throw 'Refusing to operate on a capacity outside the approved F2 scope.'
    }
    if ($resource.data.properties.state -notin @('Paused','Suspended','Pausing','Suspending')) {
        $null = Send-Request 'POST' "https://management.azure.com${capacityId}/suspend?api-version=2023-11-01" $null 'https://management.azure.com/'
    }
    for ($i=0; $i -lt 60; $i++) {
        $current = (Get-ArmCapacity).data.properties.state
        if ($current -in @('Paused','Suspended')) {
            $state.capacityState=$current
            $state.pausedAt=[DateTime]::UtcNow.ToString('o')
            Save-State
            Write-Host "F2 confirmed $current."
            return
        }
        Start-Sleep -Seconds 10
    }
    throw 'CRITICAL: F2 pause was not confirmed; the capacity might still be billable.'
}

$source = Get-Content -LiteralPath (Join-Path $root 'fabric\scenario.py') -Raw
$wrapper = Get-Content -LiteralPath (Join-Path $root 'fabric\notebook.py') -Raw
$sourceHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($source+"`n"+$wrapper+"`noutlook-demo"))).ToLowerInvariant()
$state.sourceHash = $sourceHash

function New-NotebookDefinition([string]$Mode, [string]$WorkspaceId, [string]$LakehouseId) {
    $automatic = $AutomaticRefresh -and $Mode -eq 'full'
    $parameters = @"
run_mode = "$Mode"
as_of = "$AsOf"
source_hash = "$sourceHash"
workspace_id = "$WorkspaceId"
lakehouse_id = "$LakehouseId"
storage_account = "stsglakedevdef4"
serving_container = "fabric-serving"
automatic_refresh = $($automatic.ToString())
"@
    $cells = @()
    foreach ($code in @($parameters,$source,$wrapper)) {
        $cells += @{cell_type='code'; source=@($code); execution_count=$null; outputs=@(); metadata=@{}}
    }
    $notebook = @{
        nbformat=4; nbformat_minor=5; cells=$cells
        metadata=@{
            kernelspec=@{name='synapse_pyspark'; display_name='Synapse PySpark'}
            language_info=@{name='python'}
            dependencies=@{lakehouse=@{default_lakehouse=$LakehouseId; default_lakehouse_name='SupplyGuardScenario'; default_lakehouse_workspace_id=$WorkspaceId}}
        }
    } | ConvertTo-Json -Depth 80 -Compress
    return @{format='ipynb'; parts=@(@{
        path='notebook-content.ipynb'; payloadType='InlineBase64'
        payload=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($notebook))
    })}
}

function Run-Notebook([string]$WorkspaceId, [string]$NotebookId, [string]$Mode) {
    $response = Invoke-Fabric 'POST' "workspaces/$WorkspaceId/items/$NotebookId/jobs/RunNotebook/instances"
    $location = [string]@($response.headers['Location'])[0]
    if (!$location) { throw 'Notebook job did not return a status location.' }
    $parsedJobId = [guid]::Empty
    if (![guid]::TryParse(([uri]$location).Segments[-1].TrimEnd('/'), [ref]$parsedJobId)) {
        throw 'Notebook job did not return a valid job ID.'
    }
    $jobId = $parsedJobId.ToString()
    $url = "${fabricBase}workspaces/$WorkspaceId/items/$NotebookId/jobs/instances/$jobId"
    $state["${Mode}JobId"]=$jobId
    Save-State
    function Read-NotebookProof {
        $details = (Invoke-Fabric 'GET' "workspaces/$WorkspaceId/notebooks/$NotebookId/jobs/execute/instances/${jobId}?beta=true").data
        $exitValue = $details['exitValue']
        if (!$exitValue -and $details['properties']) { $exitValue = $details.properties['exitValue'] }
        if (!$exitValue) { throw "Completed $Mode notebook did not return validation evidence." }
        $proof = $exitValue | ConvertFrom-Json -AsHashtable
        if ($proof.runMode -ne $Mode -or !$proof.privateReadWriteVerified) { throw 'Notebook validation evidence is incomplete.' }
        $expected = if ($Mode -eq 'pilot') { 1080 } else { 547500 }
        if ($proof.rowCounts.inventory_daily -ne $expected -or $proof.rowCounts.demand_daily -ne $expected) {
            throw 'Notebook did not produce the requested dataset dimensions.'
        }
        $state[$Mode]=$proof
        Save-State
        return $proof
    }
    $initialWait = if ($response.headers['Retry-After']) { [int]$response.headers['Retry-After'][0] } else { 30 }
    Start-Sleep -Seconds ([Math]::Max(1,$initialWait))
    for ($i=0; $i -lt 90; $i++) {
        $job = (Invoke-Fabric 'GET' $url).data
        Write-Host "$Mode notebook: $($job.status)"
        if ($job.status -eq 'Completed') {
            return Read-NotebookProof
        }
        if ($job.status -in @('Failed','Cancelled','Canceled','Deduped')) {
            throw "$Mode notebook failed: $($job | ConvertTo-Json -Depth 10 -Compress)"
        }
        Start-Sleep -Seconds 30
    }
    $state["${Mode}CancellationRequestedAt"]=[DateTime]::UtcNow.ToString('o')
    Save-State
    $terminalState = $null
    try {
        $null = Invoke-Fabric 'POST' "workspaces/$WorkspaceId/items/$NotebookId/jobs/instances/$jobId/cancel"
        for ($i=0; $i -lt 60; $i++) {
            $job = (Invoke-Fabric 'GET' $url).data
            if ($job.status -in @('Completed','Failed','Cancelled','Canceled','Deduped')) {
                $terminalState = $job.status
                break
            }
            Start-Sleep -Seconds 5
        }
    } catch {
        $state.uncertainOperation=$true
        Save-State
        throw "The owned $Mode notebook exceeded its wait and cancellation is unconfirmed; reconcile job $jobId without resubmitting."
    }
    if ($terminalState -eq 'Completed') { return Read-NotebookProof }
    if ($terminalState) { throw "$Mode notebook exceeded the bounded wait; its scoped job is now $terminalState." }
    $state.uncertainOperation=$true
    Save-State
    throw "The owned $Mode notebook did not confirm cancellation; reconcile job $jobId without resubmitting."
}

[void][DateTime]::ParseExact($AsOf,'yyyy-MM-dd',[Globalization.CultureInfo]::InvariantCulture)
$prepared = New-NotebookDefinition 'pilot' '00000000-0000-0000-0000-000000000000' '00000000-0000-0000-0000-000000000000'
$prepared | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $outputFolder 'notebook-definition-preflight.json') -Encoding utf8NoBOM
if (!$Execute) { Write-Host "Prepared notebook definition; no Azure or Fabric changes. Source hash: $sourceHash"; return }
if (!$ProvisionOnly -and !$CapacityBillingVerified) {
    throw 'Provision first, verify Spark on-demand billing and capacity overage are off in the portal, then resume with -CapacityBillingVerified.'
}

$plan = Get-Content -LiteralPath (Join-Path $root '.azure\deployment-plan.md') -Raw
Assert-CurrentPublicationPlan $plan $sourceHash
$account = az account show -o json --only-show-errors | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or $account.id -ne $subscription -or $account.tenantId -ne $tenant -or $account.user.name -ne $Administrator) {
    throw 'Azure identity/subscription does not match the approved SupplyGuard context.'
}

try {
    $existing = Get-ArmCapacity
    if ($ExistingOnly -and $existing.status -ne 200) { throw 'Existing capacity is missing; provisioning is not authorised.' }
    if ($existing.status -eq 200 -and !$Resume) { throw 'Capacity already exists. An explicit -Resume is required for a scoped retry.' }
    if ($existing.status -eq 200 -and ($existing.data.sku.name -ne 'F2' -or $existing.data.tags.application -ne 'SupplyGuard')) {
        throw 'Existing capacity does not match the approved resource.'
    }
    $initiallyActive = $existing.status -eq 200 -and $existing.data.properties.state -eq 'Active'
    if ($PreserveActiveCapacity -and !$initiallyActive) { throw 'Shared-chat refresh requires the existing F2 to remain Active; do not resume a user-paused capacity.' }
    $state.initialCapacityState = if ($existing.status -eq 200) { $existing.data.properties.state } else { 'Absent' }
    $state.preserveActiveCapacity = [bool]$PreserveActiveCapacity
    $state.automaticRefresh = [bool]$AutomaticRefresh
    $capacityMayExist=$true
    if ($existing.status -eq 404) {
        $null = az deployment group create --subscription $subscription --resource-group $group --mode Incremental `
            --name 'supplyguard-fabric-data' --template-file (Join-Path $root 'infra\fabric.bicep') `
            --parameters "administrator=$Administrator" "publisherObjectId=$PublisherObjectId" -o json --only-show-errors
        if ($LASTEXITCODE -ne 0) { throw 'Isolated Fabric infrastructure deployment failed.' }
    }
    $storage=(Send-Request 'GET' "https://management.azure.com${lakeId}?api-version=2023-05-01" $null 'https://management.azure.com/').data
    if ($storage.properties.publicNetworkAccess -ne 'Disabled' -or $storage.properties.allowSharedKeyAccess -ne $false) {
        throw 'The approved private/keyless storage boundary is not intact.'
    }
    $containerId="$lakeId/blobServices/default/containers/fabric-serving"
    $container=(Send-Request 'GET' "https://management.azure.com${containerId}?api-version=2023-05-01" $null 'https://management.azure.com/').data
    if ($container.properties.publicAccess -ne 'None') { throw 'The serving container is not private.' }
    $resource = (Get-ArmCapacity).data
    if ($resource.properties.state -in @('Paused','Suspended')) {
        $null = Send-Request 'POST' "https://management.azure.com${capacityId}/resume?api-version=2023-11-01" $null 'https://management.azure.com/'
    }
    $capacity = $null
    for ($i=0; $i -lt 60; $i++) {
        $available = (Invoke-Fabric 'GET' 'capacities').data.value
        $capacity = @($available | Where-Object displayName -eq $capacityName)
        if ($capacity.Count -eq 1 -and $capacity[0].state -eq 'Active') { $capacity=$capacity[0]; break }
        Start-Sleep -Seconds 10
    }
    if (!$capacity -or !$capacity.id -or $capacity.state -ne 'Active' -or $capacity.region.Replace(' ','').ToLowerInvariant() -ne 'swedencentral') {
        throw 'The active Sweden Central Fabric capacity was not discovered.'
    }
    $state.fabricCapacityId=$capacity.id
    $name = 'SupplyGuard data dev def4'
    $description = 'SupplyGuard generated scenario data only; Sweden Central capacity with accepted US home-region metadata.'
    $workspaces = (Invoke-Fabric 'GET' 'workspaces').data.value
    $workspace = @($workspaces | Where-Object displayName -eq $name)
    if ($workspace.Count -gt 1) { throw 'Workspace name is ambiguous.' }
    if ($workspace.Count -eq 1) {
        $workspace=$workspace[0]
        if ($workspace.capacityId -ne $capacity.id -or $workspace.description -ne $description) { throw 'Existing workspace does not match the scoped deployment.' }
    } else {
        if ($ExistingOnly) { throw 'Approved workspace is missing; no new workspace is authorised.' }
        $workspace=(Invoke-Fabric 'POST' 'workspaces' @{displayName=$name; description=$description; capacityId=$capacity.id}).data
    }
    $ws=$workspace.id
    if ($ExistingOnly -and $ws -ne '20eee20c-3de0-4ff4-9e49-fa97788979cf') {
        throw 'Workspace identity differs from the approved existing target.'
    }
    $state.workspaceId=$ws
    Save-State
    if ($ProvisionOnly) {
        $state.status='AwaitingCapacityBillingVerification'
        Save-State
        Write-Host 'Foundation provisioned. Verify optional Spark on-demand billing and capacity overage are off before running Spark.'
        return
    }
    $state.capacityBillingVerified=$true
    $message="SupplyGuard workspace $ws; generated data publication; sg-serving-blob."
    $endpoints=(Invoke-Fabric 'GET' "workspaces/$ws/managedPrivateEndpoints").data.value
    $endpoint=@($endpoints | Where-Object name -eq 'sg-serving-blob')
    if ($endpoint.Count -gt 1) { throw 'Managed endpoint name is ambiguous.' }
    if (!$endpoint.Count) {
        if ($ExistingOnly) { throw 'Approved private endpoint is missing; no new network connection is authorised.' }
        $endpoint=(Invoke-Fabric 'POST' "workspaces/$ws/managedPrivateEndpoints" @{
            name='sg-serving-blob'; targetPrivateLinkResourceId=$lakeId; targetSubresourceType='blob'; requestMessage=$message
        }).data
    } else { $endpoint=$endpoint[0] }
    if ($endpoint.targetPrivateLinkResourceId -ne $lakeId -or $endpoint.targetSubresourceType -ne 'blob') { throw 'Endpoint target does not match the approved lake.' }
    $state.managedEndpointId=$endpoint.id
    Save-State
    $approved=$false
    for ($i=0; $i -lt 60; $i++) {
        $current=(Invoke-Fabric 'GET' "workspaces/$ws/managedPrivateEndpoints/$($endpoint.id)").data
        if ($current.provisioningState -eq 'Failed') { throw 'Fabric managed endpoint provisioning failed.' }
        if ($current['connectionState'] -and $current.connectionState.status -eq 'Approved' -and $current.provisioningState -eq 'Succeeded') { $approved=$true; break }
        if ($ExistingOnly) { throw 'Existing private endpoint is not approved/ready; no permission or network change is authorised.' }
        $connections=(Send-Request 'GET' "https://management.azure.com${lakeId}/privateEndpointConnections?api-version=2023-05-01" $null 'https://management.azure.com/').data.value
        $pending=@($connections | Where-Object {
            $_.properties.privateLinkServiceConnectionState.status -eq 'Pending' -and
            $_.properties.privateLinkServiceConnectionState.description -eq $message
        })
        if ($pending.Count -gt 1) { throw 'More than one private-connection request matches this workspace.' }
        if ($pending.Count -eq 1) {
            $null = az network private-endpoint-connection approve --id $pending[0].id `
                --description "SupplyGuard generated publication from workspace $ws." -o none --only-show-errors
            if ($LASTEXITCODE -ne 0) { throw 'The correlated private connection could not be approved.' }
        }
        Start-Sleep -Seconds 15
    }
    if (!$approved) { throw 'The private storage connection was not approved and provisioned within 15 minutes.' }
    $lakehouses=(Invoke-Fabric 'GET' "workspaces/$ws/lakehouses").data.value
    $lakehouse=@($lakehouses | Where-Object displayName -eq 'SupplyGuardScenario')
    if ($lakehouse.Count -gt 1) { throw 'Lakehouse name is ambiguous.' }
    if (!$lakehouse.Count) {
        if ($ExistingOnly) { throw 'Approved Lakehouse is missing; no new Lakehouse is authorised.' }
        $lakehouse=Wait-Operation (Invoke-Fabric 'POST' "workspaces/$ws/lakehouses" @{
            displayName='SupplyGuardScenario'; description='Versioned generated operations and executive analytics.'
        })
    } else { $lakehouse=$lakehouse[0] }
    $lh=$lakehouse.id
    if ($ExistingOnly -and $lh -ne 'f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2') {
        throw 'Lakehouse identity differs from the approved existing target.'
    }
    $state.lakehouseId=$lh
    Save-State
    $pools=(Invoke-Fabric 'GET' "workspaces/$ws/spark/pools").data.value
    $pool=@($pools | Where-Object name -eq 'SupplyGuardSmall')
    if ($pool.Count -gt 1) { throw 'Spark pool name is ambiguous.' }
    if (!$pool.Count) {
        if ($ExistingOnly) { throw 'Approved bounded Spark pool is missing; no new compute is authorised.' }
        $pool=(Invoke-Fabric 'POST' "workspaces/$ws/spark/pools" @{
            name='SupplyGuardSmall'; nodeFamily='MemoryOptimized'; nodeSize='Small'
            autoScale=@{enabled=$false; minNodeCount=3; maxNodeCount=3}
            dynamicExecutorAllocation=@{enabled=$false; minExecutors=2; maxExecutors=2}
        }).data
    } else { $pool=$pool[0] }
    if ($pool.nodeSize -ne 'Small' -or $pool.autoScale.maxNodeCount -gt 3) {
        throw 'Spark pool exceeds the bounded Small/three-node configuration.'
    }
    if ($ExistingOnly -and $pool.id -ne '05ea7da9-2b56-4051-948c-4139fcd61c2a') {
        throw 'Spark pool identity differs from the approved existing target.'
    }
    if ($ExistingOnly) {
        $settings = (Invoke-Fabric 'GET' "workspaces/$ws/spark/settings").data
        if ($settings.pool.defaultPool.id -ne $pool.id -or $settings.environment.runtimeVersion -ne '1.3' -or
            $settings.pool.customizeComputeEnabled -ne $false -or $settings.job.sessionTimeoutInMinutes -gt 5) {
            throw 'Existing Spark settings differ from the approved bounded configuration.'
        }
    } else {
        $null = Invoke-Fabric 'PATCH' "workspaces/$ws/spark/settings" @{
            environment=@{runtimeVersion='1.3'}
            pool=@{customizeComputeEnabled=$false; defaultPool=@{id=$pool.id}}
            job=@{sessionTimeoutInMinutes=5}
        }
    }
    $notebooks=(Invoke-Fabric 'GET' "workspaces/$ws/notebooks").data.value
    $notebook=@($notebooks | Where-Object displayName -eq 'GenerateSupplyGuardScenario')
    if ($notebook.Count -gt 1) { throw 'Notebook name is ambiguous.' }
    $definition=New-NotebookDefinition 'pilot' $ws $lh
    if (!$notebook.Count) {
        if ($ExistingOnly) { throw 'Approved baseline notebook is missing; no new notebook is authorised.' }
        $notebook=Wait-Operation (Invoke-Fabric 'POST' "workspaces/$ws/notebooks" @{
            displayName='GenerateSupplyGuardScenario'; description='Reproducible generated data; private publication; no real business records.'
            definition=$definition
        })
    } else {
        $notebook=$notebook[0]
        if ($ExistingOnly -and $notebook.id -ne '104326f7-54e8-4bd5-8e79-f8cc78375884') {
            throw 'Baseline notebook identity differs from the approved existing target.'
        }
        $schedules = (Invoke-Fabric 'GET' "workspaces/$ws/items/$($notebook.id)/jobs/RunNotebook/schedules").data
        if ($schedules['continuationToken'] -or @($schedules.value | Where-Object enabled).Count) {
            throw 'Disable the existing refresh schedule in an approved maintenance window before replacing its notebook.'
        }
        $null=Wait-Operation (Invoke-Fabric 'POST' "workspaces/$ws/notebooks/$($notebook.id)/updateDefinition" @{definition=$definition}) -NoResult
    }
    $nb=$notebook.id
    $state.notebookId=$nb
    Save-State
    $null=Run-Notebook $ws $nb 'pilot'
    $null=Wait-Operation (Invoke-Fabric 'POST' "workspaces/$ws/notebooks/$nb/updateDefinition" @{definition=(New-NotebookDefinition 'full' $ws $lh)}) -NoResult
    $null=Run-Notebook $ws $nb 'full'
    $state.status='Published'
    Save-State
}
catch {
    $state.status=if ($state['uncertainOperation']) { 'ReconciliationRequired' } else { 'Failed' }
    $state.error=$_.Exception.Message
    Save-State
    throw
}
finally {
    if ($capacityMayExist) {
        if ($PreserveActiveCapacity -and $initiallyActive) {
            $state.capacityState = (Get-ArmCapacity).data.properties.state
            if ($state.capacityState -ne 'Active') { throw 'Shared F2 state changed during refresh; operator review is required.' }
            Write-Host 'Pre-existing active F2 preserved for chat; no pause or scale was requested.'
        } else { Pause-Capacity }
    }
    $state.finishedAt=[DateTime]::UtcNow.ToString('o')
    Save-State
    Write-Host "Fabric run evidence: $statePath"
}
