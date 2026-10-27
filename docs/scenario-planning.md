# Executive priorities and hypothetical scenario planning

## Implementation and deployment boundary

This feature is implemented and locally verified, not yet deployed. On 27 October 2026,
the owner approved a dedicated notebook, required scoped permissions, deployment to the
existing apps and one bounded paid acceptance test. Delivery proceeds disabled first,
then verifies hosted identity/storage before enabling execution; F2 must end Paused.
The existing live baseline, cases, chat and approved Nordic design have not been changed
by this development work. The separate SupplyGuard resume worktree remains intact.

The front page prioritises urgent operational issues, alerts and human review. Red means
a medicine has no stock recorded or an unresolved critical assessment. Amber means an
eight-week forecast warning, failed/expired/escalated case or missing forecast. Medicines
with multiple signals are counted once at their highest severity; individual evidence
retains all signals. Colours are accompanied by visible text, numbers and symbols.
Stale/incomplete information cannot produce an all-clear. Detailed medicine stock is
searchable and collapsed below the priority worklist.

## Two different meanings of simulation

The former **Completed simulations** count was the number of case-action receipts:
a reviewer approved a proposal and explicitly recorded a simulated action. These records
stay in the original case ledger and do not represent pandemic or logistics forecasts.
They remain accessible in the new `/simulations` page under **Recorded case-action simulations**.

The new Fabric what-if runs have their own IDs, inputs, states and results. Neither a
completed run nor viewing its output approves a proposal, creates a case, sends a message,
moves stock or promotes the hypothetical result into the operational dataset.

## Presets, scope and arithmetic

- **Pandemic-like demand surge:** illustrative +50% usage for 30 calendar days, editable.
  This is a stress assumption, not epidemiology, COVID treatment advice or an estimated
  probability of increased demand for the selected medicines.
- **Cyber-related logistics outage:** 100% of selected receipts disrupted for 30 calendar
  days, editable. This models the logistics impact only, not attack techniques.

Select one or more medicines and an event start day within the 182-day forecast. Duration
is 1-90 days and must finish within that horizon. Demand uplift is 0-300%; receipt reduction
is 0-100%. Unselected medicines are unchanged controls.

The model distributes each baseline weekly demand/receipt total across seven days,
retaining an exact remainder on the last day. Daily balance is previous balance plus
receipts minus demand. Values below zero are cumulative unmet inventory units, not
physical negative stock. This approximation cannot recover actual within-week delivery
dates that the baseline does not provide.

Disrupted receipts are either **lost within the horizon** or **all caught up the day
after the event**. The second option is an explicit, optimistic recovery assumption, not
a supplier commitment. A day-182 ending leaves no recovery day inside the model.
Results show first shortfalls, deficit days, medicine-specific unmet units, catch-up outside
the horizon, and solid/dashed baseline-versus-scenario charts. Units are not doses and
must not be clinically aggregated or substituted between medicines.

## Pinned baseline and isolated publications

Each submission pins the verified operational release ID, SHA-256, observation time,
engine version and exact scenario inputs. The existing operational reader is unchanged:
missing, corrupt or expired baselines fail, with no Replay fallback. A queued baseline
that expires cannot start a new notebook job.

The dedicated parameterised scenario notebook reads `run_id` and the stored immutable
request. It independently verifies baseline payload hash, source kind and approved
workspace/Lakehouse before computation. It stores:

| Object | Purpose |
|---|---|
| `simulations/runs/{runId}/state.json` | Protected owner, inputs, lifecycle, job ID, deadline and cleanup status |
| `simulations/runs/{runId}/request.json` | Create-only pinned inputs passed to Fabric |
| `simulations/runs/{runId}/result.json` | Create-only deterministic comparison result |
| `simulations/runs/{runId}/cancel` | Idempotent cancellation request |
| `simulations/capacity-owner.json` | Renewable capacity-work lease and persisted owner |
| Lakehouse `sg_simulation_daily` | Daily comparisons, partitioned by run ID |
| Lakehouse `sg_simulation_summary` | Medicine-level impacts, partitioned by run ID |
| Lakehouse `Files/simulations/{runId}/validation.json` | Fabric validation manifest |

These Blob paths are in the existing private `fabric-serving` container; the notebook
never writes `latest.json`, operational release blobs or case/evidence data. Namespace
checks reject baseline writes, other runs' paths and traversal. The API validates result
identity, assumptions, dimensions, finite quantities and unchanged controls, then pins a
result hash. Later reads reject changed result bytes.

Completed runs are historical comparisons even after their baseline expires. They remain
readable independently of operational workspace availability; a fresh run still requires
a current baseline.

## Async execution, idempotency and capacity ownership

The existing API and Durable Functions host are extended; no new scheduler/compute service
is provisioned. The API persists submissions before dispatch, and a recovery dispatcher
retries delivery. The same browser submission ID with identical inputs returns the existing
run; changed inputs or another owner cannot reuse it. Form inputs stay locked during an
uncertain submission, allowing retry of that exact request instead of a duplicate paid run.

