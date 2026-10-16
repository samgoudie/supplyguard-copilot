# SupplyGuard Copilot

**Synthetic medicine-shortage reference implementation. Not for clinical use. No real stock movements, purchases, statutory submissions or messages.**

SupplyGuard separates five specialist capabilities from the authority to act: investigate a shortage, inspect evidence, review a version-bound proposal, then explicitly execute a **simulation**. Deterministic code calculates inventory cover, synthetic criticality, compatibility and allocations; the Live adapter supports bounded model tool selection.

**Current status (16 October 2026):** Azure infrastructure and both model deployments exist, and application code has been published. Both models passed a bounded real-inference probe with strict output validation after the initial rejected response was corrected. Hosted human sign-in and the full Durable journey remain unverified. Local Development + Replay works, but is scripted engineering validation, not live-model quality evidence. Production compliance has not been established.

![Six-component Azure reference architecture](docs/architecture/supplyguard-architecture.png)

## Run locally

Prerequisites: PowerShell 7, .NET 8 SDK and Node.js 24. Use an isolated development checkout. .NET 8 reaches end of support in November 2026; upgrade before production.

```powershell
git clone https://github.com/samgoudie/supplyguard-copilot.git C:\src\supplyguard-copilot
Set-Location C:\src\supplyguard-copilot
& C:\src\supplyguard-copilot\scripts\Build.ps1
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Workflow__Profile = 'Replay'
dotnet run --no-build --configuration Release --project C:\src\supplyguard-copilot\src\SupplyGuard.Api\SupplyGuard.Api.csproj
```

Open **http://localhost:5080**. The compiled React frontend is served by the API at the same origin. Local Replay uses a visibly labelled demo identity; it must not be exposed as a shared authenticated service. No Azure credentials or model access are needed.

Choose **Normal shortage**, create a case and run the investigation. Inspect the five outputs and bilingual drafts, enter a reviewer rationale, approve the simulation and execute it. Try stale supplier, incompatible formulation and no-alternative cases. Use **Simulate source change** before execution to demonstrate approval invalidation.

In another PowerShell window:

```powershell
& C:\src\supplyguard-copilot\scripts\Test-LocalJourney.ps1
```

This checks four scenario families, unapproved/tampered execution denial, allocation conservation, bilingual draft presence, idempotent simulated receipts and changed-source invalidation. Generated results remain in ignored `artifacts\local-validation`. This is not live-model evaluation.

## Architecture and Azure boundary

The reference design has six logical components: App Service (frontend/API), Durable Functions (workflow and specialists), Foundry inference, Azure SQL (case/approval ledger), Azure Data Lake Storage Gen2 (source releases), and separate Blob Storage (evidence). Entra ID and Monitor are cross-cutting; workflow backing storage and hosting plans are real additional resources.

Local Replay runs in-process with file persistence instead of Azure SQL, Durable hosting and managed storage. It never silently switches into Live mode. The Live code uses Azure adapters; hosted end-to-end validation remains outstanding. The drawing shows the **logical design**, not proof of a completed application journey.

The approved infrastructure is represented by subscription-scope Bicep under `infra`. It is deployed in Sweden Central, with EU Data Zone inference and no Global fallback. SQL, OpenAI, Key Vault and storage public network access is disabled: nine private endpoints and seven private DNS zones connect the application subnets to dependencies.

### Configuration and operational limits

The environment-key catalogue is in `.env.sample`. This is documentation, **not an automatically loaded dotenv file**: ASP.NET Core uses environment variables with `__` for nested keys, or equivalent application settings. Never put real client secrets, connection credentials or storage keys in source.

Replay persists cases at `src\SupplyGuard.Api\App_Data\supplyguard.json`, evidence beneath `src\SupplyGuard.Api\App_Data\evidence`, and staged source releases beneath `src\SupplyGuard.Api\App_Data\source-releases`. Stop the server before removing that specific generated directory to reset; never reset a shared environment. `Replay__DataPath`, `Replay__EvidencePath` and `Replay__SourcePath` can specify isolated locations. Case files survive restarts, but the in-process investigation queue does not; this is not Durable execution.

