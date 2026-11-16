# Azure deployment record

## Live chat and pandemic acceptance - 16 November 2026

The owner selected the existing Azure OpenAI model grounded in verified Fabric serving
data, separately approved three new open shortage cases, and chose a pandemic stress
test across all 50 medicines: +50% demand for 30 days, receipts unchanged.
No new resources, permissions, SQL tiers or authentication/network policies were changed.

| Deployment | Result |
|---|---|
| Combined API/Core/chat-label release | `ae6ef4bf-74dc-4a4b-97be-cdf18cbc7643`, status 4, completed 11:27:24 UTC |
| Initial SQL connection-reset resilience | `cedfaff7-62fb-4a2c-bb6e-a22a6fd72783`, status 4, completed 12:16:37 UTC |
| Frontend | `index-BdBbEK5v.js`; existing CSS, mountain, flag/layout retained |

The combined package changed exactly API/Core DLL/PDB, index and its JS asset; 89 other
files were hash-identical. Runtime/dependency manifests and Functions were preserved.
The startup follow-up changed API DLL/PDB only. Initial SQL opens retry at most three
times for the observed inner SocketException ConnectionReset, with 5/10-second waits
and warning logs. No authentication-error retry, false readiness or fallback data.
The passkey callback 500 was separately diagnosed as Entra `AADSTS135018` and resolved
with a fresh sign-in, not authentication-policy changes.

All 63 C# tests, 24 frontend/24 Python tests, API/Functions builds and 21 chat/11 scenario
HTTP guards passed. Existing `gpt-5.4-mini` version `2026-03-17` is Succeeded/
DataZoneStandard; API identity retains its existing Cognitive Services OpenAI User role.
Four actual hosted model-backed questions passed: current Paracetamol stock cover,
delivery follow-up/context, all 156 history weeks, and refusal of an order/email action.
The model interprets supported questions only; application code calculates all answer
text, numbers and release/hash citations. One call/question, 30-second budget,
1,200 completion tokens and no action tools. This is not a conversational Fabric agent.

The explicitly approved new cases were created at 12:13 UTC, all version 1/open,
zero model calls, no investigation, approval or receipt:

| Medicine | New case ID |
|---|---|
| Amoxicillin | `9f9a40ed2b8e4a8b89044dc495dde62a` |
| Metformin | `5523c463cd34415e90043e62e54b6a6c` |
| Finasteride | `5c0e7db79bde48bc9c54d07059e10072` |

Pandemic run `5c180c25b6ff45d880064bf615238f02`, Fabric job
`c71d0657-55c5-4519-bdfe-3dc4da1654ac`, completed at **12:27:39 UTC**.
The notebook-specific `jobs/execute/instances?beta=false` API correctly injected
`run_id`. Result SHA-256:
`0a889679f94ed9ac97b8843984aa3682adf90bc00b3803d52acf111f5ec601f9`.
Independent monitoring honoured initial Retry-After and confirmed F2 **Paused**
at 12:29:16 UTC; API run is completed, ownership released. All 50 medicine balance
arrays/impacts match independent execution of the unchanged deterministic engine:
182 days and 9,100 daily comparison rows. **45 reach shortfall earlier**; five were
already at zero.

| Medicine | Baseline first shortfall | Pandemic first shortfall |
|---|---|---|
| Paracetamol | 23 February 2027 | 8 December 2026 |
| Metformin | 15 December 2026 | 21 November 2026 |
| Finasteride | 29 December 2026 | 25 November 2026 |
| Insulin glargine | None in 182 days | 14 December 2026 |

These are generated inventory-unit stress comparisons, not clinical or epidemiological
predictions. Daily timing is approximated from weekly totals. No orders or interventions
are assumed. The open browser shows the Paracetamol solid/dashed comparison and all
50 medicine impacts, with a selector for other forecasts.