A renewable Blob lease plus persisted non-terminal owner serialises scenario work. A
capacity that is already Active for other work is not claimed or paused. The scenario run
owns capacity only after observing the approved F2 Paused and persisting resume intent.
No job is submitted until it is Active; the Fabric `Retry-After` header controls the first
poll. Other active notebook jobs defer pausing, with an explicit billable-capacity warning.
Use this only on the dedicated single-workspace SupplyGuard capacity, with no simultaneous
manual baseline publication or unrelated job submission.

Runs have a 60-minute deadline. Cancellation/timeout requests an actual Fabric job cancel;
cleanup waits for job termination and confirmed capacity Paused before reporting completion.
The orchestration, state and job ID survive host restarts; transient dispatch failures retry.
Disabling **new submissions** does not disable history or cleanup.

**Uncertain submission recovery:** if Fabric may have accepted a job but its ID was not
received, the run becomes `cleanupRequired`; it does not blindly submit a duplicate or
pause possibly unrelated work. This state retains the owner and blocks the next scenario.
An operator must reconcile the dedicated notebook's job list, cancel/wait as appropriate,
verify the result if completed, and confirm capacity Paused before repairing the run record.
It is a deliberately fail-closed manual recovery path, not a guarantee of zero billable
time under an unrecoverable network/host failure. Monitor critical workflow logs and
non-terminal/cleanup states before enabling this in the hosted app.

## Hosted connection gates: still required

New runs are disabled by default. Local Replay never claims it ran Fabric.
The configuration endpoint reports **Fabric scenario runner not connected** and no
fabricated empty persisted history or simulated success replaces the missing connection.

Before enabling, separately approve and validate:

1. Prepare the notebook locally with `scripts\Prepare-SimulationNotebook.ps1`. It creates
   an `.artifacts\simulations\SupplyGuardWhatIf.ipynb` file only. Create the dedicated
   notebook under the existing workspace/Lakehouse after approval; do not overwrite
   `GenerateSupplyGuardScenario`. Verify the `run_id` parameter contract in Fabric.
2. Verify service-principal/managed-identity notebook execution, workspace permissions and
   tenant settings; ensure the notebook identity can use the existing private Blob path.
   The current operator-delegated generator workflow is not evidence this app identity works.
3. Give only the API identity's required scoped F2 read/resume/suspend actions, dedicated
   notebook/workspace access, and private run-storage access. Existing broad case/model
   permissions do not prove these additional actions are permitted. Review least privilege
   and confirm the capacity/workspace remain exclusive to this application.
4. Configure the existing API/Function callback boundaries, retaining the exact API managed
   identity and tenant checks. The Function host needs `Workflow__ApiBaseUrl` matching the
   existing approved HTTPS API endpoint.
5. After current read-only portal verification of Spark on-demand and capacity overage Off,
   set `ScenarioRunner__BillingVerifiedUntil` to a UTC timestamp no more than 24 hours ahead.
   The flag is an operator attestation, not automatic discovery of Fabric billing switches.
6. Supply `ScenarioRunner__NotebookId` for the **new dedicated scenario notebook**, then
   `ScenarioRunner__PermissionsValidated=true`. Only after validation and approval, set
   `ScenarioRunner__Enabled=true`. Each UI run additionally requires paid-compute consent.
7. Deploy through azure-validate/azure-deploy and perform an approved, bounded paid scenario
   run plus cancellation/recovery tests. Independently confirm final F2 pause and unchanged
   baseline pointer, case data and auth controls. Do not mark the connection validated merely
   because local tests passed.

Azure state, tenant permissions, actual notebook execution and paid end-to-end cleanup
have **not** been exercised for this new runner during local implementation.
No automatic schedule, capacity increase or new paid resource is included.

## Local checks

Use the existing .NET 8 SDK, Node.js 24 and Python 3.12 (no Python packages required).

```powershell
npm --prefix frontend test
npm --prefix frontend run build
python -m unittest discover -s fabric -p 'test_*.py'
dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release
dotnet build src\SupplyGuard.Functions\SupplyGuard.Functions.csproj -c Release
```

Against a separately started, isolated Development+Replay API only:

```powershell
& .\scripts\Test-ScenarioPlanning.ps1 -BaseUri http://127.0.0.1:5221
& .\scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5221
```

Tests cover exact no-op/baseline equality, 30-day and partial-week boundaries, demand
surges, catch-up/out-of-horizon behaviour, inventory conservation, invalid inputs,
publication namespace isolation, lifecycle ownership/cancellation/failure, summary
deduplication and disconnected-runner HTTP guards. Browser fixtures exercise controls,
consent, history, actual Python comparison outputs and mobile reflow without starting
Fabric compute. Fixtures are not evidence of hosted Fabric execution.

## Official references

- [Fabric notebook execution and managed identities](https://learn.microsoft.com/fabric/data-engineering/notebook-public-api)
- [Fabric on-demand job submission and retry timing](https://learn.microsoft.com/rest/api/fabric/core/job-scheduler/run-on-demand-item-job)
- [Durable Functions orchestrations](https://learn.microsoft.com/azure/azure-functions/durable/durable-functions-overview)
- [Fabric pause/resume and billing implications](https://learn.microsoft.com/fabric/enterprise/pause-resume)