Live requires an encrypted managed-identity SQL connection, separate source lake and evidence Blob endpoints, a permitted Foundry deployment, Entra web credentials and an explicitly allowed user object ID, plus both workflow/API audiences and managed-identity object IDs. Function hosting also needs its supported identity-based Durable backing storage and trusted authentication boundary. Configuration is not proof those permissions or network paths work.

The deployment selects the actual inference model. The displayed `ModelVersion` is **operator-declared metadata**, not a verified deployment query. The model adapter limits reported usage to 16,000 tokens, completion (including reasoning) to 3,000 tokens per call, six investigation rounds, 12 tool calls and 90 seconds; usage checks cannot reverse tokens already consumed. The supplier catalogue tool supplies deterministic policy results for exact copying, leaving communication drafting to the model. There is no automatic model/region fallback. Live still uses synthetic scenarios and simulated receipts.

Cookie-authenticated mutations require JSON, a custom request header and same-origin checks; this is not an antiforgery-token implementation. Azure authentication, allowed-user checks, caller identity, Cross-Origin Resource Sharing (CORS), forwarded headers and network restrictions must be exercised together before sharing the Azure URL.

Live startup initialises SQL tables/indexes, the evidence container and source filesystem. The application identity therefore currently needs SQL Data Definition Language (DDL) permissions plus storage create/read/write permissions; a separately privileged migration runner is a production improvement. The authenticated `/readyz` probes SQL, Blob and lake access without creating resources, but **does not call the model or probe the Durable host**. `/healthz` is anonymous liveness only.

Source releases use JSON stage envelopes with hashes, a manifest and a final `_PUBLISHED` marker. This is a small integrity/publication demonstrator, not the planned full historical simulator, Parquet transformation platform or independently immutable archive. The initial scenarios use an adult capsule product, not a validated paediatric substitution example. Evidence downloads include decisions and simulation receipts; no legally sealed records archive is claimed.

## Evidence and trade-offs

| Topic | Evidence / limitation |
|---|---|
| Engineering results | [Recorded local validation](docs/build-status.md) |
| Actual Azure deployment | [Deployed resources, costs, verification limits and operator commands](docs/azure-deployment.md) |
| Architecture and editable drawing | [Architecture assets](docs/architecture/README.md) |
| Decisions and alternatives | [ADLS versus Fabric, workflow and model trade-offs](docs/decisions.md) |
| Regulatory context | [Boundaries and unresolved legal/clinical decisions](docs/regulatory-boundaries.md) |
| Security | [Threat model](docs/threat-model.md) and [reporting policy](SECURITY.md) |
| Cost | [GBP assumptions, usage sensitivity and Defender caveat](docs/cost-model.md) |
| Evaluation | [Replay versus live comparison protocol](docs/evaluation.md) |
| Assessment | [Evidence index and unfulfilled criteria](docs/assessment-evidence.md) |
| Presentation | [Outcome-first demo, recovery and challenge answers](presentation/demo-runbook.md) |

The revised small Azure demonstrator estimate is **about £85-£150/month**, before VAT and unresolved incremental Defender charges and subject to model usage. Private endpoints and DNS account for approximately £51.92/month. This is a list-price estimate, not measured billing. Clinical validation, authorised real partner access, legal classification, live model comparison, hosted end-to-end networking/recovery checks, genuine practitioner review and dissemination remain outstanding.

## Official technical references

- [Durable Functions overview](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-overview) and [orchestrator replay constraints](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-code-constraints).
- [App Service authentication and authorisation](https://learn.microsoft.com/en-us/azure/app-service/overview-authentication-authorization).
- [Foundry model data handling and geography](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/openai/data-privacy).
- [Azure Data Lake Storage introduction](https://learn.microsoft.com/en-us/azure/storage/blobs/data-lake-storage-introduction).

The original use-case and protected assessment attachments are not redistributed. No clinical endorsement or real stakeholder interview is claimed. This private capstone repository has no open-source licence grant; confirm licensing and icon provenance before broader publication.
