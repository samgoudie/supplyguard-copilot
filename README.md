# SupplyGuard Copilot

**Synthetic medicine-shortage reference implementation. Not for clinical use. No real stock movements, purchases, statutory submissions or messages.**

SupplyGuard separates five specialist capabilities from the authority to act: investigate a shortage, inspect evidence, review a version-bound proposal, then explicitly execute a **simulation**. Deterministic code calculates inventory cover, synthetic criticality, compatibility and allocations; the Live adapter supports bounded model tool selection.

**Current status (16 November 2026, 15:09 UTC):** Authenticated dashboard/readiness, verified-data live chat and Fabric scenario planning are working. A +50% demand/30-day pandemic stress test across all 50 medicines completed; all forecast curves matched independent calculation, and F2 is **Paused**. The owner also requested three new open shortage cases; no investigations or approvals were triggered. The original cases/receipt and operational baseline are preserved. Run remains enabled only for manually confirmed paid scenarios; no automatic refresh or run exists. Current observations and billing attestation expire at **17 November 00:00 UTC**. The Nordic design, flag, mountain image and chatbot are retained. See [acceptance evidence](docs/azure-deployment.md#live-chat-and-pandemic-acceptance---16-november-2026). Production compliance has not been established.

**Latest UI release (27 October 2026):** Red urgent priorities, amber alerts, human review and portfolio coverage now lead the front page; detailed stock is collapsed lower down. `/simulations` separates pandemic/logistics what-if runs from case-action receipts. Existing identity, routes, provenance and release-bound case operations remain. This release extends the API and existing Function host, unlike the earlier frontend-only Nordic rollout. See [deployment and acceptance evidence](docs/azure-deployment.md#executive-dashboard-and-scenario-rollout---27-october-2026).

**Fabric foundation (deployed and connected):** The approved Sweden Central F2, dedicated workspace, Lakehouse, generation notebook and private Blob endpoint are operational. The 16 November release contains 1,542,484 records across 14 Delta tables: 50 products, 10 fictional sites, five fictional suppliers and 1,095 daily observations. The approximately 1.1 MB serving copy is published to existing private Azure storage. F2 was paused after publication; a healthy website reads that copy without running Fabric compute. See [data, costs and boundaries](docs/fabric-extension.md). The [original target diagram](docs/architecture/supplyguard-fabric-target.png) includes future reporting/pipeline capabilities and is not the current deployment inventory.

**Operational boundary:** These are generated operations, not connected business feeds or a validated product master. The owner accepted Sweden Central compute/OneLake with a Central US tenant-home metadata boundary for generated data only. Spark on-demand billing and capacity overage were verified off before publication. Power BI reports/licences and conversational Fabric data-agent integration have not been provisioned.

**Refresh required:** Publication is manual; no recurring job exists. The current baseline observations are dated 16 November 00:00 UTC and expire at 17 November 00:00 UTC. After 24 hours, workspace/new-case/evidence-refresh reads fail explicitly rather than silently substituting application snapshots. Separate what-if results cannot refresh or replace baseline observations. See the [manual refresh procedure](docs/fabric-extension.md#manual-refresh-and-freshness).

![Six-component Azure reference architecture](docs/architecture/supplyguard-architecture.png)

## Run locally

Prerequisites: PowerShell 7, .NET 8 SDK, Node.js 24 and Python 3.12 for the scenario-model checks. Use an isolated development checkout. .NET 8 reaches end of support in November 2026; upgrade before production.

```powershell
git clone https://github.com/samgoudie/supplyguard-copilot.git C:\src\supplyguard-copilot
Set-Location C:\src\supplyguard-copilot
& C:\src\supplyguard-copilot\scripts\Build.ps1
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Workflow__Profile = 'Replay'
dotnet run --no-build --configuration Release --project C:\src\supplyguard-copilot\src\SupplyGuard.Api\SupplyGuard.Api.csproj
```

Open **http://localhost:5080**. The compiled React frontend is served by the API at the same origin. Local Replay uses a visibly labelled local development identity; it must not be exposed as a shared authenticated service. No Azure credentials or model access are needed.

Local Replay exposes six generated medicine examples; the hosted Fabric provider supplies 50. Azure architecture, model details and agent/tool telemetry are kept out of the employee work surface. Assessments use the selected product's source; selecting a stock row alone does not create a case. Product definitions, identifiers, stock, demand and supplier values are generated and do not represent verified real availability.

The main webapp combines its pharmacy-inspired layout with a muted Nordic palette: blue-grey canvas, pale sage surfaces and slate sans-serif type instead of large white areas or bright turquoise. The original Norwegian-flag shield and **Supply guard / powered by copilot** wordmark are retained. The owner's supplied mountain-and-fjord photograph forms the background of the compact **Supply at a glance** banner, with a dark overlay to keep text and controls readable. The key counts and medicine stock dashboard sit directly below, with the earliest forecast shortfall and active review queue alongside. The header's medicine picker opens the selected forecast directly. Separate **Forecast explorer** and **Shortage cases** views contain the detailed portfolio charts, selected-medicine runway, forecast evidence and human-review workflow. Changing views resets the scroll position and moves keyboard focus to the new page heading. High-contrast text, inline vector icons, visible keyboard focus and reduced-motion support are retained. On narrow screens the mountain background remains, stock rows gain visible labels and the supporting panels stack below the stock overview. System fonts and the locally bundled photograph require no third-party requests at runtime. Forecast calculations, approval requirements and simulation-only actions are unchanged.

The mountain-and-fjord photograph (`frontend/src/assets/norway-fjord.jpg`) was supplied by the owner and recovered from the earlier Norwegian visual refresh. The shield uses Norway's red field and white-bordered blue Nordic cross; it does not imply clinical or governmental endorsement.

**Approved Nordic blend:** the compact layout combines a dark navigation sidebar, the original static aurora artwork and restrained copper accents around light data surfaces. The flag, mountain banner, routes, account identity and persistent chatbot are retained. The current Fabric source provenance, immutable release binding for case creation/evidence refresh, stale-source action gates and variable-length history charts are preserved when using the newer serving API.

The account panel remains visible on mobile and shows the workspace's user
name/email. The server's `Azure Live` profile displays a **Microsoft Entra ID**
sign-in badge; `Local Development + Replay` instead shows **Local development session** and
explicitly states that Entra ID sign-in belongs to the hosted app. Unknown or
loading profiles cannot claim verified authentication. SupplyGuard Local User
does not replace or sign out the account in the separate hosted app.
The badge describes the configured sign-in path, not multifactor verification
or a security/compliance certification. No credentials are copied between
those origins. See [Microsoft identity
platform and OpenID Connect](https://learn.microsoft.com/en-us/entra/identity-platform/v2-protocols-oidc).

Explicit synthetic-data, disconnected-integration and simulated-action labels
remain; risk meanings, calculations and approval controls are unchanged.
Historical audit identities in existing saved cases are not rewritten.
The owner approved a code-only release of this design on 26 October 2026,
explicitly requiring the existing chatbot to be preserved.

### Ask SupplyGuard chat

The dashboard includes an **Ask SupplyGuard** panel with six clickable starter questions: portfolio shortage risks, forecast drivers, stock cover, next delivery, demand history and forecast assumptions. Type questions and simple follow-ups, refer to a medicine by name/code, inspect source details, or start a new conversation. Chat keeps its medicine context when dashboard selection changes and explicitly indicates the difference. The existing `/outlook` and `/cases` routes, medicine/case query parameters and browser back/forward navigation are retained; the selected forecast horizon survives page changes.

In **Development + Replay only**, the backend performs bounded, rule-based queries over the same generated catalogue and forecast as the dashboard. This is not general natural-language understanding, a language-model answer or a Fabric connection. Unsupported questions, location filters, supplier comparisons and what-if scenarios request clarification instead of inventing an answer. Snapshot reference times describe generated observations, not actual operational updates. Chat cannot change cases, approve proposals, send messages or execute purchases.

The owner selected **existing Azure OpenAI grounded in verified Fabric serving data**
for hosted live chat on 16 November. This is not a conversational Fabric data agent:
the model interprets supported questions, then application code calculates stock cover,
deliveries, forecast risks, history and assumptions and constructs release/hash citations.
It has no action tools or model-generated numerical answer. Stale source, invalid model
interpretation or provider failure returns an explicit error, never a Replay answer.
`Chat__Enabled` gates the hosted path; deployment/acceptance is recorded separately below.
Local Replay behaviour is unchanged.

The backend exposes authenticated `GET /api/chat` availability/prompts and `POST /api/chat`
questions, with same-origin JSON checks, bounded bodies/conversations, a single model
call per question and a 30-second server budget. Conversation state stays in the mounted
browser component, not the approval ledger or browser storage. Changing workspace views
does not erase the conversation. No real patient/personal data should be entered.
See [Azure OpenAI chat completions](https://learn.microsoft.com/azure/ai-services/openai/reference#chat-completions)
and the [dated deployment record](docs/azure-deployment.md).

Local HTTP checks: `C:\src\supplyguard-copilot\scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` against a separately started, isolated Development + Replay instance on that port. The script rejects non-local targets and verifies that chat leaves case state unchanged.

### Executive priorities and Fabric what-if runs

The deployed dashboard leads with **red urgent issues**, **amber alerts**, human
review and portfolio coverage, with an evidence-linked priority worklist. Each medicine
is counted once at its highest operational severity; this is not clinical prioritisation.
Detailed medicine stock is searchable and collapsed lower on the page.

The new `/simulations` page separates hypothetical pandemic-demand and 30-day
logistics-outage runs from existing recorded case-action receipts. Inputs, immutable
baseline ID/hash, separate Fabric outputs, comparisons, run history and compute consent
are implemented. The dedicated notebook and scoped permissions are deployed, and the
actual managed-identity/private-storage preflight passed. The original 27 October
failure was fixed by the notebook-specific parameter API. The 16 November pandemic
run completed, with all 50 numerical comparisons independently verified and F2
paused afterwards. Run is enabled for owner-confirmed manual use until the current
data/billing gate expires. No local result is labelled as Fabric execution.
See [scenario behaviour, local checks and hosted connection gates](docs/scenario-planning.md).

### Long-range forecasting (deployed 16 October 2026)

The hosted Fabric provider supersedes the original history/model below: it has 156 weekly observations per medicine and a seasonal/recent-demand baseline with rolling-origin six/eight-week demand evaluation. The interface displays the actual method and history length. Planned receipts assume continued reorder activity; ranges are uncalibrated stress envelopes. All observations remain generated, not real-world model-quality evidence.

With the **Application/Replay provider**, each medicine has 26 weekly synthetic demand, receipts and supplier-lead observations, with a selectable 13- or 26-week outlook. A linear regression model fits demand against time using the historical demand observations; this is a small statistical learning model, not a language model inventing future stock. Weekly projected net inventory is starting stock plus planned receipts minus predicted demand. Negative net balance means cumulative unmet units, not negative physical stock. Current stock cover remains separately visible. The remaining paragraphs in this subsection describe that original provider.

The dashboard highlights the 6–8-week warning window, shows first projected shortfalls and a higher-demand stress scenario, and exposes historical data and future delivery assumptions. Three-week delivery interruptions are explicitly scripted synthetic scenarios, not AI-discovered supplier failures. Historical receipts and supplier lead times are displayed as context but are not fitted model features. Current case assessments still use their original snapshot-based rules; this dashboard forecast does not change their proposals or approval logic.

The stock overview spells out daily usage and days of supply, with a selected-medicine calculation and next planned delivery. "Stock lasts" excludes future deliveries; forecast shortage includes planned deliveries and changing demand. Warning colours indicate timing (within eight weeks, nine to 26 weeks, or none within 26 weeks), not clinical severity or confidence. Quantities are synthetic inventory units, not prescribing doses or patient counts.

The main chart overlays all six medicines with distinct colours and a clickable named legend. Clicking a stock row or legend entry updates the medicine-specific details and small daily stock-duration chart. The daily chart excludes deliveries; the longer-range charts include them. Portfolio lines show raw inventory-unit balances, not comparable clinical doses. The main and selected-medicine horizon controls stay synchronised; detailed demand history remains available under forecast evidence.

Rolling-origin backtests measure demand error at six and eight weeks ahead, refitting on observations before each origin only, against a last-observed-demand baseline. Weighted absolute percentage error is `100 × sum(abs(actual − predicted)) / sum(abs(actual))` across those test origins. These are demand errors on synthetic data, not shortage-detection accuracy or clinical evidence. Demand shading uses approximate regression residual ranges; cumulative stock shading is a stress envelope, not a calibrated probability. Weekly aggregation can hide within-week shortages. Forecast quality beyond eight weeks is not backtested; a six-month view is an extrapolation. Six months of synthetic history cannot validate annual seasonality or guarantee 6–8-week detection.

For genuine deployment assurance, connect uncensored demand (including unmet requests), stock movements, dated purchase orders and actual delivery/lead-time records; obtain substantially longer real history, validate data quality and run held-out rolling-origin evaluations of both demand and shortage warning lead time. Compare trend/seasonal baselines before choosing a more complex model. See [Microsoft's time-series cross-validation guidance](https://learn.microsoft.com/azure/machine-learning/how-to-auto-train-forecast) for forecasting evaluation patterns.

Locally with Application/Replay, choose **Normal shortage**, add a generated case and check shortage risk. Review the recommendation details and bilingual draft, then use the explicitly labelled simulation controls if you want to exercise the human decision flow. Try stale supplier, incompatible formulation and no-alternative cases. Hosted Fabric creates cases from the displayed, release-bound dataset instead. The architecture and operational details remain in this README and the linked deployment documentation for technical reviewers.

In another PowerShell window:

```powershell
& C:\src\supplyguard-copilot\scripts\Test-LocalJourney.ps1
```

This checks four scenario families, unapproved/tampered execution denial, allocation conservation, bilingual draft presence, idempotent simulated receipts and changed-source invalidation. Generated results remain in ignored `artifacts\local-validation`. This is not live-model evaluation.

## Architecture and Azure boundary

The reference design has six logical components: App Service (frontend/API), Durable Functions (workflow and specialists), Foundry inference, Azure SQL (case/approval ledger), Azure Data Lake Storage Gen2 (source releases), and separate Blob Storage (evidence). Entra ID and Monitor are cross-cutting; workflow backing storage and hosting plans are real additional resources.

Fabric is an additional analytical extension: a notebook persists Delta history and curated outputs, then publishes a verified private Azure serving release for the API. It does not replace SQL, the original case-source stage format or the five application-controlled specialists. Hypothetical scenario runs have separate storage and cannot become the operational baseline implicitly.

Local Replay runs in-process with file persistence instead of Azure SQL, Durable hosting and managed storage. It never silently switches into Live mode. The Live code uses Azure adapters; a hosted synthetic journey has been exercised, including human approval and simulated execution. The original drawing shows the **logical design** with historical status text; the dated [deployment record](docs/azure-deployment.md) is authoritative for current state. Production recovery and clinical assurance remain outstanding.

The approved infrastructure is represented by subscription-scope Bicep under `infra`. It is deployed in Sweden Central, with EU Data Zone inference and no Global fallback. SQL, OpenAI, Key Vault and storage public network access is disabled: nine private endpoints and seven private DNS zones connect the application subnets to dependencies.

### Configuration and operational limits

The environment-key catalogue is in `.env.sample`. This is documentation, **not an automatically loaded dotenv file**: ASP.NET Core uses environment variables with `__` for nested keys, or equivalent application settings. Never put real client secrets, connection credentials or storage keys in source.

Replay persists cases at `src\SupplyGuard.Api\App_Data\supplyguard.json`, evidence beneath `src\SupplyGuard.Api\App_Data\evidence`, and staged source releases beneath `src\SupplyGuard.Api\App_Data\source-releases`. Stop the server before removing that specific generated directory to reset; never reset a shared environment. `Replay__DataPath`, `Replay__EvidencePath` and `Replay__SourcePath` can specify isolated locations. Case files survive restarts, but the in-process investigation queue does not; this is not Durable execution.

Live requires an encrypted managed-identity SQL connection, separate source lake and evidence Blob endpoints, a permitted Foundry deployment, Entra web credentials and an explicitly allowed user object ID, plus both workflow/API audiences and managed-identity object IDs. Function hosting also needs its supported identity-based Durable backing storage and trusted authentication boundary. Configuration is not proof those permissions or network paths work.

The deployment selects the actual inference model. The displayed `ModelVersion` is **operator-declared metadata**, not a verified deployment query. The model adapter limits reported usage to 16,000 tokens, completion (including reasoning) to 3,000 tokens per call, six investigation rounds, 12 tool calls and 90 seconds; usage checks cannot reverse tokens already consumed. The supplier catalogue tool supplies deterministic policy results for exact copying, leaving communication drafting to the model. There is no automatic model/region fallback. Live still uses synthetic scenarios and simulated receipts.

Cookie-authenticated mutations require JSON, a custom request header and same-origin checks; this is not an antiforgery-token implementation. Azure authentication, allowed-user checks, caller identity, Cross-Origin Resource Sharing (CORS), forwarded headers and network restrictions must be exercised together before sharing the Azure URL.

Live startup initialises SQL tables/indexes, the evidence container and source filesystem. The application identity therefore currently needs SQL Data Definition Language (DDL) permissions plus storage create/read/write permissions; a separately privileged migration runner is a production improvement. The authenticated `/readyz` probes SQL, Blob and lake access without creating resources, but **does not call the model or probe the Durable host**. `/healthz` is anonymous liveness only.

Case-source releases use JSON stage envelopes with hashes, a manifest and a final `_PUBLISHED` marker. These remain distinct from the historical Delta tables and immutable Fabric serving payload. New Fabric case sources have unique IDs and fingerprint-bound dataset ID/hash provenance; existing cases and their original source hashes are preserved. Neither publication format is an independently immutable or legally sealed archive. The initial local scenario uses an adult capsule product, not a validated paediatric substitution example. Evidence downloads include decisions and simulation receipts.

## Evidence and trade-offs

| Topic | Evidence / limitation |
|---|---|
| Engineering results | [Recorded local validation](docs/build-status.md) |
| Actual Azure deployment | [Deployed resources, costs, verification limits and operator commands](docs/azure-deployment.md) |
| Architecture and editable drawing | [Architecture assets](docs/architecture/README.md) |
| Fabric analytical extension | [Persisted history, private serving, refresh and reporting boundaries](docs/fabric-extension.md) |
| Weekend operations | [Paused resources, remaining costs and manual resume](docs/weekend-mode.md) |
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
