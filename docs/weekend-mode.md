# SupplyGuard reversible pause and resume

## Chat recovery - 23 November 2026

The owner approved resuming the existing F2 capacity and leaving it running for
chat, with ongoing capacity charges. The previously enabled chat flag was not
changed. Capacity overage and on-demand billing were observed Off; no billing,
identity, permission or data settings were changed.

The published Fabric agent became available through the signed-in user's
delegated identity. One read-only synthetic stock question returned 8,980 units
for Paracetamol, matching the verified snapshot for release
`sg-6f0205ada0c919ca62c86bc7`. This snapshot is generated data, not current
medicine availability. Governance has previously paused this capacity around
00:37 UTC; the resume is not a permanent exemption or automatic restart.

## Availability caveat and recovery - 18 November 2026

MCAPSGovernance-AutomationApp explicitly paused F2 at 00:38 UTC despite the
owner's leave-running preference. Non-expiring data and website access were
unaffected, but delegated Fabric chat was unavailable. The owner approved a
normal daytime resume and existing-B1 Always On; F2 is Active again and chat
discovery is healthy. All case/data/result hashes and 42 app settings are intact.

**Always On is not a governance exemption.** The lab can pause Fabric again.
Unattended overnight chat needs a supported exemption approved by the governance
owner, or an appropriately approved subscription. Do not remove governance
permissions/tags, add automatic resume or claim the issue permanently fixed.
No such exemption or workaround was applied. Capacity billing resumes while Active.
See [audit and recovery](azure-deployment.md#overnight-governance-shutdown-and-daytime-restore---18-november-2026).

## Current acceptance checkpoint - non-expiring snapshots, 17 November 2026

The verified synthetic dataset does not expire. Refreshes are **manual only**;
the proposed native schedule was never enabled. Current release
`sg-a7f878db29368ed6475f3907` retains its actual 18:31:17 UTC snapshot date and
18:40:48 publication time. No daily freshness renewal is needed.
Pausing F2 does not make the private serving copy expire or prevent website access;
it does make delegated Fabric chat unavailable until capacity is resumed.

`StandingF2Only` replaces daily billing attestation only by explicit owner opt-in.
It is revocable, not automatic switch verification or a spending cap. Existing
per-run paid consent, source pinning, owned cleanup and job deadlines remain.
The one approved seven-day/+10%-demand MED-1042 simulation completed, matched
independent calculation and left shared active F2 running without claiming it.
All original cases and saved results are unchanged.

F2 remains Active for chat until the owner requests pause, with ongoing capacity
billing. No refresh task will automatically resume it. A manually confirmed
scenario can still resume paused capacity, own that work and pause it afterwards.
To revoke new scenarios use `ScenarioRunner__Enabled=false`; history/cancellation/
cleanup remain available. No email/Teams notification or background News refresh
is configured. See [current deployment evidence](azure-deployment.md#non-expiring-snapshots-and-manual-refresh---17-november-2026).

## Earlier acceptance checkpoint - 17 November 2026, 16:17 UTC

At 16:17 UTC the owner-approved Fabric chat repair is verified and F2 is **Active**,
explicitly left running until the owner asks for pause. Base capacity billing
continues. `Chat__Enabled=true`; no other setting/slot flag changed.
A real delegated chat answer matches today's release and independent SQL stock
calculation. No cases, approvals, receipts or saved simulations changed.

Stale SQL endpoint metadata was refreshed without recreating tables or regenerating
data. The agent's malformed source-map wrapper was removed while preserving the
same eight selected tables and instructions. The only API code change is
content-free response-failure diagnostics. No permissions, networks, identities or
fallback provider changed. See [chat recovery](azure-deployment.md#fabric-chat-recovery---17-november-2026).

No automatic schedule exists. Observations still expire at **18 November 00:00 UTC**;
leaving capacity active does not refresh data. Later manual publications must verify
matching SQL/serving releases before accepting chat. Pausing F2 again makes the
Fabric agent unavailable but does not stop the website or News.

## Earlier acceptance checkpoint - 17 November 2026, 13:17 UTC

The owner-approved prevention app/Functions release and one paid pilot/full
publication completed. Current schema-2 release `sg-1a83df71f67f7087f60d7462`,
SHA-256 `4083ee122d9e19a27409661312133d1ddb7248e48c37866e97e2538a363cf535`,
was published at 13:15:14 UTC. Its AsOf remains 17 November 00:00 UTC:
current-data freshness expires at **18 November 00:00 UTC**.

F2 was Paused at 13:17:14.827 UTC, independently confirmed at 13:17:15.472 UTC
and by a separate ARM readback. Authenticated workspace/readiness return 200 while
paused. Both hosts are Running and all six Functions indexed.
The live 50-medicine mix is 35 stable, 10 positive-stock warnings in weeks 6-8,
three positive-stock near-term risks and two existing shortages.

The explicit read-only historical path remains usable after freshness expiry if
integrity checks pass; it does not authorise case changes or paid runs. There is
no automatic fallback, recurring refresh or freshness extension. All five cases,
original receipt and saved pandemic source/result are unchanged. Old case evidence
must be explicitly refreshed/reassessed rather than silently migrated.

Delegated Fabric chat/research, News and the authentication fix are preserved.
No live model/regulator/News request was made for this acceptance. Fabric chat
still needs active capacity and delegated consent; do not resume capacity just to
make the paused-dashboard result look like a chat acceptance. New scenarios remain
blocked by the expired billing attestation. No role, SQL or network change was made.
The owner-approved archived Functions recovery limitation is recorded in the
[production release record](azure-deployment.md#prevention-first-production-release---17-november-2026).
No GitHub push/merge or schedule was performed.

## Earlier acceptance checkpoint - 17 November 2026, 11:12 UTC

Sign-in was recovered with the separately approved missing Entra Instance setting.
The owner then approved one current-dated pilot/full synthetic publication and pause
afterwards, including on failure. Current release `sg-05258de30c4fc3406b534811`,
SHA-256 `d3bda9999b84a1921287708375a5bcb8126081c3ef52eff014d292667ec4be70`,
was published at 11:10:35 UTC. Its AsOf is 17 November 00:00 UTC, so the existing
freshness policy expires it at **18 November 00:00 UTC**.

The publisher confirmed F2 Paused at 11:12:23 UTC; outer cleanup independently
confirmed it at 11:12:24 UTC. Workspace/readiness return 200 while paused and the
dashboard shows the signed-in user without an error. All five cases, original
receipt and saved pandemic comparison are unchanged. No source was migrated.

No application deployment, role/network/SQL change, model/News request, new scenario
or schedule was made. The newer deployed build is preserved; chat/News availability
is not asserted by this data recovery. Scenario billing attestation was not extended.
See [current publication and boundaries](fabric-extension.md#latest-baseline-publication---17-november-2026).

## Historical acceptance checkpoint - 16 November 2026

At 15:09 UTC authenticated workspace/readiness, verified-data live chat and scenario
configuration return 200. SQL is Online/S0 and F2 is independently Paused. Do not use
the earlier incident notes below as the current application-availability result.

Baseline `sg-78dfb07ba896d7b679f78ce7` was published at 10:23:39 UTC; observations
expire **17 November 00:00 UTC**. The owner-approved pandemic run
`5c180c25b6ff45d880064bf615238f02`, job `c71d0657-55c5-4519-bdfe-3dc4da1654ac`,
completed at 12:27:39 UTC. Independent monitoring confirms F2 Paused at 12:29:16 UTC.
The result covers all 50 medicines/182 days, +50% demand for days 1-30 with unchanged
receipts; 45 medicines reach shortfall earlier and five were already at zero.
All result curves match independent execution of the unchanged deterministic engine.

Run remains enabled for manually confirmed paid scenarios at the owner's explicit
request. Billing attestation expires at 17 November 00:00 UTC; it is not automatic
billing-switch discovery. Completed history remains readable after baseline expiry.
No automatic publication or scenario schedule exists. A subsequent day requires fresh
billing-control checks and an approved current-dated baseline, not just starting the apps.

Live chat uses the existing model, managed identity and verified private serving copy,
and does not require active F2. It interprets bounded supply questions; application code
calculates all facts/citations. There is no direct conversational Fabric-agent connection.
It refuses stale source/model errors instead of substituting Replay.

The owner separately approved three new version-1/open cases: Amoxicillin, Metformin,
Finasteride. They remain uninvestigated/unapproved with zero model calls. The original
case versions/receipt are intact. The pandemic run did not change any of the five cases
or the baseline pointer. No SQL tier, identity, network or authentication change.

Evidence and exact recovery packages:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\resume-20261116`.
See [deployment acceptance](azure-deployment.md#live-chat-and-pandemic-acceptance---16-november-2026).

## Resume and recovery - 16 November 2026

The owner approved a fresh baseline, bounded diagnostics and at most one corrected
scenario. Existing Web/Functions were already Running, SQL Online/S0 and F2 Paused.
Current portal checks explicitly confirmed Spark on-demand and capacity overage Off.
The unchanged pilot/full publication completed with release
`sg-78dfb07ba896d7b679f78ce7`, SHA-256
`ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
published at 10:23:39 UTC. It expires **17 November 00:00 UTC**. Authenticated
workspace returned 200 with 50 medicines and unchanged case/user fingerprints and
receipt. F2 was confirmed Paused by both the publication and independent outer cleanup.

Retained Spark stdout identified the original scenario failure at the first
`run_id` guard. The owner approved a minimal notebook-specific API endpoint correction.
Its DLL/PDB-only deployment preserved all other files, but the app replacement
container failed opening SQL with TCP Provider error 35 / connection reset by peer.
A scoped app restart was attempted without modifying SQL, networking or authentication.
The owner then approved restoring the exact immediate pre-change API files.
Rollback completed at 10:39:22 UTC; all **94 site files** matched today's backup at
10:40:37 UTC. At 10:42:37 UTC, the bounded authenticated recovery check had not
recovered; platform logs confirm the restored container also failed startup. Do not
claim readiness from the successful rollback upload or ARM Running state.

New scenario runs remain disabled, F2 Paused, and the corrected scenario attempt has
not been used. Do not start it before authenticated workspace/preflight recover.
Do not treat the fresh baseline as a successful what-if result or deploy an older
UI/Fabric reader. The one-line source correction remains local, not live.

At 10:48:32 UTC, app liveness recovered (HTTP 200); anonymous workspace correctly
returns 401. Signed-in workspace acceptance still needs verification. No additional
deployment, SQL/network/authentication change or browser-tab reopening was performed.

See the [current deployment/recovery record](azure-deployment.md#fresh-publication-and-api-recovery---16-november-2026).
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\resume-20261116`.

## Scenario rollout checkpoint - 27 October 2026

The owner stopped for the night after the one approved hosted acceptance attempt.
No further diagnostic resume or paid retry was approved. At **19:49 UTC**, an independent
ARM read confirms the existing Sweden Central F2 `fabsgdevdef4` is **Paused**.
`ScenarioRunner__Enabled=false`; validated private history remains available.
The failed run is terminal, `ownsCapacity=false`, with no result hash.
At 19:52 UTC the existing Web/Function apps are independently confirmed **Running**;
they were not stopped in this checkpoint. The verified session-specific local API
process was stopped; preview/tunnel ports 5221, 5223 and 5231 have no listeners.
App Service plan, SQL, storage/networking and any smoothed-usage settlement charges remain;
pausing Fabric is not a claim that the whole application costs nothing.

The deployed front page now leads with red urgent priorities and amber alerts; detailed
stock is lower and collapsed. The separate `/simulations` page, original Nordic shell,
flag, mountain banner and chatbot are present. Hosted chat remains `notConnected`.
Do not roll back to the older API/backend or redeploy an older UI to resume.

The actual app managed identity passed capacity/notebook/job reads, a private scenario
Blob write/read, and an unchanged baseline-pointer check while F2 was paused. The dedicated
scenario notebook is `ba655025-a7ee-41d5-9c38-6540f8ab2e45`; do not overwrite the baseline
generator `104326f7-54e8-4bd5-8e79-f8cc78375884`. Creating the new item required a brief
bounded activation followed by a confirmed pause; no Spark job was submitted in that setup.

The one accepted test used Paracetamol `MED-2057`, 100% receipts disruption for exactly
30 days, against the unchanged 27 October baseline:

- Run: `f3a08c9f47964080b2177d2fb2909eec`.
- Fabric job: `828e3397-e639-4cf6-b1fa-6ad1793f9965`.
- Spark root activity: `252c4a9d-c215-4e8e-b3ab-69e42f1b6db3`.
- Ended Failed at 19:25:18 UTC, `System_Cancelled_Session_Statements_Failed`.
- The workflow confirmed terminal failed state/ownership release at 19:26:48 UTC;
  an independent monitor confirmed F2 Paused at 19:26:54 UTC.

The underlying cell exception is **not known**. Detailed notebook execution and Livy
endpoints returned `CapacityNotActive` after pause. Do not silently resume to inspect them,
invent a root cause or treat this as a completed comparison. No successful result or
scenario Delta/manifest publication has been accepted.
Authenticated run history at 19:52 UTC contains only this terminal failed run and no
unfinished scenario or retained capacity owner.

At 19:49 UTC authenticated workspace remains HTTP 200 on
`sg-0667964d8b39cb8abea40f9c`, payload SHA-256
`7ccd5076f71199793ad4adb6c695e145ae5963409fa9ecae0c630a684681c723`.
Case fingerprint remains
`aaadf70326e6843968797fbbc191e867eae101ea23d33645308f70d645de3584`;
user fingerprint remains
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`.
The original v5 simulated receipt `sim-ef8f55ea3e844c9092843207936be0f4` is intact.
Baseline observations still expire at **28 October 00:00 UTC**, not 24 hours after
the scenario or deployment. No refresh or recurring work was created.

### Continue another day

Read this checkpoint and the latest deployment record first. Keep new runs disabled.
Preserve the deployed API/Function packages and main's reconciled foundation/UI source.
First seek current approval for any paid work; yesterday's single-run approval is used.
Recheck Spark on-demand and capacity overage explicitly Off before any attestation.
Use read-only persisted diagnostics where possible; if active capacity is required,
obtain a bounded diagnostic window and any corrected retry approval before resuming.
Another-day operational acceptance also needs a fresh current-dated baseline through the
unchanged validated publication workflow; its current release will have expired.
Do not change SQL tiers/authentication, create other compute, alter cases or schedule refresh.
Ensure the existing F2 pauses after every approved bounded workflow, including failures.

Evidence and exact rollback packages are retained at:

`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\scenario-hosted-20261027`

See the [deployment record](azure-deployment.md#executive-dashboard-and-scenario-rollout---27-october-2026)
for package IDs, hashes, scoped grants and recovery details.

## Resume and fresh publication - 27 October 2026

The owner authorised restarting the existing Web/Function apps and one fresh,
current-dated publication, with Spark on-demand billing and capacity overage Off.
No application code was deployed, SQL tier or authentication changed, or existing
cases mutated. The retained Fabric foundation and newer UI/scenario source have
since been committed and reconciled; that source integration does not deploy code.

Read-only inspection of the exact F2 capacity in the Fabric portal at 16:18 UTC
confirmed Apache Spark on-demand billing **Off**, capacity overage **Off**,
rolling threshold **0 CUhr** and disabled Apply. The apps were started with their
existing scoped `start` commands. SQL remained Online/S0/250 GB.

The unchanged `Publish-FabricScenario.ps1` was invoked exactly once with
`-AsOf '2026-10-27' -Resume -Execute -CapacityBillingVerified` and the existing
authorised administrator/publisher parameters. Its pilot and full jobs completed.
The full release is `sg-0667964d8b39cb8abea40f9c`, SHA-256
`7ccd5076f71199793ad4adb6c695e145ae5963409fa9ecae0c630a684681c723`,
1,112,769 bytes, published at 16:37:03 UTC. It contains 1,542,637 records across
14 tables for 50 generated medicines, 156 history weeks and a 26-week forecast.
Private storage write/read passed. The source hash matches the prior validated generator.

The workflow's `finally` block confirmed F2 **Paused** at 16:38:54 UTC; a separate
ARM read independently confirmed that state after authenticated acceptance.
The Web and Function apps remain **Running** and consume their normal ongoing costs.
Freshness is measured from **27 October 00:00 UTC**, so this release expires at
**28 October 00:00 UTC**, not 24 hours after publication. No recurring refresh exists.

After reviewer sign-in, workspace, readiness and chat-configuration requests returned
200. SQL/Blob/ADLS checks are ready and operational data is current. The two saved cases
retain their previously documented states: simulated v5 with the original receipt,
and expired v4 from yesterday's existing deadline timer. Their JSON fingerprint remained
unchanged across read-only acceptance; no case action was invoked.

The original deployed index hash still matches the approved blend. Flag, mountain banner,
sidebar and aurora are present. Ask SupplyGuard opens with its six prompts, but
`available=false`, `mode=notConnected`: conversational Fabric data-agent integration
remains outstanding and no Replay fallback or live answer was substituted.
Readiness checks model configuration only and do not probe Durable execution or inference.

Publication evidence is retained in the separate worktree:

`C:\Users\sagoudie\.copilot\repos\copilot-worktrees\supplyguard-copilot\samgoudie-miniature-guide\.artifacts\fabric\run-20261027T162013066.json`

Today's portal evidence is alongside it as `billing-verification-20261027.json`.
No paid compute remains running in F2; paused storage/smoothed-usage settlement and
other provisioned services can still incur charges.

## Overnight pause - 26 October 2026

After the approved UI rollout, the owner requested stopping resources that are easy to
restart. At 22:16:54 UTC, ARM confirmed `app-supplyguard-dev-def4` and
`func-supplyguard-dev-def4` **Stopped**. Fabric capacity `fabsgdevdef4` was already
**Paused**, with no remaining Fabric work reported by its coordinating session.
Local SupplyGuard previews were also stopped. No worktrees, data, models, identities,
capacity, databases, storage or networking were deleted.

The web application is intentionally offline. App Service plan, provisioned SQL, storage,
networking and any outstanding Fabric smoothed-usage settlement charges still apply.
This pause did not repeat the historical SQL Basic downgrade documented below.

### Restart the application resources

Use the original tenant-native Azure CLI profile and existing targets:

```powershell
$env:AZURE_CONFIG_DIR = 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\.azure-capstone-auth'
az functionapp start --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -g rg-supplyguard-dev-def4 -n func-supplyguard-dev-def4
if ($LASTEXITCODE -ne 0) { throw 'Function app startup failed.' }
az webapp start --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -g rg-supplyguard-dev-def4 -n app-supplyguard-dev-def4
if ($LASTEXITCODE -ne 0) { throw 'Web app startup failed.' }
```

Starting the app alone does not require Fabric compute: it reads the private Azure
serving copy. The initial observations expired **27 October 2026 at 00:00 UTC**;
the fresh 27 October publication above expires **28 October at 00:00 UTC**.
For another-day operation, generate and publish a fresh release before claiming workspace
readiness. Expired data must not be presented as current or replaced with a Replay fallback.

### Refresh the dataset only when paid generation is approved

The existing validated publication script is retained at:

`C:\Users\sagoudie\.copilot\repos\copilot-worktrees\supplyguard-copilot\samgoudie-miniature-guide\scripts\Publish-FabricScenario.ps1`

Use its existing authorised administrator/publisher parameters and resume/execute options.
Before asserting `CapacityBillingVerified`, confirm Spark on-demand billing and capacity
overage remain Off. The script uses the current UTC date by default, resumes only the
scoped F2 capacity, validates and publishes the release, and pauses capacity in `finally`.
Verify the final **Paused** state and the authenticated workspace/readiness/new release.
There is no recurring publication or automatic wake-up schedule.

Fabric resource:

`/subscriptions/837e8181-490b-4b26-88de-1e3a895924e0/resourceGroups/rg-supplyguard-dev-def4/providers/Microsoft.Fabric/capacities/fabsgdevdef4`

The baseline Fabric source/tooling is now committed and reconciled with the newer
UI/scenario work. The initial frontend-only deployment did not include that tooling;
use the repository's `scripts\Publish-FabricScenario.ps1` in its documented
validated Azure context. SQL, storage and published datasets are preserved.

## Historical weekend procedure - 16 to 19 October 2026

Scope: SupplyGuard only, subscription `837e8181-490b-4b26-88de-1e3a895924e0`, resource group `rg-supplyguard-dev-def4`, Sweden Central.

**Fabric addition, 26 October:** F2 is now provisioned but paused after publishing
the generated dataset. The existing weekend/resume script does not manage or
resume Fabric. OneLake/serving storage charges continue, and pausing can settle
outstanding smoothed consumption. The website reads a private Azure serving
copy, but its observations expire after 24 hours. Before authenticated resume
acceptance, check the dataset timestamp and follow the separate
[manual refresh procedure](fabric-extension.md#manual-refresh-and-freshness)
if needed; starting the Web/Function apps does not refresh Fabric data.
Do not add a recurring paid refresh or increase capacity without approval.

## Reversible changes

Stop `app-supplyguard-dev-def4` and `func-supplyguard-dev-def4`. Temporarily scale the `SupplyGuard` database on `sql-supplyguard-dev-def4` from Standard S0 (10 DTUs, 250 GB maximum) to Basic (5 DTUs, 2 GB maximum). Recent six-hour maximum used storage was 23,134,208 bytes, well below 2 GB. Reducing the maximum does not delete records. Geo-redundant backups, identities, access controls and private networking are unchanged.

The application will be unavailable while stopped. This is a manual weekend mode, not an automatic Monday wake-up.

## Charges that continue

The B1 App Service plan is billed even when its app is stopped. It is retained because moving below Basic would jeopardise virtual-network integration. Nine private endpoints, seven private DNS zones, storage, backups and any subscription-level security charges also remain. SQL Basic still has a charge; this is a reduction, not a complete shutdown.

The Function app already uses Flex Consumption with no always-ready configuration observed. Both inference deployments are DataZoneStandard, not provisioned throughput. Stopping the callers prevents application-driven activity but does not remove these resources. No security service is disabled and no data or networking resources are deleted for marginal weekend savings.

## Resume on Monday

Run PowerShell 7:

```powershell
& 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\supplyguard-copilot\scripts\Resume-AfterWeekend.ps1'
```

The script uses the original isolated Azure CLI profile and exact subscription, restores SQL S0 and its original 250 GB maximum, verifies Online status, starts the workflow then web app, checks liveness and confirms anonymous workspace access is still denied. If the CLI session has expired, sign back into the original directory/profile and rerun. Finally sign into the public application and inspect saved cases; liveness alone does not verify authenticated dependencies or model execution.

## References

- [SQL DTU tier limits](https://learn.microsoft.com/azure/azure-sql/database/resource-limits-dtu-single-databases?view=azuresql)
- [Scale an Azure SQL database](https://learn.microsoft.com/azure/azure-sql/database/single-database-scale?view=azuresql)
- [App Service plan charging](https://learn.microsoft.com/azure/app-service/overview-hosting-plans)

## Execution record

Applied on 16 October 2026 at 15:55 BST. Azure confirmed both application resources are `Stopped`, and SQL is `Online`, service objective `Basic`, capacity 5, maximum size 2,147,483,648 bytes, backup redundancy `Geo`.

At the 16 October checkpoint, the resume script passed PowerShell syntax parsing but had deliberately not been executed, because doing so would undo weekend mode. Restoring S0 is a service-tier change, not restoration from a backup; the existing database is retained throughout. The subsequent execution is recorded below.

## Resume execution - 26 October 2026

Weekend mode ended at the owner's request. Ran the repository's `scripts\Resume-AfterWeekend.ps1` with the original isolated Azure CLI profile passed explicitly through `-AzureConfigDirectory`. This override matters in a new worktree: the script's relative default does not locate the original profile there.

Azure confirmed SQL `Online`, objective `S0`, maximum size 268,435,456,000 bytes, and both application resources `Running`. The first web container exceeded its 230-second startup probe limit; a subsequent startup recovered without redeployment, scaling or changes to network/authentication controls. The script completed with liveness HTTP 200 and anonymous workspace HTTP 401. Anonymous Function access also returned HTTP 401. Temporary error-level application filesystem logging was restored and read back as `Off`.

After sign-in with the documented reviewer account, `/api/workspace` and `/readyz` returned HTTP 200. All six medicines have 26 historical and 26 forecast observations. Readiness confirmed SQL schema/connectivity, Blob evidence access and the ADLS filesystem. It checks model configuration only and does not probe Durable execution or inference.

Saved case `43d8da6f822042d985a0eaa3b42523e4` remains version 5, status `simulated`, with receipt `sim-ef8f55ea3e844c9092843207936be0f4` dated 16 October. No case creation, approval, investigation or simulation was performed. A tenant administrator account was correctly denied by the single-reviewer allowlist; that allowlist was not broadened.
