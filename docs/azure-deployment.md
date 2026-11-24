# Azure deployment record

## Overnight governance recurrence - 19 November 2026

Azure Activity Log records `MCAPSGovernance-AutomationApp` successfully
suspending `fabsgdevdef4` at 00:36:38 UTC and writing
`app-supplyguard-dev-def4` at 00:40:22 UTC. Azure Resource Graph records the
website's `siteConfig.alwaysOn` changing from `true` to `false` at 00:40:22 UTC.
Morning readback confirmed the F2 was Paused and Always On was false; the
website's `/healthz` still returned 200. No settings or capacity state were
changed during diagnosis.

After the owner requested daytime restoration, the existing F2 was resumed
once and read back as Active from both Azure and Fabric. The existing Spark
pool and notebook settings matched the expected configuration, and neither
notebook had an active job. The live web bundle matched the deployed package,
and the existing Function App was running with all six functions registered.
No App Service setting, application deployment or schedule was changed.

The site can serve the last published private storage snapshot without a
running capacity. Fabric chat and notebook runs require active Fabric compute.
For persistent availability, request a governance-approved exception for both
resources or use an approved environment that permits continuous operation.
After the portal confirmed both optional billing settings were off, the
manual Fabric publication promoted `sg-3e986be86919e1ab75daae46` at
10:06:40 UTC. The live dashboard showed all 50 medicines in stock and eight
first gaps across the three outlook windows (1/4/3), none in the first five
weeks. The five case versions and statuses were unchanged. Fabric remained
Active, the web and Functions packages were unchanged, and no refresh schedule
or model run was started.

## Overnight governance shutdown and daytime restore - 18 November 2026

The morning chat warning was not dataset expiry. The authenticated workspace
remained healthy with non-expiring release `sg-a7f878db29368ed6475f3907`.
Azure activity records an explicit successful Fabric `capacities/suspend/action`
at **00:38:27 UTC**, correlation `d03a9e3c-3f87-4d70-bac4-213d10887ed6`.
The application's client ID resolves to **MCAPSGovernance-AutomationApp**,
not either SupplyGuard managed identity. The same identity also attempted a web
plan write shortly before the pause; that write failed. The evidence does not
establish that this identity caused the separate Always On setting drift.

The owner approved a normal daytime resume of the existing F2 and enabling
Always On on the existing B1 website, leaving governance untouched. F2 was
verified Active at **10:32:49 UTC**. B1 remains one worker; no plan upgrade.
Always On is true, as the existing Bicep already declares. App Service normalised
minimum-warm-instance/preload metadata and an inactive debugger-version default;
remote debugging remains disabled, elastic scaling is not enabled, and all other
configuration plus all 42 app settings/slot flags and five API roles are unchanged.