Before/after simulation: five-case JSON SHA-256
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8`,
user SHA-256 `d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`,
and baseline-pointer SHA-256
`47404dceed5049f3a61044bdeae660e7314f51fcf33de6010adcb38e9fd6442a` are identical.
The original v4/v5 cases and receipt remain unchanged. The full baseline is still
`sg-78dfb07ba896d7b679f78ce7`, SHA-256
`ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`.
No scenario output became baseline or extended its freshness.

At 15:09 UTC authenticated workspace, readiness, chat and scenario configuration
return 200; SQL remains Online/S0 and independent ARM confirms F2 Paused.
`Chat__Enabled=true`. The owner explicitly chose to leave `ScenarioRunner__Enabled=true`
for manually confirmed paid runs; no automatic job/refresh was added. Source and billing
attestation expire at **17 November 00:00 UTC**, not 24 hours after publishing/executing.

The private serving result was verified through the API and independently recomputed.
A direct OneLake validation-manifest read while Paused returned capacity-unavailable;
no additional resume was made merely to re-read it. There is no separate post-pause
direct Delta/manifest audit. Evidence/recovery:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\resume-20261116`.
Earlier failure/rollback notes below are retained as the incident timeline, not current
availability. No claim of production/clinical assurance follows from these checks.

## Fresh publication and API recovery - 16 November 2026

The owner approved one fresh dataset, bounded diagnostics and at most one corrected
scenario, then separately approved the minimal notebook-submission API fix.
Existing Web/Functions were already Running, SQL Online/S0 and F2 Paused at initial
inspection. No new resources, permissions, SQL tiers or authentication changes.

Current portal observations explicitly verified Spark on-demand Off at 10:00:27 UTC
and overage Off/0 CUhr at 10:00:44 UTC. A single unchanged pilot/full publication
completed, preserving raw source hash
`52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`.
Full release `sg-78dfb07ba896d7b679f78ce7`, SHA-256
`ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
published 10:23:39 UTC, is 1,111,919 bytes and 1,542,484 rows across 14 tables.
Authenticated workspace confirmed 50 medicines, 156 history/26 forecast weeks,
unchanged case/user fingerprints and receipt. Inner/outer cleanup independently
confirmed F2 Paused at 10:25:43 UTC. Expiry is **17 November 00:00 UTC**.

Retained Spark driver stdout identified the 27 October fault: `ValueError: Invalid run ID.`
before the first storage read. Prepared the owner-approved one-line change to use the
documented notebook-specific `jobs/execute/instances?beta=false` parameter API.
All 51 C# and 24 Python checks, API Release build and isolated 11 scenario/21 chat
HTTP assertions passed. The full 50-medicine local generator/engine comparison
conserved unselected controls and exact 30-day receipt disruption.

API-only deployment `3c05bedb-f707-4024-8ce2-cc722052525f` completed at 10:26:21 UTC.
Only `SupplyGuard.Api.dll` and its matching PDB changed; all 92 other files were
byte-identical. However the replacement app container failed while opening SQL:
`SqlCaseStore.InitializeAsync`, TCP Provider error 35, connection reset by peer during
login. A single scoped restart was attempted without settings or infrastructure changes.
The Azure CLI diagnostic extension was unavailable; read-only Kudu log streaming
captured the actual exception instead. No fallback data or false readiness was returned.

The owner then explicitly approved restoring today's exact pre-change API files.
Rollback `5cebbbfb-4857-4697-b4a9-2a37ce594998` completed at 10:39:22 UTC.
All **94 site files** match the immediate pre-change backup at 10:40:37 UTC.
This is not an older UI/Fabric foundation redeployment. The refreshed serving dataset,
SQL cases and original receipt were not rolled back. At 10:42:37 UTC the bounded
authenticated workspace recovery check had not recovered, and platform logs confirm
the restored container also exited 134 during startup at 10:41:41 UTC. Deployment
acceptance/file equality did not restore application readiness. The remaining blocker
is app/SQL startup recovery; no SQL/network/authentication change was attempted.
New scenarios remain disabled, F2 Paused, and the corrected scenario attempt has not run.

**Recovery update, 10:48:32 UTC:** `/healthz` now returns HTTP 200 / `status=ok`;
anonymous `/api/workspace` correctly returns HTTP 401. No further deployment or
SQL/network/authentication change was made. This supersedes the earlier liveness
failure, but is not signed-in workspace or scenario acceptance. The owner closed the
browser tabs; they were not reopened during this status check.

Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\resume-20261116`.
Publication record:
`C:\Users\sagoudie\.copilot\repos\copilot-worktrees\supplyguard-copilot\samgoudie-verbose-sniffle\.artifacts\fabric\run-20261116T100323436.json`.

