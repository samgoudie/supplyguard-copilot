param(
    [Parameter(Mandatory)][string]$IconDirectory,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\docs\architecture')
)
$ErrorActionPreference = 'Stop'
$svg = [Text.StringBuilder]::new()
$elements = [Collections.Generic.List[object]]::new()
function Escape([string]$Value) { [Security.SecurityElement]::Escape($Value) }
function Shape($Id, $X, $Y, $W, $H, $Colour, $Fill = 'transparent', $Dashed = $false) {
    $dash = if ($Dashed) { 'stroke-dasharray="9 6"' } else { '' }
    [void]$svg.AppendLine("<rect x='$X' y='$Y' width='$W' height='$H' rx='14' fill='$Fill' stroke='$Colour' stroke-width='2' $dash/>")
    $elements.Add(@{type='rectangle';id=$Id;x=$X;y=$Y;width=$W;height=$H;strokeColor=$Colour;backgroundColor=$Fill;fillStyle='solid';strokeWidth=2;strokeStyle=$(if($Dashed){'dashed'}else{'solid'});roughness=0;angle=0;opacity=100;groupIds=@();seed=1;version=1;versionNonce=1;isDeleted=$false;boundElements=@();updated=1;link=$null;locked=$false;roundness=@{type=3}})
}
function Text($Id, $X, $Y, $W, $Lines, $Size = 18, $Bold = $false) {
    $weight = if ($Bold) { '700' } else { '400' }
    $lineArray = @($Lines)
    for ($i=0; $i -lt $lineArray.Count; $i++) {
        [void]$svg.AppendLine("<text x='$X' y='$($Y+$Size+$i*($Size+9))' font-size='$Size' font-weight='$weight'>$(Escape $lineArray[$i])</text>")
    }
    $elements.Add(@{type='text';id=$Id;x=$X;y=$Y;width=$W;height=($Size*2.5*$lineArray.Count);text=($lineArray -join "`n");originalText=($lineArray -join "`n");fontSize=$Size;fontFamily=2;lineHeight=1.5;strokeColor='#000000';backgroundColor='transparent';textAlign='left';verticalAlign='top';angle=0;opacity=100;groupIds=@();seed=1;version=1;versionNonce=1;isDeleted=$false;boundElements=@();updated=1;link=$null;locked=$false})
}
function Card($Id, $X, $Y, $W, $Title, $Lines, $Icon = '', $Proposed = $false) {
    $colour = if($Proposed){'#39836b'}else{'#6b96c9'}
    Shape $Id $X $Y $W 136 $colour '#ffffff' $Proposed
    $offset = 18
    if ($Icon) {
        $file = Get-ChildItem $IconDirectory -Recurse -File -Filter $Icon | Select-Object -First 1
        if (!$file) { throw "Missing icon: $Icon" }
        $data = [Convert]::ToBase64String([IO.File]::ReadAllBytes($file.FullName))
        [void]$svg.AppendLine("<image x='$($X+16)' y='$($Y+16)' width='34' height='34' href='data:image/svg+xml;base64,$data'/>")
        $offset = 62
    }
    Text "$Id-title" ($X+$offset) ($Y+18) ($W-$offset-12) @($Title) 19 $true
    Text "$Id-detail" ($X+18) ($Y+58) ($W-36) $Lines 16
}
function Arrow($Id, $X, $Y, $DX, $DY, $Proposed = $false) {
    $colour = if($Proposed){'#39836b'}else{'#4778b5'}
    $dash = if($Proposed){'stroke-dasharray="8 5"'}else{''}
    [void]$svg.AppendLine("<path d='M$X $Y l$DX $DY' fill='none' stroke='$colour' stroke-width='3' $dash marker-end='url(#arrow)'/>")
    $elements.Add(@{type='arrow';id=$Id;x=$X;y=$Y;width=[Math]::Abs($DX);height=[Math]::Abs($DY);points=@(@(0,0),@($DX,$DY));strokeColor=$colour;backgroundColor='transparent';strokeWidth=3;strokeStyle=$(if($Proposed){'dashed'}else{'solid'});roughness=0;angle=0;opacity=100;groupIds=@();seed=1;version=1;versionNonce=1;isDeleted=$false;boundElements=@();updated=1;link=$null;locked=$false;startArrowhead=$null;endArrowhead='arrow'})
}
function RoutedArrow($Id, $X, $Y, $Points, $Proposed = $false) {
    $colour = if($Proposed){'#39836b'}else{'#4778b5'}
    $dash = if($Proposed){'stroke-dasharray="8 5"'}else{''}
    $segments = ($Points | ForEach-Object { "$($X+$_[0]),$($Y+$_[1])" }) -join ' '
    [void]$svg.AppendLine("<polyline points='$segments' fill='none' stroke='$colour' stroke-width='3' $dash marker-end='url(#arrow)'/>")
    $elements.Add(@{type='arrow';id=$Id;x=$X;y=$Y;width=70;height=170;points=$Points;strokeColor=$colour;backgroundColor='transparent';strokeWidth=3;strokeStyle=$(if($Proposed){'dashed'}else{'solid'});roughness=0;angle=0;opacity=100;groupIds=@();seed=1;version=1;versionNonce=1;isDeleted=$false;boundElements=@();updated=1;link=$null;locked=$false;startArrowhead=$null;endArrowhead='arrow'})
}
[void]$svg.AppendLine('<svg xmlns="http://www.w3.org/2000/svg" width="1800" height="1130" viewBox="0 0 1800 1130"><defs><marker id="arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0 0 L10 5 L0 10z" fill="#63867d"/></marker></defs><rect width="1800" height="1130" fill="#ffffff"/><g font-family="Segoe UI,Arial,sans-serif" fill="#000000">')
Text 'title' 35 25 1720 @('SupplyGuard - data, forecasting and agent architecture') 34 $true
Text 'subtitle' 35 78 1720 @('Deployed Azure foundation + proposed Microsoft Fabric extension | Synthetic medicine supply demonstrator') 19
Text 'legend' 35 115 1720 @('Solid blue = deployed capability    |    Dashed green = proposed, not built    |    Runtime paused for the weekend') 16
Shape 'azure-boundary' 25 165 1750 825 '#9bb9de'
Text 'boundary-label' 50 183 1680 @('Azure resources: Sweden Central | Fabric workspace region/capacity: to be confirmed | Models: EU Data Zone') 19 $true
foreach($lane in @(
    @{Id='sources';X=45;W=335;Title='1 - Synthetic source data';Colour='#4778b5'},
    @{Id='operations';X=420;W=405;Title='2 - Application and control';Colour='#4778b5'},
    @{Id='fabric';X=865;W=440;Title='3 - Fabric data platform';Colour='#39836b'},
    @{Id='agents';X=1345;W=410;Title='4 - Workflow and intelligence';Colour='#695197'}
)) {
    Shape "$($lane.Id)-lane" $lane.X 235 $lane.W 640 $lane.Colour 'transparent' ($lane.Id -eq 'fabric')
    Text "$($lane.Id)-heading" ($lane.X+16) 252 ($lane.W-24) @($lane.Title) 20 $true
}
Card 'generated' 60 300 305 'Synthetic generator' @('Six medicines; 26 weekly points','Dashboard history is currently','generated in application code.')
Card 'adls' 60 475 305 'ADLS Gen2' @('Versioned case-source releases','Hashes and publication manifests','Not the dashboard history store.') '10086-icon-service-Storage-Accounts.svg'
Card 'inputs' 60 650 305 'Future input datasets' @('Demand, stock and deliveries','Supplier lead times + scenarios','Persist seed, version and dates.') '' $true
Card 'web' 435 300 375 'App Service + staff UI' @('Sign-in; six-medicine dashboard','Current fitted trend runs here','Human review; simulated actions') '10035-icon-service-App-Services.svg'
Card 'sql' 435 475 375 'Azure SQL Database' @('Cases, proposals and approvals','Version checks + action ledger','Keep transactional state here.') '10130-icon-service-SQL-Database.svg'
Card 'evidence' 435 650 375 'Evidence Blob Storage' @('Evidence snapshots + case exports','API reads sources / writes ledger','Forecast != approval authority.') '10086-icon-service-Storage-Accounts.svg'
Card 'lakehouse' 880 300 410 'OneLake + Lakehouse' @('PROPOSED: store synthetic history','Raw files -> validated Delta tables','Inventory, usage, orders, suppliers') '' $true
Card 'notebook' 880 475 410 'Notebook + data pipeline' @('PROPOSED: generate / validate data','Train and backtest demand forecasts','Publish versioned forecast outputs') '' $true
Card 'bi' 880 650 410 'Semantic model + Power BI' @('PROPOSED: history and trends','Demand error + warning lead time','Optional; not required by the app.') '' $true
Card 'durable' 1360 300 380 'Durable Functions' @('Five logical specialist roles','Not five hosted Foundry agents','Authenticated callbacks to API') '10029-icon-service-Function-Apps.svg'
Card 'model' 1360 475 380 'Azure OpenAI inference' @('Tool selection + narrative drafts','Numeric policy checks in code','EU Data Zone; bounded model loop') '03438-icon-service-Azure-OpenAI.svg'
Card 'human' 1360 650 380 'Human decision boundary' @('Prediction / Criticality / Sourcing','Allocation / Communication','No real orders or messages.')
RoutedArrow 'source-app' 365 535 @(@(0,0),@(30,0),@(30,-170),@(70,-170))
Arrow 'app-sql' 620 436 0 39
Arrow 'durable-model' 1550 436 0 39
Arrow 'fabric-transform' 1080 436 0 39 $true
Arrow 'fabric-report' 1080 611 0 39 $true
Arrow 'app-workflow' 620 300 0 -14
Arrow 'workflow-path' 620 286 930 0
Arrow 'workflow-down' 1550 286 0 14
Text 'workflow-label' 900 212 400 @('Top blue route: API start / callbacks') 14
RoutedArrow 'forecast-publish' 880 545 @(@(0,0),@(-40,0),@(-40,-170),@(-70,-170)) $true
Text 'publish-label' 830 580 90 @('To API:','forecast') 13
Text 'fabric-note' 892 806 395 @('Capacity, permissions and private data','connectivity need design + validation.') 15
Shape 'controls' 45 900 1710 64 '#8f80ab' '#f5f1fa'
Text 'controls-text' 65 916 1670 @('Cross-cutting: Entra ID + managed identities | Key Vault | Monitor | Private endpoints + DNS | Separate Durable backing storage') 18
Shape 'outcome' 25 1010 1750 92 '#39836b' '#eef7f1'
Text 'outcome-title' 45 1024 1700 @('Outcome: clearer medicine availability, explainable shortage scenarios and evidence-bound staff decisions') 21 $true
Text 'outcome-note' 45 1062 1700 @('6-8-week warning is a demonstration target, not validated accuracy. Fabric is proposed; no new resources created. No clinical or regulatory certification implied.') 16
[void]$svg.AppendLine('</g></svg>')
[IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'supplyguard-fabric-target.svg'), $svg.ToString())
@{type='excalidraw';version=2;source='SupplyGuard';elements=$elements;appState=@{viewBackgroundColor='#ffffff'}} |
    ConvertTo-Json -Depth 30 | Set-Content (Join-Path $OutputDirectory 'supplyguard-fabric-target.excalidraw') -Encoding utf8
Write-Output "Diagram saved in $([IO.Path]::GetFullPath($OutputDirectory))"