Health/workspace/readiness are 200 and delegated Fabric MCP discovery is available
without another sign-in or model question. Dataset, cases/user and all three saved
runs/result hashes are unchanged. No code deployment, notebook, new model/News
request, recurring schedule, permission expansion or network change was made.
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\availability-20261118`.

**Remaining dependency:** this restores today's service, not an overnight
availability guarantee. The lab governance owner must approve a supported shutdown
exemption for F2, or approve a suitable alternative subscription. Always On only
prevents the website unloading while idle; it cannot keep paused Fabric running.
Governance automation/tags/permissions were not changed and no resume loop added.
Active F2 resumes capacity billing at the previously discussed base rate.
See [Fabric pause/resume](https://learn.microsoft.com/fabric/enterprise/pause-resume)
and [App Service Always On](https://learn.microsoft.com/azure/app-service/configure-common).

## Non-expiring snapshots and manual refresh - 17 November 2026

The owner replaced the proposed twice-daily schedule with **manual refresh only**
and explicitly approved non-expiring verified synthetic snapshots in production.
API deployment `e0c6387b-1796-48b0-9a5d-72d745a55711` completed at 18:55:17 UTC.
The six-file API/Core/frontend delta has SHA-256
`7ac9bf7ddb090963c07c3f9a613f067313fb001a5459d9436d0623e87befd314`.
All six deployed files match and all 103 unrelated files are byte-identical.
Nordic CSS, dependencies/runtime manifests, Functions and identities are unchanged.
The subsequent two-file static wording release
`3b804698-ae34-4a16-97e8-483af98609f8` changes "stock today" to "stock at the
snapshot"; its asset/index readback matches, with no restart requested.
Fresh exact recovery ZIP:
`bcddfe3e27b2a99187a0ab025da77e4c6dd8cad8d2055ae062c8e74218ec86c9`.

Age no longer blocks the synthetic dashboard, chat, case assessment or paid-run
admission. Original dates stay visible; supplier eligibility is evaluated at the
snapshot without restamping it. Integrity/future-time checks, source/version
binding, real-time approval expiry, job deadlines, consent and idempotency remain.
Local acceptance includes two-year-old data/cases, old-snapshot HTTP/UI journeys
and corruption/future/approval-expiry rejection. No real feed or clinical assurance
is implied. Authenticated production responses confirm the no-expiry policy.

The separately approved corrected publication produced release
`sg-a7f878db29368ed6475f3907`, snapshot **18:31:17 UTC**, published **18:40:48 UTC**,
SHA-256 `7c3704647790bf9e4c1fce56ba1c3888455f4a054e01f3a06b4c868a66ca3547`.
Source `4cc03e7d54c613d6ba2b398e2bfcca46448d81a939566f59772f1ee7d15186ae`,
generator 2.1.0/schema 2, retains the actual 35/10/3/2 portfolio mix.
Sixteen SQL exact-release counts and all fifty stock/demand aggregates passed
before atomic promotion. The initial source-105f full job failed closed on the
metadata status guard; a separately approved diagnostic established recent NotRun
responses with independently matching SQL data. Neither attempt marker was reset.

Only `ScenarioRunner__CostPolicy=StandingF2Only` was added. All 41 original setting
values/slot flags, including chat and the expired attestation date, are unchanged.
Runtime configuration is available with the honest standing-cost notice: switches
are not automatically rechecked, each run needs consent, no automatic scaling,
already-active F2 stays on. Same-account delegated sign-in after the restart
restored read-only MCP discovery without new permissions or another model question.

Approved smoke run `21f22529d41e42689c2e1d9d07ad369e` completed at 19:05:18 UTC:
MED-1042 only, days 1-7, +10% demand, receipts unchanged. Job
`32ed2047-d993-40bf-92f2-d81d18b7c051`, result SHA-256
`05d99ada25505666734bc5f16580bebd8bc05ab116d855fd40877b8ba2327410`.
All 50 result curves/metrics match independent execution against the actual
authenticated baseline export; unselected curves are unchanged. It borrowed
active capacity with `ownsCapacity=false`. The previous two saved runs and all
five cases/receipts remain pinned; no case was created or reassessed in production.

No refresh schedule exists. F2 remains Active for chat by owner instruction,
with ongoing base capacity charges. News remains real, separately metered and
manual; generated stock/demand/forecasts are not connected medicine feeds.
No new role, network setting, runtime, resource or GitHub push/merge was introduced.
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\non-expiring-snapshots-20261117`
and the adjacent `automatic-refresh-20261117` publication/smoke audit.
Live app: https://app-supplyguard-dev-def4.azurewebsites.net/.
Reference: [SQL endpoint metadata sync](https://learn.microsoft.com/fabric/data-engineering/sql-analytics-endpoint-metadata-sync).

## Fabric chat recovery - 17 November 2026

The owner approved enabling production chat and leaving the existing F2 running
until asked to pause, after reviewing approximately GBP 0.29/hour base capacity
pricing. Initially `Chat__Enabled=false` and F2 Paused were separate blockers.
Only the flag changed; all other 40 settings and all slot flags were preserved.
The existing scopes/agent/identity remained unchanged.

A delayed delegated sign-in callback failed with a missing correlation cookie;
a fresh same-account sign-in succeeded without an authentication-policy change.
Discovery then succeeded, but the first real question returned an upstream MCP
tool error. Original disabled chat/F2 Paused were restored before seeking the
owner's separate code-diagnostic approval.

The owner approved a narrow diagnostic/correction and at most two further questions.
API deployment `e53bc344-6616-4360-b812-d82e6dbf9957` changes only API DLL/PDB.
Every other file in the fresh 108-entry site backup is unchanged, as are Core,
dependency manifests, Functions and the Nordic frontend. The Unslop experiment
was reverted locally and never deployed. Content-free logs distinguish failed
tool results from empty/oversized text without weakening response validation.
The diagnostic question established `ToolError`, one text block, 100 characters:
Fabric rejected the query; the application's answer-length limit was not the cause.

Read-only inspection found two concrete source-path problems. The private serving
copy was current, but the SQL analytics endpoint had no current-release rows and
neither new planning table. The agent's source map also included `schema_grouping`,
which is not a supported element type in its declared Microsoft JSON schema.
The owner separately approved metadata refresh and repair of the same eight-table
mapping, without regenerating data, granting permissions or adding sources.

At 16:13:58 UTC the supported SQL metadata refresh with `recreateTables=false`
completed: all 16 baseline tables Success; the two unchanged simulation tables
NotRun, no failures. Independent SQL reads then found ten Amoxicillin site rows
for `sg-1a83df71f67f7087f60d7462`, 6,324 units and 402.4287 daily demand.
No inventory, Lakehouse data or serving pointer was changed.

The mapping correction removes only the unsupported wrapper in draft/published
datasource.json, preserving dbo and every selected table/column object.
All eight table selections, IDs, instructions, source IDs, publish info and other
definition parts are unchanged. Both proposed parts pass Microsoft's JSON schema;
fresh post-update export matches the complete expected definition byte-for-byte.
The original definition and exact code/settings backups are retained.

The final approved UI question at 16:15:47 UTC returned HTTP 200 in approximately
35.4 seconds. It cites the current release/date and correctly answers approximately
15.7 days without receipts, consistent with independent division
`6324 / 402.4287 = 15.7145849687`. Synthetic-data limitations remain explicit.
Both additional test questions are consumed; no further paid test is implied.
At 16:17 UTC workspace/readiness/scenario history are 200 and all case/user/scenario
hashes still match the pre-release values recorded below. No new case, approval,
receipt, scenario, News refresh, role, network policy or identity was created.

F2 is independently **Active**, intentionally left running per the owner's request.
The 24-hour observation policy still expires this baseline at
**18 November 00:00 UTC**; running F2 does not extend freshness. Future manual
publications must verify the SQL endpoint has the promoted release before accepting
chat, not just verify the serving copy. No schedule or automatic publication exists.

Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\chat-adapter-20261117`.
Live app: https://app-supplyguard-dev-def4.azurewebsites.net/.
References: [SQL endpoint metadata sync](https://learn.microsoft.com/fabric/data-engineering/sql-analytics-endpoint-metadata-sync),
[Fabric data-agent MCP](https://learn.microsoft.com/fabric/data-science/data-agent-mcp-server),
[data-agent definition](https://learn.microsoft.com/rest/api/fabric/articles/item-management/definitions/data-agent-definition),
[pause/resume billing](https://learn.microsoft.com/fabric/enterprise/pause-resume).

## Prevention-first production release - 17 November 2026

The owner approved the local preview, deployment to the existing app, one paid
pilot/full publication and pausing F2 afterwards, including on failure.
Newer live delegated Fabric-chat/regulator-research code was reconciled without
reintroducing its older scenario-submission/SQL-retry regressions. Nordic UI, News,
the approved Entra cloud Instance and all existing case/scenario state were retained.

Compatible Functions were deployed first, then the seven-file no-clean API/frontend
delta. API deployment `b56f2e95-3a47-4e31-a122-1ab393005944` completed at 12:39:08 UTC.
An initial SQL managed-identity authentication startup failure recovered through
App Service's replacement worker at 12:44:28, with fresh health at 12:44:43.
No SQL/network/authentication change or repeated restart was used.
The new history endpoint and version-1 compatibility were verified before publication.

| Publication | Result |
|---|---|
| Pilot job | `5a664c1d-b293-44d6-931b-6233394c82b6`, Completed |
| Full job | `0a70f91b-0a43-495f-843b-b27f2fa48cad`, Completed |
| Current release / schema | `sg-1a83df71f67f7087f60d7462` / 2 |
| SHA-256 | `4083ee122d9e19a27409661312133d1ddb7248e48c37866e97e2538a363cf535` |
| Private serving payload | 1,246,600 bytes; 1,543,868 records across 16 tables |
| Planning tables | 15 supply signals; 962 planned receipts |
| Dimensions | 50 medicines, 10 sites, five suppliers; 156 history/26 forecast weeks |
| Observed / published | 17 November 00:00 UTC / 13:15:14.050901 UTC |
| Freshness expiry | 18 November 00:00 UTC; explicit read-only history thereafter |
| F2 Paused | Publisher 13:17:14.827 UTC; independent cleanup 13:17:15.472 UTC |

At 13:17:42 UTC authenticated workspace/readiness were 200 while F2 was independently
Paused. Actual live counts are 35 stable medicines, 10 positive-stock warnings in
weeks 6-8, three positive-stock near-term risks and two recorded zero-stock shortages.
All medicines have complete history/forecast/planning data. Historical JSON is
explicitly read-only; the current-data path remains strict. The dashboard and selected
forecast show dated signals, recorded stock, conditional receipts and review deadlines.
The demo mix is constructed, not measured predictive accuracy.

Case/user/scenario SHA-256 values remain
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8`,
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15` and
`baeba8d351db6a038790abd3c03d7efb7879485bef71132d5cebee65c9d281d1`.
All five versions, original receipt and saved pandemic result/source are unchanged.
Old evidence is not silently migrated. New paid scenarios remain unavailable because
the existing billing attestation expired; no extension, new run or schedule was made.
Delegated Fabric chat remains capacity/consent-dependent, with no silent fallback.
No live question, regulator search or News refresh was used for this acceptance.

Both hosts are Running, all six Functions are indexed, and SCM basic publishing
remains false. All 41 API settings and 15 Functions settings, including slot flags,
were preserved. Seven API files match the release; 100 other files are unchanged.
Existing managed-identity roles were read back, not expanded.
No SQL tier/schema, identity, network or infrastructure template change was applied.
Validation: 82 C# tests, 25 Python tests, 27 frontend tests, Release publishes,
frontend build and local current/history/Replay/Edge journeys passed.

**Recovery limitation explicitly approved by the owner:** a fresh private Functions
package could not be downloaded without weakening existing boundaries. The archived
validated 27 October package, SHA-256
`e5aa90b45b6c0f311452aab8ee32c531f1fffdb87ac436a740bbea7325c755b4`,
is the approved recovery copy, not a fresh byte-identical backup.
The new 132-file Functions ZIP SHA-256 is
`6b1b30dc5dfbf13d2833496987a837b3062f5419e0238bf23e0e9cd77bf4efb8`.
Post-deployment private package bytes were not downloaded for a hash audit.
The exact pre-release API ZIP and DPAPI-encrypted settings are retained.
Do not roll old incompatible consumers over the schema-2 pointer/new source contracts.

Combined generator/notebook source hash:
`b0de7e5a136a8b1258c086b40668795969bfbd9d2abf5787675f271a94e53840`.
Approval is consumed; source remains uncommitted in this worktree, with no GitHub
push/merge implied or performed. User-authored `usecase.md` is unchanged.
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\production-prevention-20261117`.
Live app: https://app-supplyguard-dev-def4.azurewebsites.net/.
See [Fabric pause/resume](https://learn.microsoft.com/fabric/enterprise/pause-resume)
and [Functions deployment recovery](https://learn.microsoft.com/azure/azure-functions/functions-rollback-deployments).

## Baseline refresh and dashboard recovery - 17 November 2026

After sign-in recovery below, the dashboard returned 503 because the 16 November
observations had passed the application's 24-hour freshness limit. This is not a
Fabric storage expiry. The owner explicitly approved one fresh synthetic dataset
publication, including the pilot, followed by pausing F2 even on failure. No schedule,
expiry relaxation, new scenario or application rollout was requested.

Current portal checks at 10:47 UTC confirmed Spark on-demand billing Off and capacity
overage Off/0 CUhr. Existing F2 was Paused, both notebooks idle, and the private Blob
endpoint Approved/Succeeded. The unchanged publisher/source hashes matched the
previous acceptance; 24 Python tests, offline routing/validation-evidence checks and
the shared read-only Azure CLI/ARM preflight passed. No infrastructure template was
applied or role added. The existing bounded Small pool was checked after resume.

| Publication | Result |
|---|---|
| Pilot job | `d827671c-f497-4c83-90dc-ae0610ae7ea2`, Completed |
| Full job | `a1a2d448-25e8-4fac-a5ac-6b00f11607c6`, Completed |
| Current release | `sg-05258de30c4fc3406b534811` |
| SHA-256 | `d3bda9999b84a1921287708375a5bcb8126081c3ef52eff014d292667ec4be70` |
| Private serving payload | 1,112,031 bytes; 1,542,701 records across 14 tables |
| Dimensions | 50 medicines, 10 sites, five suppliers; 156 history/26 forecast weeks |
| Observed / published | 17 November 00:00 UTC / 11:10:35.589438 UTC |
| Freshness expiry | 18 November 00:00 UTC, unchanged AsOf-based policy |
| F2 Paused | Publisher 11:12:23 UTC; independent outer cleanup 11:12:24 UTC |

After pause, authenticated workspace/readiness are both 200 and the open dashboard
shows its signed-in account, all 50 medicines and no visible error. All five complete
case-evidence payload hashes match their pre-refresh reads. Full case/user SHA-256
remain `89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8` and
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`.
Original case versions 4/5, sole receipt and three open/v1 cases are unchanged.
Saved scenario collection SHA-256 remains
`baeba8d351db6a038790abd3c03d7efb7879485bef71132d5cebee65c9d281d1`;
the completed pandemic remains pinned to its original 16 November baseline.

The live build is still `2261393d-6781-4e53-b59b-9c2e2022cb39`; no source package,
Functions, role, identity, network, SQL tier or additional app setting was changed.
No model/News request or new scenario ran, and no scenario billing gate was extended.
Current chat/News connectivity is outside this data-only acceptance. Raw generator/
notebook source hash stays
`52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`.

Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\signin-20261117`.
See [Fabric pause/resume and billing](https://learn.microsoft.com/fabric/enterprise/pause-resume)
and [manual freshness behaviour](fabric-extension.md#manual-refresh-and-freshness).

## Sign-in configuration recovery - 17 November 2026

The 10:23 UTC `/signin-oidc` callback failed with HTTP 500 and Microsoft.Identity.Web
`IDW10503: Cannot determine the cloud Instance`, during authorisation-code token
acquisition. This is separate from the earlier passkey challenge failure.
The live configuration had tenant, client and Authority settings, but no Instance.
The deployed identity library reported `IDWeb.4.16.1.0`.

The owner explicitly approved adding only
`Authentication__Instance=https://login.microsoftonline.com/` and recycling the web
app. Existing settings were DPAPI-backed up and compared: all original values and
slot flags are unchanged, with exactly that one addition. No code/site file was
deployed. The newer deployment `2261393d-6781-4e53-b59b-9c2e2022cb39`
(16 November, 18:05 UTC) was preserved rather than replaced with this worktree.
No tenant/user restriction, secret, identity, role, SQL or network change was made.

The first retry still reached the previous worker. An explicit web-only stop/start
was followed by a bounded wait; the replacement was healthy at 10:35:55 UTC.
At **10:36:25 UTC**, logs confirm `AuthenticationScheme: Cookies signed in` and a
successful `/signin-oidc` HTTP 302 back to the dashboard. The authenticated chat
configuration endpoint returns 200; the current newer build reports `notConnected`.
This recovery did not change chat or restore an older frontend.

The remaining workspace/readiness HTTP 503 is the verified reader rejecting stale
Fabric observations. The 16 November baseline expired at **17 November 00:00 UTC**;
freshness checks were not weakened and no fallback was used. No publication,
scenario, model or News request was started. F2 readback is **Paused** at 10:37 UTC.
A fresh dataset requires separate owner approval for the bounded paid publication.

Recovery metadata and encrypted settings:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\signin-20261117`.
See [Microsoft identity web-app configuration](https://learn.microsoft.com/entra/identity-platform/tutorial-web-app-dotnet-prepare-app)
and [Microsoft.Identity.Web authentication-scheme diagnostics](https://aka.ms/id-web/authSchemes).

## Web IQ News list and live acceptance - 16 November 2026

The owner separately approved one global G3 Web IQ account, reviewed its terms,
authorised the existing API identity binding, and approved the News page/deployment.
Account `webiq-supplyguard-dev-def4` was created at 16:32 UTC; its Production
profile's Entra binding was verified at 16:42. No API key was revealed or copied.
Web IQ is a separate global service, not an EU-only extension of Azure OpenAI.

The initial bounded request proved five keyless News searches and one successful
model response, but application presentation validation rejected the generated text.
The owner approved a formatter fix and one further bounded request. Strict JSON
Schema now requires all fields and restricts citations to supplied IDs. Concise
generation targets have bounded presentation headroom, without truncating meaning;
date, citation, verbatim-copy, token/size and no-cache/no-write controls remain.
Azure documents `maxLength` as unsupported in the schema subset, so deterministic
server-side bounds remain necessary.

At the owner's request, the final design is a compact top control bar above a
keyboard-scrollable illustrated list. Matching thumbnails come only from the cited
article's optional News metadata. There are no separate paid Image Search calls,
stock-photo substitutions or server-side image archives. The headline/publisher
filter stays in the browser and never becomes a public provider query.

| Deployment | Outcome |
|---|---|
| Initial API/Core and News settings | `38b6bbc7-ac2b-460b-81d9-cd72178dcc73`, 17:19 UTC |
| Correct ASP.NET `wwwroot` static paths | `6a2005fa-8b10-45b9-9935-a4939fcdbd0a`, 17:28 UTC |
| Final formatter, matched thumbnails and compact list | `2e1a8b89-2565-449f-9fdc-1e67361629a4`, 17:49 UTC |

The initial in-place upload left the old worker serving mapped assemblies, producing
a `BadImageFormatException`. An explicit web recycle cleared that state. Three
accidentally root-level static files were conditionally removed after hash/ETag
verification; the correct static root is the existing `wwwroot` child. The final
deployment stopped the web worker before replacing assemblies. Its cold startup
failed once at the unchanged SQL login path (TCP provider error 0, "Success"), then
recovered during a bounded wait at 17:53:46 UTC. No SQL/network/authentication change,
broader retry policy or false readiness was used.

Final package SHA-256:
`54cea3503c9a80121674e2527dfd8419cf0ea18c34d4d28918dc71fdd2409a59`.
All seven target files match: API/Core DLL/PDB plus `wwwroot/index.html`,
`index-BOw_8qxv.js` and `index-BhQYCeW0.css`. The other 92 files from the immediate
97-file recovery point are hash-identical; two new hashed assets give 99 final files.
Only the two initial News settings were added; existing settings, dependencies,
Functions, identities, roles, basic-publishing restrictions and data remain unchanged.

The second request succeeded at **17:54 UTC**, returning **five cited briefings**.
All three supplied article thumbnails loaded; two sources had no thumbnail and
show labelled neutral slots. The actual controls/list, scrolling, source navigation
and visible error-free state were inspected in the authenticated browser. No raw
article response or model payload was retained as test/evaluation data. Each of the
two requests stayed within its separately approved five-search/one-summary budget;
no additional request or background News refresh was started.

77 C# and 24 frontend tests, API/Functions Release builds, the eight local News HTTP
guards and synthetic-only responsive/image/scroll/navigation/chat journeys passed.
At 17:55, workspace/readiness/chat/scenario configuration are 200. Chat remains
`azureOpenAi`/available; SQL is Online/S0. Five-case and user hashes remain
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8` and
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`.
The verified reader still serves `sg-78dfb07ba896d7b679f78ce7`, SHA-256
`ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
observed 16 November 00:00 UTC. Midnight expiry is not extended. A direct client
pointer read was blocked by the existing storage firewall, which was not changed;
the current API release/hash comparison is not a fresh direct pointer audit.

News did not resume Fabric. F2 was Paused at 17:50 and Active at 17:55; Azure Activity
Log identifies a separate owner-account resume at 17:52:25 UTC, correlation
`353166fd-ec27-4471-afba-396323a8ed93`. No new scenario record exists; the saved
completed pandemic/earlier failed run have no capacity ownership. The separately
resumed capacity was left untouched.

Recovery and metadata evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\news-20261116`.
App settings are DPAPI-encrypted; no credential is in the source or browser.
Source changes remain local, with no push/merge to main.

References: [News Search](https://learn.microsoft.com/web-iq/reference/news-search),
[authentication](https://learn.microsoft.com/web-iq/get-started/authentication),
[structured outputs](https://learn.microsoft.com/azure/foundry/openai/how-to/structured-outputs),
[terms](https://www.microsoft.com/en-us/webiq/webiq-legal).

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