## Executive dashboard and scenario rollout - 27 October 2026

The owner approved deployment to the existing apps, one dedicated scenario notebook,
required scoped permissions and one bounded paid F2 test. Source checkpoint `ea50722`
was reconciled with the complete baseline foundation and merged to main through PR #1
at `b30b94e`. Production source matches that checkpoint; operational records follow
separately. No Bicep provisioning, SQL tier/authentication change, baseline publication
or case action was part of this deployment.

The executive dashboard and `/simulations` page are live, with the approved Nordic shell,
flag, mountain banner and chatbot preserved. Actual operational counts at acceptance were
5 urgent medicines, 6 alert medicines and complete 26-week coverage for 50 medicines.
Medicine stock is collapsed below the priority worklist.

| Surface | Authoritative result |
|---|---|
| API/frontend OneDeploy | `5d5cf92d-c641-4cc2-bd96-df7f7295dc0e`, status 4, complete true, 19:06:51 UTC |
| Function OneDeploy | `25469f3d-68fd-4c10-9f57-818b60e4569f`, status 4, 19:04:18 UTC; all six functions registered |
| API release package | SHA-256 `29a10c64a097124b26bef96668d0830ba80b825fa331bf04a716a87e0a1a78d5` |
| Function release package | SHA-256 `e5aa90b45b6c0f311452aab8ee32c531f1fffdb87ac436a740bbea7325c755b4` |
| Static assets | `index-CPVJ2dOL.js`, `index-Vwdaa3C6.css`; original `norway-fjord-C66y0MhZ.jpg` |
| Dedicated what-if notebook | `ba655025-a7ee-41d5-9c38-6540f8ab2e45`, `SupplyGuardWhatIf`; three cells, parameter tag, Lakehouse and exact engine/wrapper source read back |
| Managed-identity preflight | HTTP 200 at 19:15:51 UTC; ARM/notebook/job reads, private Blob write/read and unchanged baseline pointer; F2 Paused, no active jobs |
| Billing portal | Spark on-demand Off at 19:09:17 UTC; overage Off/0 CUhr at 19:09:58 UTC, disabled threshold input; no switch changed |

Both deployments used Microsoft Entra authentication; SCM basic publishing remains false.
The API received custom role `SupplyGuard Scenario Capacity Operator`
(`55e30e68-3c66-448a-9c99-6b1be3c399b6`), with read/resume/suspend only, assigned at the exact
existing F2 resource. Fabric workspace Contributor is the minimum documented execution
role and permits item editing within this dedicated workspace. Existing Blob permissions
were reused; no tenant-wide service-principal or network/authentication policy was broadened.

Recovery was captured before replacing code. The exact active Function package was
`0d9793f1-0258-470a-b4e7-58b7133ecca2.zip`, 27,084,175 bytes, SHA-256
`ec95966e1204f06a15ce9f5e211df813407bc3b35ad12225929a6858d0b04467`.
A separately approved temporary operator Blob Reader assignment at only the private
deployment container enabled its backup through an authenticated existing-app SSH tunnel;
that exact grant was removed and its absence verified. No storage keys/public access
were enabled. The API rollback ZIP is 10,800,856 bytes; both original settings exports
are encrypted with Windows DPAPI in the session evidence folder.

Fabric required active capacity to create/read the dedicated notebook definition.
The bounded item-setup activation ended Paused without submitting Spark work.
The subsequent accepted scenario was run `f3a08c9f47964080b2177d2fb2909eec`,
job `828e3397-e639-4cf6-b1fa-6ad1793f9965`: Paracetamol, 30 days of 100% receipts
disruption, baseline `sg-0667964d8b39cb8abea40f9c`. Identical submission retry returned
the same run/job; changed inputs returned 409, with only one scenario job present.

