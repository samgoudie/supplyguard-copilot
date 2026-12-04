<p align="left">
  <img src="docs/branding/supplyguard-logo.svg" alt="SupplyGuard Powered by Copilot" height="64" />
</p>

# SupplyGuard Copilot

[![CI](https://github.com/samgoudie/supplyguard-copilot/actions/workflows/ci.yml/badge.svg)](https://github.com/samgoudie/supplyguard-copilot/actions/workflows/ci.yml)
[![Interactive Explorer](https://img.shields.io/badge/Interactive%20Explorer-GitHub%20Pages-0078D4?logo=microsoftazure&logoColor=white)](https://samgoudie.github.io/supplyguard-copilot/presentation/supplyguard-process-explorer.html)
[![Azure & Fabric](https://img.shields.io/badge/Azure%20%2B%20Microsoft%20Fabric-Reference%20Architecture-0F766E)](docs/bounded-autonomy.md)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**A decision-support demonstration for spotting medicine supply risks earlier and helping people investigate what to do next.**

## The problem

Medicine supply teams need to bring together stock, demand, expected deliveries
and supplier information before a shortage becomes critical. A medicine can be
available today but still face a gap weeks later. When information is spread
across systems, teams must spend time assembling evidence, comparing options
and explaining why a decision needs review.

## The intended outcome

SupplyGuard brings that evidence into one workspace so teams can **see emerging
risks, investigate a medicine and review a proposed response with the relevant
context**. It demonstrates a prevention-first workflow; it does not claim
measured reductions in shortages or validated forecast accuracy.

1. **Spot risk:** see recorded shortages and a six-month outlook of projected
   shortfalls.
2. **Investigate:** inspect stock cover, anticipated demand, assumed deliveries
   and supplier alternatives for a source-bound case.
3. **Review:** see the reasoning and evidence behind a recommendation, with
   human review where the workflow requires it.
4. **Explore:** compare hypothetical disruption scenarios and ask questions
   about the supply data without changing the baseline.

## Architecture and thought leadership

- **[Bounded autonomy for medicine-shortage decisions](docs/bounded-autonomy.md)** —
  architectural viewpoint on separating deterministic rules, bounded artificial
  intelligence (AI) investigation and version-bound human approvals, with
  reusable .NET patterns, observed probe trade-offs and a practical decision
  checklist.
- **[Interactive process explorer (live GitHub Pages)](https://samgoudie.github.io/supplyguard-copilot/presentation/supplyguard-process-explorer.html)** —
  visual walkthrough of the end-to-end shortage workflow, control boundaries
  and simulated approval flow.
- **Supporting engineering docs:** [architecture decisions](docs/decisions.md),
  [evaluation protocol](docs/evaluation.md), [dated cost model](docs/cost-model.md)
  and [security threat model](docs/threat-model.md).

## App walkthrough

These are screenshots from synthetic local previews; figures and appearance
may differ from the current deployment.

### Supply overview

See recorded shortages, upcoming forecast risks and the medicines that need a
closer look.

![Supply overview showing illustrative forecast risks and a six-month outlook](docs/screenshots/supply-overview.png)

### Medicine outlook

Explore projected stock balance, planned deliveries and the first potential
gap. Deliveries are assumptions, not confirmed supplier commitments.

![Medicine outlook showing a synthetic stock forecast and an anticipated shortfall](docs/screenshots/medicine-outlook.png)

### Shortage case review

Review the evidence, supplier comparison and reason for escalation before
recording a decision.

![Synthetic shortage case awaiting a human review after an illustrative supplier price increase](docs/screenshots/shortage-review.png)

## How it works

<p>
  <a href="https://samgoudie.github.io/supplyguard-copilot/docs/architecture/supplyguard-overview.html">
    <img src="docs/architecture/supplyguard-overview.svg" width="100%" alt="SupplyGuard Copilot Azure and Microsoft Fabric reference architecture showing Microsoft Entra ID, Azure App Service, Azure SQL Database, ADLS Gen2 and Blob Storage, Microsoft Fabric, Fabric IQ Data Agent over MCP, Microsoft Web IQ, Azure Durable Functions, Microsoft Foundry, Private Endpoints, Key Vault, Azure Monitor, and Managed Identities" />
  </a>
</p>
<p align="right">
  <sub><a href="https://samgoudie.github.io/supplyguard-copilot/docs/architecture/supplyguard-overview.html">Click diagram to open full-screen (zoom &amp; pan) ↗</a> · <a href="https://samgoudie.github.io/supplyguard-copilot/docs/architecture/supplyguard-overview.svg">Open raw SVG</a></sub>
</p>

- **React and TypeScript** provide the web workspace; a **.NET API** serves it
  and manages cases.
- **Microsoft Fabric** supplies a synthetic data foundation and supports
  hypothetical scenarios. The hosted chat uses a read-only Fabric data agent;
  availability depends on the configured service and capacity.
- **Azure Functions** orchestrates investigation workflows. Deterministic
  rules calculate and validate operational measures; model-assisted
  investigation works within those boundaries.
- **Microsoft Entra ID** protects the hosted application. Local Replay uses a
  labelled development identity and does not require Azure credentials.

Case assessments are tied to their source snapshot. Saved recommendations are
not silently recalculated when data or rules change. Scenario results are
hypothetical and do not replace the operational baseline. See the
[architecture](docs/architecture/README.md), [scenario design](docs/scenario-planning.md)
and [regulatory boundaries](docs/regulatory-boundaries.md).

## Run locally

Requires PowerShell 7, the .NET 8 SDK, Node.js 24 or later, and Python 3 for
the scenario-model tests. .NET 8 is out of support; upgrade before considering
production use.

```powershell
git clone https://github.com/samgoudie/supplyguard-copilot.git C:\src\supplyguard-copilot
Set-Location C:\src\supplyguard-copilot
& C:\src\supplyguard-copilot\scripts\Build.ps1
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Workflow__Profile = 'Replay'
dotnet run --no-build --configuration Release --project C:\src\supplyguard-copilot\src\SupplyGuard.Api\SupplyGuard.Api.csproj
```

Open [http://localhost:5080](http://localhost:5080). Local Replay is for
development only and must not be exposed as a shared authenticated service.

## Further documentation

- [Local synthetic fixture and detailed implementation notes](README-history.md#prevention-first-local-preview)
- [Fabric data and integration](docs/fabric-extension.md)
- [Assessment evidence and evaluation](docs/assessment-evidence.md)
- [Security threat model](docs/threat-model.md)
- [Deployment and operational history](docs/azure-deployment.md)

The [historical README](README-history.md) preserves earlier release notes and
local instructions. Its dated deployment status is historical, not a current
operational status report.

## Licence

Released under the [MIT License](LICENSE).
