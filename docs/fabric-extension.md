# Fabric analytical data

## Non-expiring synthetic snapshots - 17 November 2026

The owner selected **manual refresh only** and explicitly removed the synthetic
dataset's age lockout. Verified snapshots remain usable in the normal dashboard,
chat, case assessment and manually consented simulations indefinitely. Their
original stock/forecast dates remain visible; this does not make old observations
real current availability. Corrupt/incomplete/future/backdated publications still
fail integrity checks. Explicit read-only history remains available by choice.
Synthetic supplier eligibility is assessed at the original snapshot; evidence
already stale then and incompatible products remain blocked. Case reviews no
longer expire; reopened legacy cases still require reassessment. No dataset
refresh timer or native refresh schedule is enabled.

Generator 2.1.0 retains schema 2 and supports actual intraday generation timestamps.
Before promotion, SQL verification covers every baseline table's exact-release
count and every medicine's stock/demand, not just the private serving payload.
Metadata `NotRun` is accepted only with recent successful sync evidence and those
independent SQL checks; it is never alone treated as proof of freshness.
See [deployment acceptance](azure-deployment.md#non-expiring-snapshots-and-manual-refresh---17-november-2026).

## Earlier chat dependency - 17 November 2026, 16:17 UTC

F2 is now **Active**, intentionally left running for the owner's delegated Fabric
chat use. This supersedes the earlier publication-time Paused observations below;
the serving release/data itself is unchanged. Production chat has returned a real
answer matching the current release's independently queried stock and demand.

The SQL endpoint can lag behind the current private serving copy. Today's repair
used the supported metadata refresh, with `recreateTables=false`, to expose the
same release and two new planning tables in SQL. Refresh alone is not data
regeneration or an extension of the AsOf-based freshness rule. Before accepting
chat after any future publication, check SQL rows for the promoted release as well
as the private serving manifest. A manual capacity resume and refresh still require
the owner's appropriate paid-operation approval; no schedule was added.
The agent remains limited to its original eight selected read-only tables.
See [deployment proof](azure-deployment.md#fabric-chat-recovery---17-november-2026)
and [Microsoft's metadata-sync guidance](https://learn.microsoft.com/fabric/data-engineering/sql-analytics-endpoint-metadata-sync).

## Prevention-first version 2 - deployed 17 November 2026

The initial prevention generator was `2.0.0`; the current generator is `2.1.0`,
and its serving/manifest schema remains version 2.
Full publications retain the 14 original tables and add `supply_signals` and
`planned_receipts`. The reader explicitly supports validated version 1 (14 tables)
and version 2 (16 tables), rather than treating a partial publication as complete.
Version-2 medicines require source-known dated signals, reconciled receipt schedules
and an explicit illustrative mitigation lead-time basis.

The 50-medicine demo has 35 stable medicines, 10 with positive stock but projected
shortfalls in weeks 6–8, three with positive stock and near-term shortfalls, and two
existing shortages. Historical interruptions used for evaluation remain separate
from forward-looking notices. Only notices known at the observation origin can
constrain the forecast. This is a designed demonstrator, not evidence that the model
achieves real-world six/eight-week detection accuracy.

`planned_receipts` is a conditional, dated replenishment plan. Generated entries are
labelled assumed; the current app has no real supplier-confirmed receipt feed.
New cases persist and fingerprint the published outlook, so their receipt-aware
shortfall agrees with the dashboard rather than reverting to stock-only cover.
Legacy case sources without an outlook retain their original fingerprint/rules.
Existing case records are not rewritten.

The explicit `/api/workspace/history` read path provides a read-only view by choice.
Old verified synthetic observations also remain usable through the normal reader;
age alone no longer expires them. Neither mode relaxes hash/identity, dimensions,
timestamp chronology, planning evidence or conservation. Corruption does not
become a historical success fallback.

The owner subsequently approved deployment and one paid pilot/full publication.
Compatible API/Core/Functions/frontend consumers were deployed and verified against
version 1 before switching the pointer to schema 2. Newer delegated chat/research,
News and authentication changes were preserved. No new resource, role, network rule
or schedule was introduced. See [local preview instructions](../README-history.md#prevention-first-local-preview).

## Latest baseline publication - 17 November 2026

The current release is `sg-a7f878db29368ed6475f3907`, published at
**18:40:48.114215 UTC**, with synthetic snapshot **17 November 18:31:17 UTC**.
It has **no age-based expiry** under the owner's revised demo policy.
It contains **1,543,868 records across 16 tables**, including 15 supply signals
and 962 planned receipts, for 50 medicines, 10 sites, five suppliers,
1,095 observation days and 156 history/26 forecast weeks per medicine.
The 1,246,637-byte private serving payload has SHA-256
`7c3704647790bf9e4c1fce56ba1c3888455f4a054e01f3a06b4c868a66ca3547`.
Approved combined generator/notebook hash:
`4cc03e7d54c613d6ba2b398e2bfcca46448d81a939566f59772f1ee7d15186ae`.

Corrected pilot `90015302-7d2a-4edb-b624-04716dc66f41` and full
`eb59a383-48f9-4742-ab20-bc6612fc4e97` completed under the separately approved
one-retry budget after the initial SQL metadata status check failed closed.
Private DNS/read/write verification passed, as did all sixteen SQL table counts
and all fifty stock/demand aggregates. The previous pointer remained unchanged
through the initial failure. Shared F2 stayed Active for chat throughout.
Authenticated workspace/readiness returned 200. Actual live cohort counts
match 35 stable / 10 positive-stock early warnings / three positive-stock near-term
risks / two existing shortages. Case/user/scenario fingerprints are unchanged.
No new model question, regulator search or News refresh was used. The separately
approved one-medicine simulation subsequently passed without changing the baseline.
Earlier release `sg-1a83df71f67f7087f60d7462` and its original publication-time
pause/expiry policy are preserved in the [earlier production record](azure-deployment.md#prevention-first-production-release---17-november-2026).

## Earlier baseline publication - 17 November 2026, 11:10 UTC

The owner approved one pilot/full refresh after the 16 November baseline became stale.
Earlier release `sg-05258de30c4fc3406b534811` contains **1,542,701 records across
14 tables**, 50 medicines and 156 history/26 forecast weeks. Its 1,112,031-byte
private serving payload has SHA-256
`d3bda9999b84a1921287708375a5bcb8126081c3ef52eff014d292667ec4be70`;
published at **11:10:35 UTC**, observed **17 November 00:00 UTC**, expires
**18 November 00:00 UTC**. Source generator/notebook bytes are unchanged.

Pilot and full jobs completed. F2 was Paused at **11:12:23 UTC**, independently
confirmed at **11:12:24 UTC**. Authenticated workspace/readiness remain 200 while
paused. All five case-evidence hashes, full case/user hashes and saved scenario
collection are unchanged; the completed pandemic result retains its older baseline.
No app deployment, recurring schedule, expiry relaxation, new resource, inference
or scenario run was introduced. The newer currently deployed build was preserved;
its chat/News connectivity is not established by this refresh.
See the [dated operational record](azure-deployment.md#baseline-refresh-and-dashboard-recovery---17-november-2026).

## Historical baseline publication - 16 November 2026

Release `sg-78dfb07ba896d7b679f78ce7` contains 1,542,484 records across 14 tables for
50 medicines, 156 history/26 forecast weeks. Private serving payload: 1,111,919 bytes,
SHA-256 `ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
published at 10:23:39 UTC. The original generator raw-source hash remains
`52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`.
Observed **16 November 00:00 UTC**, expires **17 November 00:00 UTC**.
The unchanged pilot/full workflow and independent cleanup confirmed F2 Paused.

The separate pandemic what-if run completed successfully without changing this pointer
or cases. Read-only chat now interprets questions with the existing Azure OpenAI model
and calculates facts from the verified serving copy. Neither scenario results nor chat
promote hypothetical output or extend baseline freshness. No recurring refresh exists.
The following dated publications are historical, not the current pointer.

## Read-only data agent and regulator research

The application implementation now supports a separately published Fabric data agent;
the later 17 November chat recovery is recorded above. It does not replace the five workflow specialists,
the deterministic inventory/case rules or the private Blob serving copy.
The agent queries its approved Lakehouse using the caller's delegated identity over
MCP. Runtime permissions are `DataAgent.Read.All` and `DataAgent.Execute.All`, not
ReadWrite/Reshare or an administrator's shared credential. Existing allowed-user and
data-access checks remain. A server-side in-memory token cache may require another
sign-in after restart; tokens are never returned to the browser.
Fabric consent is requested separately through the chat's sign-in link; an unavailable
agent or missing Fabric consent must not prevent ordinary application sign-in.

**16 November deployment result:** The API/frontend was deployed and agent
`bf7a9c84-6bf5-4be1-a966-fc0ecfb37bf5` was published. Real MCP discovery succeeded,
but a real question returned "No tables are selected" as a tool error. The source
contained eight selected tables verified against actual SQL metadata; Fabric's agent
discovery nevertheless marked them unavailable. The root cause was not then established.
The publisher refuses that unavailable state rather than treating selection as
successful integration. At that checkpoint, live chat was disabled, F2 was paused,
and both presentation warnings remained. Research worked against GOV.UK locally;
signed-in hosted verification was outstanding. No case, approval or
baseline-publication action was performed. The chat issue was subsequently repaired
and verified as described in the 17 November checkpoint above.

After confirming the current Azure CLI directory/profile and obtaining deployment
approval, install `C:\src\supplyguard-copilot\fabric\requirements-data-agent.txt` in an
isolated Python environment. Run
`C:\src\supplyguard-copilot\scripts\Publish-FabricDataAgent.py` with explicit
`--tenant-id`, `--workspace-id` and `--lakehouse-id`. The supported management SDK
creates/reuses one dedicated agent, verifies its single Lakehouse reference, configures
release-filtering/read-only instructions and publishes staging. It refuses to publish
an empty table selection. Select only `sg_products`, `sg_sites`, `sg_suppliers`,
`sg_risk_by_site`, `sg_weekly_demand`, `sg_forecast_weekly`,
`sg_forecast_evaluation` and `sg_supplier_performance`; exclude hypothetical run tables.
Allow the SQL endpoint to wake and synchronise before initial agent schema discovery.
If discovery cached an empty tree, the supported
[agent definition API](https://learn.microsoft.com/rest/api/fabric/articles/item-management/definitions/data-agent-definition)
can configure the selected schema from actual verified SQL column metadata; never
invent columns or publish an empty source as connected. Set the returned agent ID as
`Fabric__DataAgentId` and enable `Chat__Enabled`; configure/consent the two delegated
permissions on the existing web registration without removing other permissions.
No new Foundry model deployment is needed.

An active paid F2 or larger capacity, published agent, appropriate user data access and
Fabric tenant feature/geographic prerequisites are required. Do not silently enable
tenant-wide processing settings. Paused capacity can still serve the private dashboard
copy but cannot support live agent queries. Agent questions are pinned to the current
verified serving release; corrupt or unavailable observations still fail closed.
Snapshot age alone no longer expires verified synthetic data. Generated answers
and their dataset context are not independently validated calculations or query citations.
Site-level forecast aggregates can differ from the dashboard's medicine-level refit.

The separate research tab searches official UK MHRA medicine safety alerts through
GOV.UK, showing the publisher's descriptions and dated source links, not model-written
news. Related-medicine/batch/formulation hits require human relevance checks. Neither
chat nor research can create cases, approve proposals, send messages or update evidence.
No recurring publication or paid capacity schedule is introduced.

Official references: [data-agent SDK](https://learn.microsoft.com/en-us/fabric/data-science/fabric-data-agent-sdk),
[data-agent MCP server](https://learn.microsoft.com/en-us/fabric/data-science/data-agent-mcp-server),
[delegated web-app token acquisition](https://learn.microsoft.com/en-us/entra/identity-platform/scenario-web-app-call-api-app-configuration),
and [GOV.UK search API](https://docs.publishing.service.gov.uk/apis/search.html).

## Historical baseline publication - 27 October 2026

The owner approved one fresh current-dated publication and restarting the existing
apps. Release `sg-0667964d8b39cb8abea40f9c` contains 1,542,637 records across
the same 14 tables and 50 medicines, with 156 history and 26 forecast weeks.
The immutable serving copy is 1,112,769 bytes, SHA-256
`7ccd5076f71199793ad4adb6c695e145ae5963409fa9ecae0c630a684681c723`,
published at 16:37:03 UTC. F2 was paused at 16:38:54 UTC and independently
confirmed paused after acceptance. Portal billing checks were repeated before
the run; Spark on-demand billing and capacity overage were Off.

That baseline `AsOf` was **27 October 00:00 UTC** and expired at
**28 October 00:00 UTC**. The release below is the original 26 October
foundation evidence, not the current pointer. No recurring refresh exists.
See the [dated operational record](weekend-mode.md#resume-and-fresh-publication---27-october-2026).
Separate hypothetical [scenario planning](scenario-planning.md) does not update
the operational pointer or extend its freshness.

## Initial foundation and serving acceptance - 26 October 2026

The approved Fabric-first foundation and application integration are running.
F2 `fabsgdevdef4` uses Sweden Central; its capacity is **Paused** after
publication. The dedicated `SupplyGuard data dev def4` workspace contains the
`SupplyGuardScenario` Lakehouse, `GenerateSupplyGuardScenario` notebook and
fixed Small Spark pool. Spark on-demand billing and capacity overage are off.
Free user enrolment plus the paid F2 supports this Lakehouse/notebook scope;
it is not approval or provisioning of Power BI collaboration licences.

The selected full release contains **1,542,579 records across 14 Delta tables**:
50 generated products, 10 fictional sites, five fictional suppliers and
1,095 days of observations, with 156 weekly history points and a 26-week
forecast per product. No real business feed or public-data importer is connected.
The product definitions are not an authorised medicine master.

| Selected-release table | Rows |
|---|---:|
| inventory_daily | 547,500 |
| demand_daily | 547,500 |
| supplier_daily | 273,750 |
| orders | 37,405 |
| receipts | 44,504 |
| scenario_events | 5 |
| weekly_demand | 78,000 |
| forecast_weekly | 13,000 |
| forecast_evaluation | 100 |
| risk_by_site | 500 |
| supplier_performance | 250 |
| products | 50 |
| sites | 10 |
| suppliers | 5 |

The immutable serving release is `sg-7d1b6ab60452069d65c4e50f`, **1,112,522 bytes**,
SHA-256 `92320cd455ba15b249452c33eaa3698a81e1d069e3b327b197858dfe5694794c`.
It was observed at 26 October 00:00 UTC and published at 18:43:37 UTC.
Active Delta data files across **all retained releases**, including pilots
and failed-run partitions, total 14,291,790 bytes (approximately 14.3 MB).
That is not the exclusive selected-release size and excludes Delta logs,
notebook/platform files and the Azure serving copy.

The notebook resolved the managed Blob connection privately to `10.250.0.7`,
completed authenticated write/read and verified the immutable payload/latest
pointer. The API reads the private `fabric-serving` container using its
existing managed identity and private Azure Blob path. Public networking and
shared keys remain disabled. Authenticated application readiness and all 50
medicines pass while F2 is independently confirmed paused. The original saved
case/receipt and user fingerprints are unchanged. The other pending case
expired under its existing Durable approval timer; removing only that expected
transition in a comparison copy reproduces the complete pre-release case hash.
No server state was reverted or case source migrated.

The tenant home region is **Central US (Iowa)**. The owner explicitly accepted
this metadata/possible feature-processing boundary for generated data only,
not real business/patient data or an all-EU compliance claim. SQL remains the
case/proposal/approval ledger. No recurring pipeline, Power BI report/licence
or conversational Fabric data agent has been created.

### Application serving and case provenance

The existing Web/API has exactly three additional settings:

```text
DataSource__Provider=Fabric
Fabric__WorkspaceId=20eee20c-3de0-4ff4-9e49-fa97788979cf
Fabric__LakehouseId=f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2
```

The reader verifies approved workspace/Lakehouse identity, manifest/schema,
exact bytes/hash, table dimensions, chronology and stock/forecast conservation.
The latest pointer is checked on each load; decoded content is cached only
for that exact hash. Missing, corrupt or invalidly dated data produces a logged HTTP
503, never an Application/Replay fallback.

Workspace, new-case and evidence-refresh operations share the same snapshot.
New requests must carry the displayed `datasetReleaseId`; an absent or changed
ID returns HTTP 409 before source publication or case creation. Each new case
source has a unique `fabric-` ID and fingerprint-bound original dataset ID/hash.
Explicit evidence refresh replaces the facts and invalidates the previous
recommendation; receipted cases remain immutable. Historic cases and source
hashes are not silently migrated.

### Manual refresh and freshness

The former 24-hour lockout was a **SupplyGuard application rule**, not Fabric
deleting stored data. The owner removed that rule for verified synthetic snapshots.
`FabricScenarioData.EnsureCurrent` still validates publication timestamps but no
longer rejects a snapshot for age. Daily renewal is not required.
Generator 2.1.0 supports an exact UTC synthetic snapshot origin when regeneration
is requested; date-only manual publications remain supported. Neither path renews
old stock by merely changing publication time.

Workspace, new-case and case assessment, chat and manual what-if admission use the
verified selected snapshot regardless of its age. Original dates are not shifted
to today. Integrity failures still stop access; explicit historical mode remains
read-only and is never a hidden fallback. Historic cases and saved simulations stay
pinned to their original sources. Pausing F2 does not expire the private serving
copy, though live delegated Fabric chat still requires active capacity.

### Approved native automatic mode

**Not enabled.** The owner superseded this proposal with manual refresh only.
This optional capability needs a new explicit cadence/compute approval before use.
The previously considered design was one native Fabric schedule on the baseline notebook,
at **04:00 and 16:00 UTC**. The latest operational checkpoint above is authoritative
for whether it is enabled; source code or a local preview alone is not evidence of
a running schedule. The full notebook's automatic mode derives its observation date
and timestamp at execution time, so it cannot replay a stale date parameter.
Reproducible quantities can remain identical within the same UTC day; a new
generation timestamp is not evidence of a change in real medicine availability.

Before promotion, the notebook persists and checks every baseline Delta table,
refreshes SQL endpoint metadata without recreating tables, and queries SQL counts
for the exact new release in every baseline table plus each medicine's stock and
daily demand. A `NotRun` metadata result is not proof of freshness: it requires
a successful sync timestamp after generation began, no error, and those same
independent SQL checks. Failed/unknown/missing/duplicate responses stop publication.
Only then does it verify the immutable private serving
payload and conditionally switch the latest pointer. A pre-promotion failure leaves
the previous pointer unchanged. It never substitutes partial, local or hypothetical
results. A refresh uses the existing capacity-owner state to avoid overlapping
manual scenarios, records completed/failed/skipped outcomes, and has a one-hour
Spark cancellation watchdog plus bounded HTTP operations. Platform cancellation
failure still requires operator reconciliation; these are not hard spending caps.

The schedule never calls ARM resume/scale/pause. A user-paused capacity is not
automatically resumed. A pre-existing active chat capacity remains running.
The initial publisher uses `-AutomaticRefresh -PreserveActiveCapacity -ExistingOnly`
under a current source-bound release approval; its default manual behaviour is
unchanged. An enabled native schedule must be disabled in an approved maintenance
window before replacing its notebook definition.

`C:\src\supplyguard-copilot\scripts\Set-FabricRefreshSchedule.ps1` refuses duplicate
schedules and requires current publication and bounded-scenario acceptance evidence.
It writes the verified ID/configuration to
`C:\src\supplyguard-copilot\.artifacts\fabric\refresh-schedule.json`.
If separately enabled in the future, revoke automatic refresh without pausing chat:

```powershell
$schedule = Get-Content C:\src\supplyguard-copilot\.artifacts\fabric\refresh-schedule.json -Raw | ConvertFrom-Json
& C:\src\supplyguard-copilot\scripts\Set-FabricRefreshSchedule.ps1 -ScheduleId $schedule.scheduleId -Disable -Execute
```

Disabling a schedule does not cancel a running job. Inspect that exact job and
its ownership record before cancellation/reconciliation; never stop unrelated work.
No custom email or Teams destination is configured. Use Fabric Monitor and the
application's source/freshness status to inspect failures. Native Fabric schedules
can auto-disable after repeated failures and expire when their owner has not signed
into Fabric for 90 consecutive days. The native schedule runs independently of
this desktop/chat, but it does not remove those platform identity constraints.
See [job scheduling](https://learn.microsoft.com/fabric/fundamentals/job-scheduler)
and [SQL metadata sync](https://learn.microsoft.com/fabric/data-engineering/sql-analytics-endpoint-metadata-sync).

For a deliberate paid refresh, use PowerShell 7 in the correct tenant-native
Azure CLI profile and verify the subscription/directory first. This example
assumes the repository is checked out at `C:\src\supplyguard-copilot`:

```powershell
az account show --query '{subscription:id,tenant:tenantId,user:user.name}' -o json
& C:\src\supplyguard-copilot\scripts\Publish-FabricScenario.ps1 `
  -Administrator 'sagoudie@MngEnvMCAP246494.onmicrosoft.com' `
  -PublisherObjectId 'cdc201d6-d8e1-4293-8048-3ffd1462131c' `
  -Resume -Execute -CapacityBillingVerified `
  -AutomaticRefresh -PreserveActiveCapacity -ExistingOnly
```

`-AutomaticRefresh` here selects the actual generation timestamp; it does not
create a schedule. Without it, default `AsOf` is the current UTC date.
Confirm optional billing switches
are still off before asserting `-CapacityBillingVerified`. `-Resume` operates
on the existing scoped F2 and does not reapply infrastructure. The validated
runner pilots before full publication and records evidence.
`-PreserveActiveCapacity` leaves already-active shared chat capacity running;
capacity genuinely resumed by the publisher retains owned cleanup.
Confirm the appropriate final state. Running it incurs active F2 usage. Do not add
a recurring paid schedule or increase capacity without a separate cost decision.
Execution also requires the **current first phase** in the deployment plan to be
`Validated` and contain `Publication source hash: <exact combined generator hash>`.
A historical validated phase cannot authorise changed generator/notebook bytes.
Once a compatible reader is deployed, the application picks up a valid new pointer
without another Web redeployment.
Paused capacity retains storage charges and may settle outstanding smoothed
consumption; it is not a zero-cost shutdown.

## Decision for Monday, 19 October 2026

On 16 October the project owner chose the Lakehouse/notebook direction, subject
to capacity, licensing and private-connectivity checks rather than an unspecified
capacity purchase. The historical preflight and approval sequence below explains
how the current deployment was authorised; it does not describe today's
resource inventory.

## Preflight - 26 October 2026

Azure resume and authenticated saved-case verification are complete. The
approved Fabric foundation is now provisioned. Notebook execution, private
data-plane publication and application consumption passed as recorded above;
resource creation alone was not treated as proof.

### Latest Fabric-first recheck

The owner approved proceeding with the Fabric-first scenario-data approach.
The existing subscription/tenant and approved Sweden Central F2 scope remain
the target. The following checks preceded provisioning and are historical,
including their then-absent capacity/private endpoint observations.

- Fabric API access succeeds after free enrolment: no accessible capacities
  and only My workspace. Azure also lists no Fabric capacities.
- `Microsoft.Fabric` is now `Registered`, observed rather than changed by this
  phase. Sweden Central reports 0/512 capacity units used.
- Reading admin tenant settings with the current CLI token returns HTTP 403
  `InsufficientScopes`. Do not interpret successful workspace listing as
  proof of workspace-creation permission or enabled tenant settings.
- Owner sign-in with the tenant-native SupplyGuard account succeeded; the
  account panel confirms a Free account. Help > About Power BI reports the
  tenant home region as **Central US (Iowa)**.
- Central US and Sweden Central both support Data Engineering. However,
  [Multi-Geo](https://learn.microsoft.com/en-us/fabric/admin/service-admin-premium-multi-geo)
  retains some metadata in the home region, including permissions and
  semantic-model credentials/report metadata, and some features process data
  there. Sweden Central compute/OneLake does not establish an all-EU platform.
  This placement boundary was presented for an explicit owner decision before
  provisioning; scenario-only data is not a regulatory waiver.
- The owner subsequently explicitly accepted this US metadata boundary for
  **generated scenario data only**, with compute/OneLake in Sweden Central.
  Actual business/patient data remains outside that approval.
- Source-lake public networking and shared keys remain disabled. Existing
  Blob/DFS private connections remain approved, but no Fabric connection or
  authenticated read/write probe exists.
- Managed private endpoints require Data Engineering availability in both
  the tenant home region and capacity region. Create and approve a private
  endpoint for each storage subresource actually used; an ADLS shortcut is
  not a substitute for this Spark connection.

The older evidence below records earlier account/enrolment states; its
`UserNotLicensed` and `NotRegistered` observations are not the current state.
The current implementation and preservation gates are recorded in
`../.azure/deployment-plan.md`. No capacity cost, workspace creation, role
grant or firewall change was incurred by this recheck.

### Prepared generation and private-publication tooling

The owner approved the bounded F2 setup, a new private `fabric-serving`
container, a publisher role scoped only to that container and one
Fabric-managed Blob endpoint, including associated usage charges.

- `fabric/scenario.py` generates seeded product/site demand, conserved stock,
  supplier manufacturing/shipments, orders/receipts and 26-week forecasts.
  It contains 50 scenario product definitions, including the six existing
  application codes. A unit is the coded formulation, not a clinical dose;
  definitions are not an authorised business product master.
- `fabric/test_scenario.py` checks repeatability and reconciliation. The full
  local run produces 1,542,579 records; the approximately 1.1 MB serving JSON
  is separate from the measured Delta footprint recorded above.
- `fabric/notebook.py` persists typed, release-partitioned Delta tables and
  curated risk/supplier/evaluation datasets. It requires private Blob DNS,
  authenticated write/read and matching hashes before publication. The latest
  pointer is committed last, only for a complete full-size release.
- `infra/fabric.bicep` is isolated from the application foundation.
- `scripts/Publish-FabricScenario.ps1` prepares a notebook definition without
  cloud changes by default. `-Execute` requires the current Fabric plan to be
  Validated, verifies the Azure context, runs a 90-day pilot before scaling,
  records evidence and pauses F2 in `finally`, including on failure.
  An initial `-ProvisionOnly` run also pauses before any Spark execution;
  check optional Spark on-demand billing and capacity overage are off before
  resuming with `-CapacityBillingVerified`.

The notebook uses a fixed Small/three-node Spark pool in Fabric's managed
network. This does not enable optional autoscale billing. A private Blob REST
publisher uses only the Blob subresource; external ADLS Spark access would
require its own DFS-path assessment. The existing case-source container and
application private endpoints remain unchanged.

### Foundation execution and runtime validation

The isolated foundation deployment created F2 `fabsgdevdef4`, the dedicated
`SupplyGuard data dev def4` workspace, private serving container and the
container-scoped publisher role. Live queries confirmed that storage public
networking/shared keys remain disabled and the role has the approved scope.
The capacity was paused after provisioning. Portal checks explicitly showed
Spark on-demand billing and capacity overage **Off**; neither was enabled.

Subsequent execution created and approved the workspace's managed Blob
endpoint and created the `SupplyGuardScenario` Lakehouse. The named
`GenerateSupplyGuardScenario` notebook and fixed `SupplyGuardSmall` pool now
exist. The workspace uses runtime 1.3, that custom pool and a five-minute
session timeout. These control-plane results alone did not prove private DNS
or an authenticated data-plane read/write.

Two unsuccessful attempts were paused and recorded: an unsupported optional
Lakehouse creation property was removed, and asynchronous polling was
corrected to use the documented canonical Fabric operation endpoint. Tokens
are still restricted to the public Fabric API host; regional `Location`
headers are not followed as authenticated targets. Definition updates wait
without requiring an operation result. Notebook jobs use the canonical
workspace/item/job route and a validated job identifier. Offline routing and
failure checks are in `scripts/Test-FabricOrchestration.ps1`.

Runtime checks then corrected HNS immutable-create collisions (only HTTP 412
or the exact HTTP 409 `BlobAlreadyExists` is accepted, followed by byte/content
verification) and a full-size floating-point schema edge case at zero.
The final pilot `c1d46f79-7096-4f1c-90cc-a3ec24aa9dad` and full job
`4be04fec-b1c6-4d29-a329-b04032c845b6` succeeded. Full persisted counts,
private publication, latest-pointer readback and application consumption now
pass. F2 was paused at 18:45:34 UTC and independently rechecked after the
application accepted the release. Sixteen Python tests and the offline
PowerShell orchestration checks cover generation/schema/publication/routing.

### Earlier checks before free enrolment

- **Demo tenant:** the documented application account's Fabric capacities/workspaces requests return `UserNotLicensed`; its assigned-licence query is empty. No `Microsoft.Fabric/capacities` resource exists in the SupplyGuard subscription.
- **External Microsoft account:** Fabric API access succeeds. The capacity API returns active trial capacities (including an F64-class `FTL64` trial) and a Premium Per User pool, all in **West Central US**. It returns capacities accessible as administrator or contributor, not proof of ownership or remaining trial days. No SupplyGuard workspace was found among the accessible workspaces. Premium Per User alone does not provide Lakehouse/Spark capacity.
- **Region and tenancy:** using those trials would put analytical data outside the current Sweden/EU design and in a different tenant from the application. Obtain an explicit region/tenant decision before creating a workspace; do not assume a later cross-region workspace move is supported.
- **Private connectivity:** the existing ADLS account still has public network access disabled, shared keys disabled, and approved Blob/DFS private endpoints for the Azure application. These do not establish a Fabric network path. Spark needs its own approved managed private endpoints for the subresources it uses, supported Data Engineering regions and explicit data-plane permissions. Managed private endpoints support trial capacities, but inbound Fabric Private Link is a separate feature and is not supported on trials. OneLake ADLS shortcuts cannot use those managed private endpoints. Workspace identity does not support cross-tenant scenarios, so it is not an assumed solution for the external-account deployment.
- **Unverified gates:** workspace-creation permissions/tenant settings, chosen trial owner and expiry, approved geography, notebook-to-storage authentication and an actual private read/write probe. No trial was activated, capacity purchased/resumed, workspace created, permission added or storage firewall relaxed.

The lowest-change trial demonstration would generate synthetic history directly in OneLake without accessing the application's ADLS or SQL. This still requires approval of the US/cross-tenant placement and a specific eligible capacity. It would not prove the planned private forecast-publication integration. Keep SQL and the current application unchanged.

The [use-case and regulatory assessment](regulatory-boundaries.md#us-fabric-trial-assessment---26-october-2026) found no explicit US-hosting prohibition in the original brief. However, the owner confirmed that the named regulatory frameworks are [mandatory acceptance requirements](regulatory-boundaries.md#mandatory-acceptance-requirements---26-october-2026). The US trial is **not cleared** against them; a synthetic-only label is not a waiver. The subsequent paid-capacity decision below chose Sweden Central in the existing SupplyGuard tenant, without treating geography alone as compliance. Capacity/item permissions and the private publication path have since been proven; regulatory acceptance for real-data use remains unresolved.

### Approved paid-capacity scope - 26 October 2026

The owner explicitly approved **F2 pay-as-you-go in Sweden Central**, in the existing SupplyGuard subscription and demo tenant, with **autoscale billing off** and a **pause after initial validation**. The estimate presented was GBP 0.2868 per active hour / GBP 209.36 per continuous 730-hour month, excluding storage, networking and VAT. This supersedes the earlier absence of a capacity cost decision; it does not approve a larger SKU, extra paid services or use of US trial capacity.

Device-code authentication restored Azure CLI access to the documented tenant-native account. Initial read-only checks, before Fabric user enrolment, confirmed:

- The account still receives `UserNotLicensed` from the Fabric capacities API; its Graph assigned-licence query is empty.
- The tenant's subscribed-SKU query returns only Entra ID P2, not a Fabric/Power BI SKU. This is not proof that free Fabric enrolment is unavailable.
- `Microsoft.Fabric` is `NotRegistered`. Its capacity metadata lists Sweden Central, but that does not establish available regional quota.
- No capacity was provisioned or resource-provider registration changed during these checks.

Microsoft documents that a Free (Fabric) user licence is automatically assigned on first Fabric portal sign-in when Fabric is enabled in the tenant. The next user action is to sign in to the Fabric portal with the demo-tenant account and complete any free enrolment; do not start a capacity trial or buy Pro/PPU to resolve this Lakehouse prerequisite. If tenant settings block enrolment, resolve that specific restriction before creating billable capacity. Fabric Free plus F capacity supports Lakehouses and notebooks; collaborative Power BI authoring has separate licensing requirements.

The owner subsequently completed Fabric portal enrolment. Fresh Fabric API checks now succeed: no accessible capacities, and only the personal My workspace. The provider's Sweden Central usage API reports `CapacityQuota`, limit 512 CU, current usage 0 CU. This is positive regional quota evidence, not a promise of deployment success. No capacity or trial was activated.

At that earlier enrolment checkpoint, workspace permissions, tenant home region
and private storage connectivity still required verification. Subsequent owner
sign-in established Central US home placement, explicit approval covered the
generated-only boundary and F2 costs, and actual resource creation/publication
proved the required permissions/private path. The admin tenant-settings API
remains scope-restricted; this is not a claim that all tenant AI settings are
enabled or readable.

### Indicative incremental costs

Public Azure Retail Prices API rates retrieved on 26 October 2026 for Sweden Central in GBP: compute pool capacity usage **GBP 0.1434 per capacity-unit hour** and OneLake hot storage **GBP 0.0174/GB-month**.

| Option | Compute per active hour | Eight active hours | Continuous 730-hour month |
|---|---:|---:|---:|
| Eligible existing trial | GBP 0 during the remaining trial | GBP 0 | Subject to trial expiry |
| New F2 (2 capacity units) | GBP 0.2868 | GBP 2.29 | GBP 209.36 |
| New F4 (4 capacity units) | GBP 0.5736 | GBP 4.59 | GBP 418.73 |

These are estimates, not negotiated subscription prices, and exclude VAT, paid storage, networking and any overage/optional autoscale charges. A qualifying trial includes up to 1 TB of OneLake storage; its remaining duration has not been verified. Paid storage can continue when compute is paused. Pausing can settle outstanding smoothed usage/overages, so eight active hours is an illustrative compute calculation, not a spending cap. Do not purchase a capacity, enable autoscale billing or convert a trial without an explicit cost decision.

## Was Fabric in the plan?

Yes, as an optional extension: [the original decision](decisions.md#adls-first-fabric-optional) chose Azure Data Lake Storage (ADLS) Gen2 first to minimise cost and integration work. The approved F2, dedicated workspace, Lakehouse and notebook have since been provisioned as described above. No Fabric data agent has been created. Earlier account-scoped availability checks are historical, not a current tenant-wide inventory or approval to use another owner's capacity.

The existing ADLS account still stores versioned synthetic **case-source
releases**. Local Application/Replay retains its 26-week in-process history;
the hosted Fabric provider now reads 156 weeks derived from the persisted
Lakehouse release. These are separate datasets and publication formats.

## Recommended Fabric design

Use **a Fabric Lakehouse backed by OneLake** for analytical synthetic history. Generate repeatable, seeded demand, stock movements, purchase orders, deliveries and supplier records in a notebook, then persist them as versioned Delta tables. Keep synthetic scenario labels separate from training features to prevent leakage.

Use a simple raw / validated / curated pattern: raw generated files, validated typed tables, then curated weekly features and forecast outputs. The notebook now persists typed history and curated outputs and publishes a versioned serving release. A scheduled pipeline remains a future option, not a deployed refresh service. Persist model version, input dataset version, forecast origin, horizon and error metrics.

Keep Azure SQL for transactional cases, proposal versions, approvals and simulated receipts. Do not replace that approval ledger with a Lakehouse SQL analytics endpoint: that endpoint is read-only over Delta tables. Fabric is an analytical extension, not a reason to rewrite the working staff application.

Power BI plus an explicitly created semantic model can provide richer analysis and evaluation dashboards. Neither Power BI nor a Fabric data agent is required simply to store synthetic data. The owner now intends to integrate Fabric data agents into the app, as described below; they are not the existing five logical specialist roles.

### Data agent integration direction - 26 October 2026

Treat a Fabric data agent as a read-only analytical specialist over curated, permission-controlled data. It can help staff investigate demand, deliveries and supplier performance, but it must not replace statistical forecasting, deterministic compatibility/allocation checks or the SQL proposal/approval ledger. Start with one bounded agent; add others only for distinct datasets or permission boundaries.

The proposed external-app route is a published data agent exposed through its Model Context Protocol (MCP) endpoint, called by the SupplyGuard backend using a supported MCP client. This is a protocol connection with initialization and tool discovery, not an arbitrary REST chat request. Keep authentication tokens out of the frontend. Select and validate delegated-user access for staff queries; a shared elevated identity must not bypass underlying data permissions. Surface freshness, source context and failures, and capture reproducible evidence before using an answer in a case.

The owner approved local UI/backend implementation before Fabric provisioning. The local Ask SupplyGuard panel now has clickable prompts, selected-medicine context, follow-ups, cancellation and source details. Development + Replay uses bounded, rule-based queries over the actual synthetic dashboard dataset; it is labelled and does not call Fabric or a model. Hosted Live returns an explicit not-connected state. The MCP transport, published agent, downstream delegated-token acquisition/consent and live-data queries are not implemented or deployed by this local phase.

Paid F2 meets the documented entry-capacity prerequisite; this does not establish throughput, latency or production suitability. The agent and its data sources should use the same capacity region. Validate data-agent availability, tenant Copilot/AI settings and the complete app-to-agent and agent-to-data network paths independently of the existing app's storage endpoints.

Fabric selects its own data-agent model; the application's existing EU Data Zone inference deployment does not constrain that model or its processing. In the EU data boundary, the documented out-of-geography processing/storage switches are not required solely to enable this feature. Do not enable them as a shortcut. Responses consumed by an external MCP client are also subject to that client's processing/storage boundaries. Map both sides to the mandatory regulatory requirements before real-data use.

Do not implement the old external Python Assistants client. Microsoft directs external integrations to MCP. The legacy Foundry Fabric data-agent tool is scheduled for deprecation on 6 November 2026; if a Foundry Agent Service route is later chosen, assess its Fabric IQ replacement instead. No new Foundry agent, integration, broader tenant setting or extra paid service is authorised by this design note.

## Options and trade-offs

| Option | Benefit | Trade-off |
|---|---|---|
| Keep ADLS only | Least change and lowest additional platform overhead | Persist dashboard history and build analytics/evaluation tooling ourselves |
| Lakehouse owns analytical history | Clear Fabric demonstration, notebooks, Delta tables and integrated reporting | Capacity/licensing, access design and a new forecast publication integration |
| ADLS landing + OneLake shortcut | Reuse existing source files without an ingestion copy | Does not convert JSON into Delta; private storage connectivity and connection identity need specific validation |

For the capstone, a small Lakehouse and one notebook/pipeline are a useful, bounded next phase **if Fabric capability is part of the scoring story and suitable capacity is available**. A Warehouse, SQL mirroring, ontology layer and conversational data agent would add scope without being necessary for this use case.

Do not assume a shortcut bypasses the existing storage firewall or uses the current Azure private endpoints. Assess Fabric's supported connection/authentication and private networking path for each workload, tenant and region before implementation. Keep the existing storage public-network restrictions intact.

## Presentation boundary

The original target diagram uses solid blue for the application and dashed
green for the then-proposed analytical integration. It predates the runtime
release above and still includes future reporting/pipeline capabilities; do not
treat its styling as the current deployment inventory. It does not claim Azure
platform services live inside a virtual network or that EU Data Zone inference
stays in Sweden. Lakehouse persistence and private application serving are now
verified; real business feeds, Power BI reports and data-agent chat are not.

## Official references

- [Fabric Lakehouse overview and read-only SQL analytics endpoint](https://learn.microsoft.com/en-us/fabric/data-engineering/lakehouse-overview)
- [OneLake shortcuts, file/table formats and connection identities](https://learn.microsoft.com/en-us/fabric/onelake/onelake-shortcuts)
- [Fabric security overview](https://learn.microsoft.com/en-us/fabric/security/security-overview)
- [Accessible capacities API](https://learn.microsoft.com/en-us/rest/api/fabric/core/capacities/list-capacities)
- [Canonical long-running operations](https://learn.microsoft.com/en-us/rest/api/fabric/articles/long-running-operation)
- [Canonical notebook job status](https://learn.microsoft.com/en-us/rest/api/fabric/core/job-scheduler/get-item-job-instance)
- [Fabric licensing and capacity](https://learn.microsoft.com/en-us/fabric/enterprise/licenses)
- [Trial capacity and expiry](https://learn.microsoft.com/en-us/fabric/fundamentals/fabric-trial)
- [Managed private endpoints and shortcut limitations](https://learn.microsoft.com/en-us/fabric/security/security-managed-private-endpoints-overview)
- [Workspace identity limitations](https://learn.microsoft.com/en-us/fabric/security/workspace-identity#considerations-and-limitations)
- [Find the Fabric tenant home region](https://learn.microsoft.com/en-us/fabric/admin/find-fabric-home-region)
- [Multi-Geo data and metadata placement](https://learn.microsoft.com/en-us/fabric/admin/service-admin-premium-multi-geo)
- [Fabric workload regional availability](https://learn.microsoft.com/en-us/fabric/admin/region-availability)
- [Data agent MCP endpoint and authentication](https://learn.microsoft.com/en-us/fabric/data-science/data-agent-mcp-server)
- [Data agent tenant settings and processing boundaries](https://learn.microsoft.com/en-us/fabric/data-science/data-agent-tenant-settings)
- [Legacy Foundry Fabric tool deprecation and replacement](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/tools/fabric)
- [Fabric pricing](https://azure.microsoft.com/en-gb/pricing/details/microsoft-fabric/) and [Azure Retail Prices API](https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices)
- [Capacity pause/resume and outstanding usage](https://learn.microsoft.com/en-us/fabric/enterprise/pause-resume)
- [Original ADLS-first trade-off](decisions.md#adls-first-fabric-optional)
