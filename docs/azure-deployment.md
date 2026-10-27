# Azure deployment record

## Operational resume without redeployment - 27 October 2026

Started the existing Web and Function apps at the owner's request and published one
current-dated dataset using the retained validated Fabric workflow. No application
binary, frontend asset, configuration, SQL tier, identity or authentication setting
was deployed or changed. The uncommitted Fabric worktree is preserved.

Portal checks at 16:18 UTC confirmed Spark on-demand billing and capacity overage Off.
The pilot/full invocation published full release `sg-0667964d8b39cb8abea40f9c` at
16:37:03 UTC, SHA-256 `7ccd5076f71199793ad4adb6c695e145ae5963409fa9ecae0c630a684681c723`,
1,112,769 bytes. It has 1,542,637 records across 14 tables; authenticated serving
reports all 50 medicines with 156 history and 26 future weeks. Private write/read
and manifest publication validation passed.

F2 was paused in `finally` at 16:38:54 UTC and independently confirmed Paused.
Both application resources are Running; SQL remains Online/S0/250 GB. Anonymous
health/workspace/chat statuses are 200/401/401. Authenticated workspace, readiness
and chat configuration are 200; SQL/Blob/ADLS ready, dataset current.

The deployed index still has SHA-256
`50349B5177910407D61AEF2CADA35D0FC92941A9E642FF7C9915C3D2E5395E4E`;
the Nordic blend, flag, mountain image and chatbot launcher remain.
The chatbot dialog correctly reports its existing `notConnected` state: publishing
Lakehouse data is not conversational Fabric data-agent integration.

The original simulated case remains v5 with its original receipt and the other case
remains expired v4. The case JSON hash remained
`aaadf70326e6843968797fbbc191e867eae101ea23d33645308f70d645de3584`
across authenticated read-only acceptance. No case mutation, investigation, approval
or simulated execution was requested. Model inference and Durable execution were not tested.

