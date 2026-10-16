param(
    [Parameter(Mandatory)][string]$IconDirectory,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\docs\architecture'),
    [string]$Region = 'Sweden Central',
    [string]$Status = 'Azure infrastructure deployed - hosted journey verification pending'
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$nodes = @(
    @{ Id='web'; X=240; Y=180; W=240; H=140; Name='1  App Service'; Detail="React frontend + ASP.NET API"; Icon='10035-icon-service-App-Services.svg' },
    @{ Id='workflow'; X=600; Y=180; W=260; H=140; Name='2  Durable Functions'; Detail="Supervisor + five specialists"; Icon='10029-icon-service-Function-Apps.svg' },
    @{ Id='ai'; X=1000; Y=180; W=270; H=140; Name='3  Azure OpenAI inference'; Detail="gpt-5.4-mini | EU Data Zone"; Icon='03438-icon-service-Azure-OpenAI.svg' },
    @{ Id='sql'; X=240; Y=440; W=240; H=140; Name='4  Azure SQL Database'; Detail="Cases, proposals, approvals"; Icon='10130-icon-service-SQL-Database.svg' },
    @{ Id='lake'; X=600; Y=440; W=260; H=140; Name='5  ADLS Gen2'; Detail="Versioned synthetic datasets"; Icon='10086-icon-service-Storage-Accounts.svg' },
    @{ Id='evidence'; X=1000; Y=440; W=270; H=140; Name='6  Evidence Blob Storage'; Detail="Evidence + hashed case exports"; Icon='10086-icon-service-Storage-Accounts.svg' }
)
$escape = { param($s) [System.Security.SecurityElement]::Escape($s) }
$svg = [System.Text.StringBuilder]::new()
[void]$svg.AppendLine('<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1440" height="900" viewBox="0 0 1440 900"><defs><marker id="arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0 0 L10 5 L0 10z" fill="#0078d4"/></marker></defs><rect width="1440" height="900" fill="white"/><g font-family="Segoe UI,Arial,sans-serif" fill="#182332">')
[void]$svg.AppendLine('<text x="40" y="48" font-size="30" font-weight="700">SupplyGuard Copilot</text>')
[void]$svg.AppendLine("<text x='40' y='78' font-size='15'>$(& $escape $Status)</text>")
[void]$svg.AppendLine("<rect x='200' y='110' width='1120' height='600' rx='16' fill='none' stroke='#0078d4' stroke-dasharray='6 5'/><text x='225' y='140' font-size='18'>Azure resource group | $(& $escape $Region) | Synthetic capstone</text>")
[void]$svg.AppendLine('<rect x="20" y="202" width="145" height="95" rx="10" fill="#f3f2f1" stroke="#697987"/><text x="40" y="240" font-size="17">Staff browser</text><text x="40" y="267" font-size="13">Entra sign-in</text>')
$paths = @(
    @{ D='M165 250 H240'; Label='HTTPS'; X=173; Y=230 },
    @{ D='M480 250 H600'; Label='Start / review'; X=495; Y=230 },
    @{ D='M600 285 H480'; Label='State callbacks'; X=492; Y=307 },
    @{ D='M860 250 H1000'; Label='Model calls'; X=878; Y=230 },
    @{ D='M360 320 V440'; Label='Read / approve'; X=370; Y=395 },
    @{ D='M410 320 V365 H730 V440'; Label='API: source snapshots'; X=490; Y=355 },
    @{ D='M455 320 V410 H1135 V440'; Label='API: write / cite evidence'; X=860; Y=400 }
)
foreach ($p in $paths) {
    [void]$svg.AppendLine("<path d='$($p.D)' fill='none' stroke='#0078d4' stroke-width='2' marker-end='url(#arrow)'/><text x='$($p.X)' y='$($p.Y)' font-size='12'>$(& $escape $p.Label)</text>")
}
$elements = [System.Collections.Generic.List[object]]::new()
function Add-DrawingText([string]$Id, [double]$X, [double]$Y, [double]$Width, [string]$Text, [int]$Size=16) {
    $elements.Add(@{type='text';id=$Id;x=$X;y=$Y;width=$Width;height=($Size*2.5*($Text.Split("`n").Count));text=$Text;originalText=$Text;fontSize=$Size;fontFamily=2;lineHeight=1.25;strokeColor='#000000';backgroundColor='transparent';textAlign='left';verticalAlign='top';angle=0;opacity=100;groupIds=@();seed=1;version=1;versionNonce=1;isDeleted=$false;boundElements=@();updated=1;link=$null;locked=$false})
}
Add-DrawingText 'title' 40 20 1200 'SupplyGuard Copilot - six logical Azure components' 28
Add-DrawingText 'status' 40 75 1200 $Status 14
Add-DrawingText 'browser' 25 200 160 "Staff browser`nEntra sign-in" 16
Add-DrawingText 'support' 240 620 1030 "Supporting: Durable backing storage + hosting plans.`nPrivate dependency access: 9 endpoints + 7 private DNS zones; public access disabled." 14
Add-DrawingText 'controls' 240 745 1030 "Microsoft Entra ID + managed identities | Key Vault | Azure Monitor + Application Insights" 16
Add-DrawingText 'limits' 240 825 1030 "Synthetic data only. All external actions simulated. No implied zone or multi-region resilience." 14
foreach ($link in @(
    @{Id='browser-web';X=165;Y=250;Points=@(@(0,0),@(75,0));W=75;H=0},
    @{Id='web-work';X=480;Y=250;Points=@(@(0,0),@(120,0));W=120;H=0},
    @{Id='work-web-callback';X=600;Y=285;Points=@(@(0,0),@(-120,0));W=120;H=0},
    @{Id='work-ai';X=860;Y=250;Points=@(@(0,0),@(140,0));W=140;H=0},
    @{Id='web-sql';X=360;Y=320;Points=@(@(0,0),@(0,120));W=0;H=120},
    @{Id='web-lake';X=410;Y=320;Points=@(@(0,0),@(0,45),@(320,45),@(320,120));W=320;H=120},
    @{Id='web-evidence';X=455;Y=320;Points=@(@(0,0),@(0,90),@(680,90),@(680,120));W=680;H=120}
)) {
    $elements.Add(@{type='arrow';id=$link.Id;x=$link.X;y=$link.Y;width=$link.W;height=$link.H;points=$link.Points;strokeColor='#0078D4';backgroundColor='transparent';fillStyle='solid';strokeWidth=2;roughness=0;angle=0;opacity=100;groupIds=@();seed=1;version=1;versionNonce=1;isDeleted=$false;boundElements=@();updated=1;link=$null;locked=$false;startArrowhead=$null;endArrowhead='arrow'})
}
foreach ($n in $nodes) {
    $icon = Get-ChildItem $IconDirectory -Recurse -File -Filter $n.Icon | Select-Object -First 1
    if (-not $icon) { throw "Required Azure icon not found: $($n.Icon) under $IconDirectory" }
    [void]$svg.AppendLine("<rect x='$($n.X)' y='$($n.Y)' width='$($n.W)' height='$($n.H)' rx='12' fill='#f5faff' stroke='#0078d4'/>")
    if ($icon) {
        $data = [Convert]::ToBase64String([IO.File]::ReadAllBytes($icon.FullName))
        [void]$svg.AppendLine("<image x='$($n.X+18)' y='$($n.Y+18)' width='42' height='42' xlink:href='data:image/svg+xml;base64,$data'/>")
    }
    [void]$svg.AppendLine("<text x='$($n.X+18)' y='$($n.Y+85)' font-size='17' font-weight='600'>$(& $escape $n.Name)</text><text x='$($n.X+18)' y='$($n.Y+111)' font-size='13'>$(& $escape $n.Detail)</text>")
    $elements.Add(@{ type='rectangle'; id=$n.Id; x=$n.X; y=$n.Y; width=$n.W; height=$n.H; strokeColor='#0078D4'; backgroundColor='#CFE4FA'; fillStyle='solid'; strokeWidth=2; roughness=0; angle=0; opacity=100; groupIds=@(); seed=1; version=1; versionNonce=1; isDeleted=$false; boundElements=@(); updated=1; link=$null; locked=$false })
    $elements.Add(@{ type='text'; id="$($n.Id)-label"; x=($n.X+15); y=($n.Y+25); width=($n.W-30); height=100; text="$($n.Name)`n$($n.Detail)"; originalText="$($n.Name)`n$($n.Detail)"; fontSize=16; fontFamily=2; lineHeight=1.25; strokeColor='#000000'; backgroundColor='transparent'; textAlign='left'; verticalAlign='top'; angle=0; opacity=100; groupIds=@(); seed=1; version=1; versionNonce=1; isDeleted=$false; boundElements=@(); updated=1; link=$null; locked=$false })
}
[void]$svg.AppendLine('<rect x="240" y="615" width="1030" height="65" rx="10" fill="#f3f2f1" stroke="#697987"/><text x="260" y="642" font-size="15" font-weight="600">Supporting: dedicated Durable queues/tables/blobs + hosting plans</text><text x="260" y="666" font-size="14">Private dependencies: 9 endpoints + 7 private DNS zones | SQL, OpenAI, Key Vault and storage public access disabled</text>')
[void]$svg.AppendLine('<rect x="200" y="740" width="1120" height="65" rx="10" fill="#e8daef" stroke="#5c2d91"/><text x="225" y="768" font-size="16" font-weight="600">Microsoft Entra ID + managed identities | Key Vault | Azure Monitor + Application Insights</text><text x="225" y="792" font-size="13">Backend authorisation, bounded tool loops, approval invalidation, idempotency and visible failure states</text>')
[void]$svg.AppendLine('<text x="200" y="840" font-size="14">All source data is synthetic. All external actions are simulated. Not clinically validated or production-approved.</text><text x="200" y="865" font-size="13">Six logical components, not six total resources. No implied availability-zone redundancy or multi-region failover.</text></g></svg>')
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'supplyguard-architecture.svg'), $svg.ToString())
$drawing = @{ type='excalidraw'; version=2; source='SupplyGuard Copilot'; elements=$elements; appState=@{viewBackgroundColor='#ffffff'} }
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'supplyguard-architecture.excalidraw'), ($drawing | ConvertTo-Json -Depth 20))
Write-Output "Architecture files written to $([IO.Path]::GetFullPath($OutputDirectory))"