**Acceptance did not pass.** Spark ended Failed at 19:25:18 UTC with
`System_Cancelled_Session_Statements_Failed`. The underlying cell exception is unknown.
No verified result/Delta manifest is claimed. Detailed execution/Livy reads after pausing
returned `CapacityNotActive`, so further paid diagnosis was not attempted without approval.
The workflow correctly finalized the failed run, released capacity ownership and paused F2.
Independent ARM monitoring confirmed Paused at 19:26:54 UTC and again at 19:49 UTC.

`ScenarioRunner__Enabled=false`; `PermissionsValidated=true` preserves history/cleanup.
The billing attestation expires at 28 October 00:00 UTC and is not authority for another
operator-triggered run after the owner's overnight stop. Web/Function app resources were
not intentionally stopped. No recurring refresh or scenario schedule exists.

Authenticated 19:49 UTC verification found the unchanged baseline payload hash, case/user
fingerprints and original simulated receipt. Workspace, scenario history/configuration and
chat configuration return 200. Hosted chat remains `available=false`, `mode=notConnected`;
the dialog and prompts are intact, but a conversational data agent is still outstanding.
Baseline freshness remains **28 October 00:00 UTC**, independent of scenario/deployment time.
See the [overnight checkpoint](weekend-mode.md#scenario-rollout-checkpoint---27-october-2026).

Evidence folder:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\scenario-hosted-20261027`.

## Operational resume without redeployment - 27 October 2026

Started the existing Web and Function apps at the owner's request and published one
current-dated dataset using the retained validated Fabric workflow. No application
binary, frontend asset, configuration, SQL tier, identity or authentication setting
was deployed or changed by this resume. The Fabric source is now reconciled in this
branch with the newer UI/scenario implementation; that Git integration is not a cloud deployment.

Portal checks at 16:18 UTC confirmed Spark on-demand billing and capacity overage Off.
The pilot/full invocation published full release `sg-0667964d8b39cb8abea40f9c` at
16:37:03 UTC, SHA-256 `7ccd5076f71199793ad4adb6c695e145ae5963409fa9ecae0c630a684681c723`,
1,112,769 bytes. It has 1,542,637 records across 14 tables; authenticated serving
reports all 50 medicines with 156 history and 26 future weeks. Private write/read
and manifest publication validation passed.

F2 was paused in `finally` at 16:38:54 UTC and independently confirmed Paused.
Both application resources were Running; SQL remained Online/S0/250 GB. Anonymous
health/workspace/chat statuses were 200/401/401. Authenticated workspace, readiness
and chat configuration were 200; SQL/Blob/ADLS ready, dataset current.

The deployed index still had SHA-256
`50349B5177910407D61AEF2CADA35D0FC92941A9E642FF7C9915C3D2E5395E4E`;
the Nordic blend, flag, mountain image and chatbot launcher remained.
The chatbot dialog correctly reported its existing `notConnected` state: publishing
Lakehouse data is not conversational Fabric data-agent integration.

The original simulated case remained v5 with its original receipt and the other case
remained expired v4. The case JSON hash remained
`aaadf70326e6843968797fbbc191e867eae101ea23d33645308f70d645de3584`
across authenticated read-only acceptance. No case mutation, investigation, approval
or simulated execution was requested. Model inference and Durable execution were not tested.

Observations expire at **28 October 2026 00:00 UTC**; no automatic refresh is scheduled.
See [operational resume evidence](weekend-mode.md#resume-and-fresh-publication---27-october-2026).

## Nordic blend and overnight pause - 26 October 2026

At the owner's explicit request, published the approved dark-sidebar/aurora/copper design
and retained the newer live Fabric data provenance, immutable dataset-release bindings,
stale-source action gates and variable history lengths. The chatbot contract, account
identity, page routes and conversation persistence remained intact. Source commits `e7aaa8c`
and `125f430` were pushed to `samgoudie-webapp-redesign`.

The four-file, no-clean/no-restart static rollout completed at 22:15 UTC. Live assets
`index-DRj73DYo.js`, `index-C8sRcSs5.css` and `norway-fjord-C66y0MhZ.jpg` matched their
validated SHA-256 values. The index hash was
`50349B5177910407D61AEF2CADA35D0FC92941A9E642FF7C9915C3D2E5395E4E`.
Health was 200, anonymous workspace/chat access 401, and both existing page routes 200.
All 86 non-frontend files were byte-identical before/after, including the current API/Core
binaries. No backend, configuration, case or dataset writes were deployed.

After verification, the owner's reversible pause instruction was applied. ARM confirmed
both Web and Function apps **Stopped** at 22:16:54 UTC; Fabric capacity `fabsgdevdef4`
was already **Paused**. The app was intentionally unavailable until resumed.
SQL, storage, networking and identities remained provisioned; their charges and App Service
plan charges continued. No resources or datasets were deleted or downsized.

That dataset's observations expired at 27 October 00:00 UTC. The following day's
resume therefore required a fresh approved publication, not only starting the apps.
See [restart instructions](weekend-mode.md#overnight-pause---26-october-2026).

## Nordic dashboard and chatbot-preserving release - 26 October 2026, 17:41 UTC

Published the approved compact dashboard, Forecast explorer and Shortage cases design
with the Norwegian-flag shield, original wordmark and owner's mountain/fjord photograph.
The integrated source was pushed to `samgoudie-webapp-redesign` (`ca998eb`).
Existing chat, account identity labels, `/outlook` and `/cases` deep links, medicine/case
queries, browser history and forecast-horizon persistence were retained.

This was a frontend-only rollout: three hashed assets were deployed and checked before
the index was switched, using Entra-authenticated App Service static-file deployment
with cleaning and restart disabled. No infrastructure, Functions, API binary, settings,
authentication or stored-data changes were deployed.

Live assets were `index-BNmuR0LN.js`, `index-bTOJNWot.css` and `norway-fjord-C66y0MhZ.jpg`.
The index SHA-256 was `D60B415983D861911432FABC1523664106B629067B587D88772C4A433A55F8EF`.
Public health was 200; anonymous workspace/chat access was 401; both existing page routes
returned 200. The Browser panel confirmed the new frontend.

Pre/post full-site archive comparison confirmed that all 128 non-frontend files,
including both application DLLs and all 38 App_Data files, were byte-identical.
The chatbot was preserved; local browser and HTTP checks passed. The hosted browser
was unauthenticated, so signed-in hosted chat interaction was not claimed as verified.
Runtime roles and disabled SCM basic publishing were rechecked unchanged.
See [App Service file deployment](https://learn.microsoft.com/azure/app-service/deploy-zip#deploy-individual-files).

## Fabric-first data and application serving - 26 October 2026

The owner approved Sweden Central F2 for generated data, accepting Central US
tenant-home metadata/possible feature processing, and explicitly approved the
bounded private-publication resources and usage charges. This does not clear
real business/patient data, clinical use or regulatory compliance.

The dedicated workspace, Lakehouse, notebook and fixed Small Spark pool are
deployed. The final full job `4be04fec-b1c6-4d29-a329-b04032c845b6` persisted
1,542,579 records across 14 Delta tables for 50 products, 10 fictional sites,
five fictional suppliers and 1,095 days. The selected release provides 156
history weeks and a 26-week outlook per medicine.

Release `sg-7d1b6ab60452069d65c4e50f` is 1,112,522 bytes, SHA-256
`92320cd455ba15b249452c33eaa3698a81e1d069e3b327b197858dfe5694794c`,
published at `2026-10-26T18:43:37.353416+00:00`. The exact generator/notebook
source hash is `52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`.
Private DNS resolved to `10.250.0.7`; authenticated write/read, immutable
payload checks and latest-pointer readback passed. Active Delta data files
across all retained releases total 14,291,790 bytes, excluding Delta logs and
other/platform files; this is not the selected release's exclusive footprint.
Evidence: `.artifacts\fabric\run-20261026T182657762.json`.

F2 `fabsgdevdef4` was paused at 18:45:34 UTC and independently confirmed Paused
after live application checks at 18:58 UTC. Spark on-demand billing and capacity
overage are off. The existing private Azure serving copy keeps the application
available while Fabric compute is paused. Storage remains chargeable; pausing
can settle outstanding smoothed consumption.

App Service OneDeploy `97cff592-f1f7-4be0-8413-368e6988dfe3` completed at
`2026-10-26T18:47:38.0111131Z`, status 4, complete true, active true.
Initial API ZIP `.artifacts\api-fabric-serving-20261026.zip`: 8,235,563 bytes,
90 entries, SHA-256
`1380B7E80C1B1AA8412E931062E7DAC060D32795AE17ED9AE1E061C8266D0292`.
Exact hosted JS/CSS/photo bytes matched the package.

Adding the three Fabric settings restarted the container. Its first warm-up
failed at 18:48:38 UTC; the platform's next startup passed in 36.6 seconds
and served this deployment at 18:50:45 UTC. No additional restart, scale,
network/authentication change or rollback was needed. The precise reason for
the first warm-up failure was not established; it is not attributed to Blob
access. Initial HTTP timeouts were not treated as successful acceptance.

Authenticated `/api/workspace` and `/readyz` subsequently return HTTP 200.
The workspace reports `provider: Fabric`, the exact release/hash above,
50 medicines, 156 history and 26 forecast weeks. Anonymous workspace access
remains HTTP 401; anonymous liveness is HTTP 200. A deliberately mismatched
dataset-ID creation request returns HTTP 409 without changing either case.
The complete two-case and user JSON hashes matched the pre-release baseline
at 18:54 UTC, before the existing pending proposal's deadline.
Saved case `43d8da6f822042d985a0eaa3b42523e4` remains version 5 with receipt
`sim-ef8f55ea3e844c9092843207936be0f4`. No investigation, approval or simulated
execution was triggered. The separate case `795b4580c1984b579a9bbd52c14fa203`
then reached its original 19:09:56 UTC approval deadline. Its existing Durable
timer called the authenticated expiry route at 19:10:04 UTC, changing
`awaitingApproval` version 3 to `expired` version 4 and recording the deadline
event. Reversing only that known transition in a client-side comparison copy
reproduces the exact original two-case SHA-256
`5bbfb8dd6a18757837187652889b90854c0c7067c12ef8f0507314d9efca576d`.
Nothing was reverted or written by the comparison. This expected safety
transition is not a release-induced case rewrite; the original saved case
and user still match their full baseline hashes.

Only `DataSource__Provider`, `Fabric__WorkspaceId` and `Fabric__LakehouseId`
were added. All original 29 settings retain SHA-256
`27A2F2CC2EE42C271C96FF4F3F87C04C56096F91052856BA4503A089BD9B4AD5`;
total settings are 32. The API identity and four resource-scoped runtime roles
are unchanged. SCM/FTP basic publishing remains disabled; source storage
public networking/shared keys remain disabled. Functions, SQL schema,
authentication, models and existing case-source/evidence data were not deployed
or rewritten by the application release.

All three pages, expanded provenance, direct selection of the fiftieth medicine
and the original receipt render at 320/390/768/1024/1680px without horizontal
page overflow. Each page retains one H1 and the real Entra identity. A final
visual check found the compact source panel using the old dark surface token;
the one-token employee-surface correction passed frontend checks and was
published as a frontend-only follow-up. Its API/Core assemblies are byte-identical
to the locally exercised and deployed assemblies.

Final OneDeploy `6352549e-48ae-4182-8add-e972edcf1b0d` completed at
`2026-10-26T19:10:18.1350155Z`, status 4, complete true, active true.
ZIP `.artifacts\api-fabric-serving-contrast-20261026.zip` is 8,235,563 bytes,
90 entries, SHA-256
`0C0A11B58E7C3F2C5E1366EC53BC9F081D50F000DA7A5E1631D6105F1607BDAB`.
Hosted `index-DoX7JQQ3.js` and `index-DF4QrHTM.css` match exact package hashes.
At 19:11 UTC, authenticated workspace/readiness and anonymous liveness remain
HTTP 200, anonymous workspace HTTP 401, the full release/dimensions still match,
and F2 is independently Paused. Source text on the corrected light panel has
a measured minimum contrast of 5.68:1, including expanded hashes/safeguards.
Retained settings, runtime roles and disabled basic publishing still match.
Non-secret evidence is in `.artifacts\fabric\app-final-deployment-proof.json`
and `.artifacts\fabric\app-runtime-acceptance.json`.

The reader fails explicitly for missing/corrupt/expired releases. New cases and
evidence refresh require the displayed release ID and retain fingerprint-bound
dataset provenance. Existing cases/receipts are not migrated. Chat availability
is still false: Fabric data serving is not conversational data-agent integration.
No recurring pipeline, Power BI licence/report or real business feed is connected.
The current observations expire at **27 October 00:00 UTC**; follow the
[manual refresh procedure](fabric-extension.md#manual-refresh-and-freshness).

The workspace ZIP below remains the known rollback package. If rollback is
needed, remove only the three added Fabric settings and restore that ZIP;
never rewrite cases or relax storage/authentication to obtain a green check.
See [App Service ZIP deployment](https://learn.microsoft.com/en-us/azure/app-service/deploy-zip)
and [Fabric pause/resume](https://learn.microsoft.com/en-us/fabric/enterprise/pause-resume).

## Workspace pages and grouped alerts release - 26 October 2026

The owner approved building and publishing the executive summary to the
existing app, then requested coloured tiles, unresolved-case counts, grouped
warning dropdowns and separate workspace pages. No resources were provisioned.

App Service OneDeploy `afce63ed-d047-4331-936e-0c5d60aa7d50` completed at
`2026-10-26T14:28:09.1473206Z`, status 4, complete true, active true.
Release ZIP: `.artifacts\api-workspace-release-20261026.zip`,
8161322 bytes, SHA256
`FE5D096F2FD10EAD1AFCC7D10524C76CFEDEE297EB98D600978911695267B8E7`.
Hosted `index-BuVWmC_u.js`, `index-CLnAuWWc.css` and
`norway-fjord-C66y0MhZ.jpg` match the exact release bytes.

| Page | URL | Content |
|---|---|---|
| Executive overview | https://app-supplyguard-dev-def4.azurewebsites.net/ | Default home page; summary, grouped alerts and compact fjord banner |
| Supply outlook | https://app-supplyguard-dev-def4.azurewebsites.net/outlook | Medicine stock, demand, deliveries and forecast evidence |
| Case review | https://app-supplyguard-dev-def4.azurewebsites.net/cases | Saved cases, investigations, evidence, message drafts and decision controls |

The sidebar and account panel persist across pages, with the active page
highlighted. Charts and case controls are absent from the executive page.
Alert links select the relevant medicine or case on its separate page.
Browser Back/Forward, direct saved-case URLs, heading focus, preserved
forecast horizon and unsaved same-case decision notes were exercised.
The existing ASP.NET Core fallback serves direct page URLs; no server route,
authentication or infrastructure change was required.

Each medicine has one headline alert with expandable forecast, case and
data-coverage details. A critical headline retains its related warnings
inside the dropdown. Critical/warning counts represent affected medicines.
Cases needing attention counts each unresolved case once, not just pending
approvals; the separate Ready for approval count requires a current pending
proposal. Expired/invalid deadlines disable decision and simulated-action
controls without changing the server's authoritative checks.

Critical tiles are red, warnings yellow, and the case tile yellow above zero
or green for a known zero. Loading/stale zero cannot show false green.
Missing data and failed refreshes cannot imply all clear. Existing synthetic
snapshot, simulated-action and disconnected-feed labels remain.

Hosted verification shows 0 critical medicines, 2 grouped medicine warnings
and 0 unresolved cases. The original completed simulated case remains
version 5 with receipt `sim-ef8f55ea3e844c9092843207936be0f4`;
its full JSON and the signed-in user's JSON match the captured baseline.
The five unresolved development cases were not copied to hosted SQL.
Temporary baseline sessionStorage keys and browser test frames were removed.

Liveness is HTTP 200, anonymous workspace access HTTP 401, and authenticated
workspace/readiness HTTP 200. The 29-setting fingerprint remains
`27A2F2CC2EE42C271C96FF4F3F87C04C56096F91052856BA4503A089BD9B4AD5`.
The managed identity and its four resource-scoped runtime roles are unchanged.
Hosted chat remains unavailable until Fabric is connected: availability is
false and an authenticated question returns HTTP 503, with no Replay fallback.

All three hosted pages, expanded details/forms and the saved receipt were
checked at 320/390/768/1024/1680px without horizontal page overflow; each view
has one H1 and retains the real Entra badge. Before deployment, 23 frontend
summary/navigation tests, 32 domain tests, 21 local chat checks, type-check,
build, isolated publish and package checks passed. The local case-ledger hash
also remained unchanged. A narrow case-grid intrinsic-width issue found
during these checks was fixed and the complete responsive checks repeated.

The deployed Norway release ZIP below is retained for rollback. The initial
unpublished summary packages were superseded by this workspace release.
Functions, resources, capacity, networking, models, database migrations,
authentication and role assignments were not changed. See
[App Service ZIP deployment](https://learn.microsoft.com/en-us/azure/app-service/deploy-zip).

## Norwegian redesign release - 26 October 2026

The owner approved deploying the redesign to the existing Entra-protected app,
without provisioning resources. This supersedes the earlier local-only hold
for the interface, not the real-data or Fabric prerequisites.

App Service OneDeploy `4e3414ab-79f1-4310-a7e7-34c3e09b1c68` completed at
`2026-10-26T13:11:26.2815833Z`, status 4, complete true, active true.
Release ZIP: `.artifacts\api-norway-release-20261026-bd8815a.zip`,
8156887 bytes, SHA256
`4CC9DE6670C1A6234FBB1933DC3A4AEB40741E480700BE8FF4A67E95772E8A0F`.
Exact hosted assets: `index-BMlBIi4O.js`, `index-B_NyExA2.css` and
`norway-fjord-C66y0MhZ.jpg`; their downloaded bytes match the release hashes.

Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/

The hosted interface now shows the supplied fjord photograph, static aurora
background, Norway-flag shield, Supply guard / powered by copilot branding,
and the authenticated account's Microsoft Entra ID badge. Demo branding was
removed; synthetic-data, simulated-action and disconnected-integration labels
remain. The existing signed-in account is unchanged.

After deployment, a web-app-only restart loaded the matching API assembly.
The browser initially reused its cached old page; an explicit reload loaded
the new release. Liveness returns HTTP 200, anonymous workspace access HTTP
401, and authenticated workspace/readiness HTTP 200. All 29 application
settings match their pre-release fingerprint; resource-scoped runtime roles
are unchanged and SCM basic publishing remains disabled.

Authenticated checks cover medicine selection, synchronised 26-week horizons,
the existing receipt and disabled repeat execution. The saved case remains
version 5 with receipt `sim-ef8f55ea3e844c9092843207936be0f4`; its full API
representation matches the read-only pre-release baseline. No cases, approvals
or audit identities were modified.

The chat interface is deployed but **Fabric is not connected**. Hosted
configuration reports `available: false`, `mode: notConnected`; the composer
and six starter prompts are disabled. An authenticated question returns HTTP
503 explicitly stating no answer or Replay fallback was generated. No real
business feeds, ordering or external messaging were enabled.

The hosted photo, flag and real Entra identity also render at 390px and 768px
widths without horizontal overflow. Frontend build, 32 domain tests, isolated
API publish and ZIP layout/local-data exclusion checks passed before release.
The previous deployed portfolio ZIP is retained at its documented original
repository path for recovery.

No new resources, capacity, infrastructure, authentication configuration,
Functions packages, database migrations or model deployments were changed.
See [the ZIP deployment procedure](https://learn.microsoft.com/en-us/azure/app-service/deploy-zip).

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