Observations expire at **28 October 2026 00:00 UTC**; no automatic refresh is scheduled.
See [operational resume evidence](weekend-mode.md#resume-and-fresh-publication---27-october-2026).

## Nordic blend and overnight pause - 26 October 2026

At the owner's explicit request, published the approved dark-sidebar/aurora/copper design
and retained the newer live Fabric data provenance, immutable dataset-release bindings,
stale-source action gates and variable history lengths. The chatbot contract, account
identity, page routes and conversation persistence remain intact. Source commits `e7aaa8c`
and `125f430` are pushed to `samgoudie-webapp-redesign`.

The four-file, no-clean/no-restart static rollout completed at 22:15 UTC. Live assets
`index-DRj73DYo.js`, `index-C8sRcSs5.css` and `norway-fjord-C66y0MhZ.jpg` matched their
validated SHA-256 values. The index hash is
`50349B5177910407D61AEF2CADA35D0FC92941A9E642FF7C9915C3D2E5395E4E`.
Health was 200, anonymous workspace/chat access 401, and both existing page routes 200.
All 86 non-frontend files were byte-identical before/after, including the current API/Core
binaries. No backend, configuration, case or dataset writes were deployed.

After verification, the owner's reversible pause instruction was applied. ARM confirmed
both Web and Function apps **Stopped** at 22:16:54 UTC; Fabric capacity `fabsgdevdef4`
was already **Paused** and remains so. The app is intentionally unavailable until resumed.
SQL, storage, networking and identities remain provisioned; their charges and App Service
plan charges continue. No resources or datasets were deleted or downsized.

Current dataset observations expire at 27 October 00:00 UTC. A later-day resume therefore
requires a fresh approved publication, not only starting the apps. The Fabric workflow
remains in the retained SupplyGuard resume worktree. See [restart instructions](weekend-mode.md#overnight-pause---26-october-2026).

## Nordic dashboard and chatbot-preserving release - 26 October 2026, 17:41 UTC

Published the approved compact dashboard, Forecast explorer and Shortage cases design
with the Norwegian-flag shield, original wordmark and owner's mountain/fjord photograph.
The integrated source is pushed to `samgoudie-webapp-redesign` (`ca998eb`).
Existing chat, account identity labels, `/outlook` and `/cases` deep links, medicine/case
queries, browser history and forecast-horizon persistence are retained.

This was a frontend-only rollout: three hashed assets were deployed and checked before
the index was switched, using Entra-authenticated App Service static-file deployment
with cleaning and restart disabled. No infrastructure, Functions, API binary, settings,
authentication or stored-data changes were deployed.

Live assets are `index-BNmuR0LN.js`, `index-bTOJNWot.css` and
`norway-fjord-C66y0MhZ.jpg`. The live index SHA-256 is
`D60B415983D861911432FABC1523664106B629067B587D88772C4A433A55F8EF`.
Public health is 200; anonymous workspace/chat access is 401; both existing page routes
return 200. The Browser panel confirmed the new frontend; an already-open tab may need
a hard refresh.

Pre/post full-site archive comparison confirmed that all 128 non-frontend files,
including both application DLLs and all 38 App_Data files, are byte-identical.
The existing chatbot was not erased or replaced. Its read-only answers, context and
conversation persistence passed local browser and HTTP checks; all 32 domain/chat
tests passed. The embedded live browser was unauthenticated, so signed-in hosted
chat interaction is not claimed as verified. Hosted chat retains its existing
disconnected-Fabric notice rather than receiving a fabricated Replay fallback.

Runtime roles and disabled SCM basic publishing were rechecked unchanged.
The previous exact static index and complete live-site backup are retained for recovery.
See [App Service file deployment](https://learn.microsoft.com/azure/app-service/deploy-zip#deploy-individual-files).

## Manual resume - 26 October 2026

The documented resume script restored the existing database to S0/250 GB and started both application resources. Liveness is HTTP 200; anonymous workspace and Function access return HTTP 401. Authenticated workspace and backing-service readiness return HTTP 200, and the six-medicine dashboard renders. The existing case remains version 5, `simulated`, with its original receipt. No cases or deployed packages were changed.

The first web container hit its startup timeout before a subsequent startup recovered. This is not evidence that model inference or a new Durable investigation was exercised. Temporary diagnostic filesystem logging was restored to `Off`. See the [resume execution record](weekend-mode.md#resume-execution---26-october-2026) and [Fabric prerequisite findings](fabric-extension.md#preflight---26-october-2026). The running state supersedes the weekend state below.

## Weekend mode - 16 October 2026, 15:55 BST

The user requested reversible weekend savings. Web and Function apps are stopped; SQL was reduced from S0 to Basic after checking approximately 23 MB of used storage, and is Online with its temporary 2 GB limit. Data, networking and authentication resources were retained. B1 hosting, private networking and storage charges continue. This state supersedes the running-state checks below until Monday resume. See [weekend mode and the restore script](weekend-mode.md); startup is manual, not scheduled.

## Latest dashboard release - 16 October 2026, 15:10 BST

The public application now includes six months of synthetic history, selectable 13/26-week forecasts, a six-colour all-medicine stock-balance chart and selectable medicine-specific details with small daily stock-duration charts. Labels explain units used each day, supply without deliveries, next planned delivery and the distinction between current cover and delivery-aware forecast shortages.

App Service OneDeploy `0bcf7ebd-5d87-478f-8b65-aad53e4133cb` completed at `2026-10-16T14:10:01.1303744Z`, status 4, complete true, active true. ZIP SHA-256: `43EA28CFCC9943467EDD0DF4D4869C10799E62D385B499B033F3AFF95DEED291`, 8,057,391 bytes. Exact live assets: `index-7U-BvUQl.js` and `index-D28cN--W.css`.

Authenticated live checks selected all six medicine rows and confirmed the correct detail name and individual daily chart. The main graph has six distinct colours; both horizon controls synchronise to 26 weeks and all six series have 27 points. Each API medicine contains 26 history and 26 forecast weeks. Liveness is HTTP 200, anonymous workspace HTTP 401, and runtime identity roles remain unchanged. No horizontal page overflow at the observed 737-pixel viewport.

The existing hosted case remains version 5, simulated, receipt `sim-ef8f55ea3e844c9092843207936be0f4`, unchanged from the pre-release baseline. This user-generated state supersedes earlier pending-proposal observations below. No hosted cases were mutated by this release. Infrastructure, authentication, Functions and models were not changed; no new resources were created.

The intermediate clarity deployment (`72faee65-1feb-4a35-ae5e-a5fdbaa416e6`) initially served new static files alongside the old API process. An explicit App Service restart loaded the matching forecast assembly; authenticated verification then passed before the final portfolio revision. Deployment acceptance alone is not treated as application readiness.

Forecasts remain synthetic statistical demonstrations. Scripted delivery interruptions and synthetic demand backtests are not proof of real-world six-to-eight-week shortage detection. Existing current-stock case/approval rules are separate.

Recorded **16 October 2026**. **Infrastructure and hosted investigation verification succeeded.** The proposal remains at the human decision boundary; no approval or simulated execution has been performed. This is not a compliance certification.

## Deployment identity

| Setting | Value |
|---|---|
| Subscription | ME-MngEnvMCAP246494-sagoudie-1 |
| Subscription ID | `837e8181-490b-4b26-88de-1e3a895924e0` |
| Directory | `b1687307-eff6-4c06-98a5-b11dd5b1c503` |
| Resource group | `rg-supplyguard-dev-def4` |
| Hosting region | Sweden Central |
| Application | https://app-supplyguard-dev-def4.azurewebsites.net |
| Authorised user | `sagoudie@MngEnvMCAP246494.onmicrosoft.com` |

[Resource group in Azure](https://portal.azure.com/#@/resource/subscriptions/837e8181-490b-4b26-88de-1e3a895924e0/resourceGroups/rg-supplyguard-dev-def4/overview)

## What exists

| Service | Actual deployment |
|---|---|
| Web/API | `app-supplyguard-dev-def4`, Linux App Service B1 |
| Durable workflow | `func-supplyguard-dev-def4`, Flex Consumption, 2,048 MB, no always-ready instances |
| SQL | `sql-supplyguard-dev-def4`, `SupplyGuard`, Standard S0, Entra-only |
| Source lake | `stsglakedevdef4`, Data Lake Storage Gen2 |
| Evidence | `stsgevidencedevdef4`, separate Blob Storage account |
| Durable backing | `stsgworkflowdevdef4`, separate Blob/Queue/Table storage |
| Inference | `ai-supplyguard-dev-def4`, primary `gpt-5.4-mini` / `2026-03-17`; comparator `gpt-5-mini` / `2025-08-07` |
| Secrets | `kv-supplyguard-dev-def4`, private endpoint and Entra role-based access |
| Monitoring | `log-supplyguard-dev-def4`, `appi-supplyguard-dev-def4` |
| Networking | `vnet-supplyguard-dev-def4`, nine private endpoints, seven private DNS zones |

Both model deployments are **DataZoneStandard**, capacity 50, pay-per-token rather than reserved throughput. EU Data Zone inference may process within the EU outside Sweden; there is no Global inference fallback. Flex's maximum of 40 instances is a scaling limit, not 40 continuously billed instances.

The [simple architecture drawing](architecture/supplyguard-architecture.png) shows six logical components, not the total billable resource count. API-owned SQL/lake/evidence access and authenticated workflow callbacks are distinguished. The editable SVG and Excalidraw sources are beside the PNG.

## Observed checks and decision boundary

The API returns HTTP 200 liveness. Unauthenticated workspace/readiness calls and the Function gateway return HTTP 401. Static assets render, and the login link reaches the correct tenant's authorisation-code flow with Proof Key for Code Exchange (PKCE). The authorised user signed into the `Azure Live` workspace and inspected the synthetic case and pending proposal. The Key Vault credential reference reports `Resolved`.

The API successfully initialised SQL, evidence and lake dependencies after restoring the human SQL administrator. Temporary managed-identity administrator access and the startup probe are both disabled. Storage shared-key access is disabled, and SQL/OpenAI/Key Vault/storage public network access remains disabled. SCM/FTP basic publishing is disabled on both compute apps. App Service code was published through the Entra-authenticated ZIP route; Functions used the documented `config-zip` route after a temporary SCM publishing enablement, then the policy was restored to disabled and verified. The gateway source fix remains uncommitted locally, so the deployed Functions package is newer than the repository's published commit.

Both real models passed one normal-shortage probe, including strict numeric, source-evidence and bilingual-output validation. Primary: 4,398 input / 657 output tokens, four model calls and four tools, 8.284 seconds. Comparator: 5,037 / 1,651 tokens, four calls and four tools, 14.072 seconds. These are individual observations, not a benchmark or clinical evidence.

**Hosted test:** one synthetic `MED-1042` Normal shortage case (Amoxicillin 500 mg capsules) was created and investigated. After correcting the gateway's Flex Consumption authentication guard, telemetry recorded a scheduled Durable instance, a successful `BeginAnalysis` activity (11.111 seconds), and a subsequent successful orchestrator invocation. The authorised user then confirmed the persisted status is `Awaiting Approval`, read proposal v3 and reviewed its evidence and English/Norwegian drafts. Case metrics report 4 model calls, 4 tool calls, 5,205 tokens and 7.3 seconds. No approval, rejection or simulation was performed; simulated receipts remain zero.

The proposal shows 160 units on hand at 40 units daily demand (four days' cover), and two synthetic eligible compatible sources: Nordic Medical Supply (120 units, two-day lead) and Arctic Health Wholesale (75 units, four-day lead). The proposed regional quantities are North 80, Central 60 and South 40 units. These are synthetic recommendations only, not a purchase or stock movement. The UI explicitly says the Norwegian draft has not had professional translation validation.

A narrowly scoped gateway diagnostic change was built with zero warnings/errors and deployed through the documented ZIP route after the first deployment interface returned HTTP 415. Live logs confirmed the earlier rejection reason: the guard incorrectly required `WEBSITE_INSTANCE_ID`, which was absent on this Flex Consumption app. The change removes only that invalid check; it retains Easy Auth enablement, the platform-injected principal, exact API managed-identity object ID and tenant matching. Structured logs omit claims, tokens, prompts and payloads. The Function package is now published and SCM publishing credentials were restored to disabled and verified. No approval or real-world action was performed.

A bounded API filesystem-log check at warning level did not expose outbox/gateway errors or HTTP response telemetry; the API's original filesystem logging setting (`Off`) was restored and verified. It did surface older platform startup-failure entries from earlier that morning, but the API currently returns HTTP 200 liveness and the authenticated workspace remains available; those historical entries do not establish the current workflow cause.

**Human decision boundary:** proposal v3 is displayed as expiring at 17:00 on 16 October 2026 (local time). Approve, reject, execute and evidence-change controls were left untouched. Approval and simulation, cloud idempotency and source-change invalidation remain untested in Azure; no real-world action was performed.

Local regression remains separate: 12 domain tests and 30 Replay journey assertions passed. See [build evidence](build-status.md).

## Employee dashboard release - 16 October 2026, 14:41 BST

Published the dark employee-facing dashboard, original capsule illustration, interactive stock-runway chart and six-medicine demonstrator catalogue to the existing App Service. Azure architecture, model and agent telemetry are no longer shown in the employee work surface. Medicine identifiers, stock, demand and supplier figures remain synthetic; the chart assumes constant demand and no replenishment.

OneDeploy `c33138be-c90d-42ca-9155-43b25d606b3e` completed successfully. Liveness returns HTTP 200, unauthenticated workspace requests return HTTP 401, and the exact release JavaScript/CSS assets are served. Authenticated verification at 14:43 BST returned HTTP 200 and displayed all six medicines. The dark theme, illustration and hidden technical navigation were confirmed; selecting Salbutamol updated its chart to 45 units, 15/day and three days' illustrative cover. The existing case version, status and receipt matched the pre-release baseline. No authentication settings were weakened.

Before deployment, the authenticated workspace contained one existing case at version 5, status `simulated`, with a simulated receipt. That state supersedes the earlier pending-proposal observation above; it existed before this release. This release did not approve, execute or otherwise mutate hosted cases.

Frontend build, 13 domain tests, six real local API medicine/source checks, invalid-medicine rejection and the existing 30 local Replay journey assertions passed. The existing isolated .NET SDK was used. Local `App_Data` fixtures are now excluded from the API publish package. Infrastructure, Functions and model deployments were not changed; no new recurring resources were added.

## Cost estimate

Allow **£85-£150/month before VAT and unresolved incremental Defender charges**, assuming continuous hosting and small demonstration usage. App Service, SQL, nine private endpoints and seven DNS zones contribute approximately **£72.96/month** before variable compute, storage, logs, inference and traffic. Private networking/DNS alone is approximately **£51.92/month**.

The accepted primary-model probe equates to approximately **0.52p** at the retrieved uncached token rates, excluding earlier failed attempts. It is not an Azure invoice or a reliable per-case average. Existing Defender protections were not disabled; scanning and post-trial security charges need an actual price-sheet/billing review. See [the dated cost model](cost-model.md).

## Redeploy code

These commands target this specific capstone. Use the isolated Azure CLI profile; a fresh workstation must authenticate to the stated directory/subscription first. The identity bootstrap scripts also deliberately target this environment and require their own Graph permissions.

```powershell
$env:AZURE_CONFIG_DIR = 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\.azure-capstone-auth'
$repo = 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\supplyguard-copilot'
Set-Location $repo
& "$repo\scripts\Build.ps1"
dotnet publish "$repo\src\SupplyGuard.Api\SupplyGuard.Api.csproj" -c Release -o "$repo\.artifacts\api"
dotnet publish "$repo\src\SupplyGuard.Functions\SupplyGuard.Functions.csproj" -c Release -o "$repo\.artifacts\functions"
foreach ($name in @('api', 'functions')) {
    $zip = "$repo\.artifacts\$name.zip"
    if (Test-Path $zip) { Remove-Item -LiteralPath $zip }
    [IO.Compression.ZipFile]::CreateFromDirectory("$repo\.artifacts\$name", $zip)
}
```

Package the **contents** of each publish directory at the ZIP root; replace the two named ZIP files rather than nesting the publish directories. Then use the same successful publishing commands:

```powershell
az webapp deploy --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -g rg-supplyguard-dev-def4 -n app-supplyguard-dev-def4 --src-path "$repo\.artifacts\api.zip" --type zip --async true --track-status false --enable-kudu-warmup false
az functionapp deployment source config-zip --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -g rg-supplyguard-dev-def4 -n func-supplyguard-dev-def4 --src "$repo\.artifacts\functions.zip" --build-remote false --timeout 300
```

An asynchronous upload is not a health check: inspect package completion, liveness, authentication and the real application journey afterwards. Keep `bootstrapSql=false` and `runDeploymentProbe=false` outside a controlled diagnostic/bootstrap window.

## Post-deploy recommendations

1. **Decide whether to approve the simulation**: the authorised user has reviewed the pending synthetic proposal in `MED-1042`. Approval and simulated execution are deliberately not automatic; if the four-hour proposal expires, create and investigate a fresh synthetic case before any decision. Then check duplicate execution and source-change invalidation only after an explicit human decision.
2. **Upgrade the supported .NET baseline before end of support** (medium effort; App Service and Functions): .NET 8 support ends in November 2026. Validate the later isolated Functions runtime before production.
3. **Complete clinical and security assurance** (high effort): obtain genuine practitioner feedback and resolve legal classification, clinical acceptance and operating responsibilities. Synthetic capstone evidence is not certification.
4. **Resolve operational limits**: rotate the three-month Entra credential before expiry, review Defender costs, separate schema migrations from the runtime identity, and choose production deletion/recovery controls. The vault currently has seven-day soft delete but no enabled purge protection; there is no multi-region failover.

Optional follow-on assessments: `azure-compliance` for a deployed compliance scan, `azure-resource-visualizer` for a resource-level diagram, and `azure-upgrade` for runtime planning. These have not been run as production assurance. The current diagram and threat model do not replace those checks.

## Cleanup commands — operator-only, not executed

Deleting the resource group destroys the application's data and resources. Check the subscription and resource group before running anything. Stopping only the web app does not stop its App Service plan charges.

```powershell
az group delete --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -n rg-supplyguard-dev-def4 --yes --no-wait
```

Review matching groups first; the second command removes **every group** tagged to this onboarding session:

```powershell
az group list --subscription 837e8181-490b-4b26-88de-1e3a895924e0 --tag app-onboard-session-id=def425ab-4ce0-4230-8d4f-4ce6801b751d --query "[].name" -o tsv
az group list --subscription 837e8181-490b-4b26-88de-1e3a895924e0 --tag app-onboard-session-id=def425ab-4ce0-4230-8d4f-4ce6801b751d --query "[].name" -o tsv | ForEach-Object { az group delete --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -n $_ --yes --no-wait }
```

No orphan resource groups were retained. Entra application registrations and their credentials are directory objects outside the resource group; resource-group deletion does not remove them. Review those separately rather than deleting unrelated tenant objects.

## Official references

- [Deploy ZIP packages to App Service](https://learn.microsoft.com/en-us/azure/app-service/deploy-zip)
- [Durable Functions](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-overview)
- [Reasoning-model request parameters](https://learn.microsoft.com/en-us/azure/foundry/openai/how-to/reasoning)
- [CREATE USER and external identities](https://learn.microsoft.com/en-us/sql/t-sql/statements/create-user-transact-sql)
- [Key Vault soft delete and purge protection](https://learn.microsoft.com/en-us/azure/key-vault/general/soft-delete-overview)
