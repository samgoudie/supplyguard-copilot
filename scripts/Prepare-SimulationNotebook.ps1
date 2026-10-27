#Requires -Version 7.0
[CmdletBinding()]
param([string]$OutputPath)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (!$OutputPath) { $OutputPath = Join-Path $root '.artifacts\simulations\SupplyGuardWhatIf.ipynb' }
$cells = @(
    @{ cell_type='code'; source=@('run_id = ""'); execution_count=$null; outputs=@(); metadata=@{tags=@('parameters')} },
    @{ cell_type='code'; source=@((Get-Content (Join-Path $root 'fabric\simulation.py') -Raw)); execution_count=$null; outputs=@(); metadata=@{} },
    @{ cell_type='code'; source=@((Get-Content (Join-Path $root 'fabric\simulation_notebook.py') -Raw)); execution_count=$null; outputs=@(); metadata=@{} }
)
$notebook = @{
    nbformat=4; nbformat_minor=5; cells=$cells
    metadata=@{
        kernelspec=@{name='synapse_pyspark';display_name='Synapse PySpark'}
        language_info=@{name='python'}
        dependencies=@{lakehouse=@{
            default_lakehouse='f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2'
            default_lakehouse_name='SupplyGuardScenario'
            default_lakehouse_workspace_id='20eee20c-3de0-4ff4-9e49-fa97788979cf'
        }}
    }
}
$folder = Split-Path ([IO.Path]::GetFullPath($OutputPath)) -Parent
$null = New-Item -ItemType Directory -Path $folder -Force
$notebook | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
Get-FileHash -LiteralPath $OutputPath -Algorithm SHA256
Write-Output 'Prepared only. No Fabric item, capacity, role, setting or dataset was changed.'
