# Executive priorities and hypothetical scenario planning

## Implementation and deployment boundary

**Current policy, 17 November:** Verified synthetic snapshots have no age-based
expiry and refresh is manual only. The bounded MED-1042 acceptance completed
without changing cases, baseline or prior results. Explicit StandingF2Only cost
authorisation is active; shared F2 stays on for delegated Fabric chat. See the
[current release record](azure-deployment.md#non-expiring-snapshots-and-manual-refresh---17-november-2026).

**16 November acceptance:** The corrected notebook-specific parameter API successfully
ran the owner's all-50-medicine pandemic stress test: +50% demand for 30 days, receipts
unchanged. Run `5c180c25b6ff45d880064bf615238f02` completed; all 50 balance arrays and
impacts match independent calculation. F2 is Paused and ownership released. The baseline
pointer, five-case/user fingerprints and original receipt are unchanged by this run.
The owner separately approved three new open cases, without investigation or approval.
Read-only live chat now uses the existing Azure OpenAI model for question interpretation
and application-calculated facts from the verified Fabric release, not a conversational
Fabric data agent.

Run remains enabled for explicitly confirmed manual runs at the owner's request.
At that earlier checkpoint, baseline/billing attestation expired **17 November 00:00 UTC**; no recurring
work was created. See the [current acceptance record](azure-deployment.md#live-chat-and-pandemic-acceptance---16-november-2026).

The dashboard, simulations page, API and existing Function-host extension were deployed
on 27 October 2026 under the owner's explicit approval. The dedicated notebook and scoped
permissions are present, and hosted managed-identity/private-storage preflight passed.
The original 27 October paid acceptance job failed inside Spark with
`System_Cancelled_Session_Statements_Failed`; its underlying cell error was identified
on 16 November as described above.
F2 was paused automatically and that failed run remains in history. This historical
failure is superseded by the verified 16 November completion above, not deleted or
relabeled as success. See the [historical record](azure-deployment.md#executive-dashboard-and-scenario-rollout---27-october-2026).

The simulation does not modify the operational release, case/user fingerprints or receipt.
The Nordic shell, flag, mountain banner and chatbot are retained. Source was reconciled
to main through PR #1; later operational records are a separate follow-up.

The front page prioritises urgent operational issues, alerts and human review. Red means
a medicine has no stock recorded or an unresolved critical assessment. Amber means an
eight-week forecast warning, failed/expired/escalated case or missing forecast. Medicines
with multiple signals are counted once at their highest severity; individual evidence
retains all signals. Colours are accompanied by visible text, numbers and symbols.
Stale/incomplete information cannot produce an all-clear. Detailed medicine stock is
searchable and collapsed below the priority worklist.

## Two different meanings of simulation

The parameterised submission uses the notebook-specific
`notebooks/{id}/jobs/execute/instances?beta=false` API with a top-level `Text`
parameter named `run_id`. The generic item scheduler accepted the earlier request
without injecting the value into the notebook; retained Spark stdout identified
`ValueError: Invalid run ID.` at the first guard. A job being accepted is therefore
not proof that notebook parameters or a comparison succeeded.

The former **Completed simulations** count was the number of case-action receipts:
a reviewer approved a proposal and explicitly recorded a simulated action. These records
stay in the original case ledger and do not represent pandemic or logistics forecasts.
They remain accessible in the new `/simulations` page under **Recorded case-action simulations**.

The new Fabric what-if runs have their own IDs, inputs, states and results. Neither a
completed run nor viewing its output approves a proposal, creates a case, sends a message,
moves stock or promotes the hypothetical result into the operational dataset.
Selecting a run in history opens its full-screen output or status, with a way back to
the scenario builder. Completed results include a medicine comparison chart and impact table.
Move the pointer across the chart, tap it, or focus it and use the arrow keys to inspect an
exact forecast day and its baseline and scenario stock values.
Medicine names in the impact table are colour-coded by the earliest first shortfall in
either the baseline or scenario: red for days 0–7, yellow for days 8–29 and green for
day 30 onwards. No shortfall within a forecast covering at least 29 days is also green;
a shorter forecast with no shortfall remains unclassified.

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
engine version and exact scenario inputs. Missing, corrupt, incomplete or invalidly
dated baselines fail, with no Replay fallback. Age alone does not expire a verified
synthetic baseline while queued; the consented run deadline still applies.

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

Completed runs remain historical, source-pinned comparisons after later publications.
They are readable independently of workspace availability; a fresh run still requires
a verified selected baseline and manual paid consent.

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

## Hosted connection gates and current acceptance state

New runs are disabled by default. Local Replay never claims it ran Fabric.
An unconfigured deployment reports **Fabric scenario runner not connected**; disabling
new submissions keeps history/cleanup available. The current connected deployment permits
owner-confirmed manual runs, subject to current baseline and billing verification.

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

### Explicit standing F2-only cost policy

The owner selected **manual dataset refresh only** and no age-based expiry for
verified synthetic baselines. Old snapshots can be submitted or remain queued
without a daily data renewal; their original dates and immutable identity remain.
This does not extend run deadlines or billing attestation. Case reviews separately
have no expiry; evidence and reassessment safeguards still apply.
No automatic baseline or scenario schedule is enabled.

`ScenarioRunner__CostPolicy` defaults to `DailyOperatorCheck`, retaining the
24-hour operator-attestation gate. Only after explicit owner approval, an operator
may select `StandingF2Only`. This is a standing, revocable authorisation for the
existing SupplyGuard F2 and bounded jobs, **not** automatic verification of the
Spark on-demand/overage switches and **not** a hard spending cap. The actual
billing switches are not enabled or changed by this policy.

Manual paid-compute consent, verified synthetic baseline, medicine/parameter limits,
one-hour deadline, idempotency, job/result integrity and uncertainty recovery remain.
An already-active, idle F2 can be borrowed without claiming ownership or pausing
chat afterwards. A run that resumes a paused capacity still owns cleanup and
pauses only after its work and other-job checks finish. The API waits behind an
active baseline refresh using the same private owner record. Unknown owner states,
malformed/repeated pagination tokens and unknown job statuses fail closed.

The paid-compute consent identifies the active policy and whether already-active
capacity will stay on; unavailable configurations are explained beside the form.
Unknown policy values are errors, never a permissive
default. Existing workflow callbacks and managed-identity scope are unchanged.
To revoke new manual runs, set `ScenarioRunner__Enabled=false`; history, cancellation
and owned-work cleanup remain available. Disable the separate native baseline
schedule as well if revoking all standing compute; the scenario flag does not
silently disable that independently approved refresh schedule.
See [automatic refresh operations](fabric-extension.md#approved-native-automatic-mode).

The 27 October hosted test exercised API/Function dispatch, managed-identity submission,
idempotent retry, changed-input rejection and failure cleanup to confirmed F2 Paused.
The notebook's three cells, parameter tag and engine/wrapper source were independently
read back and matched the approved source. Retained stdout later established the missing
`run_id`; the 16 November notebook-specific API correction passed the successful all-50
pandemic acceptance. All 182-day numerical curves and impacts match independent engine
execution, with baseline/cases preserved and final F2 pause independently verified.
Direct OneLake manifest access while Paused returned capacity-unavailable; no extra resume
was made just to read it. There is no separate post-pause Delta audit. No automatic
schedule, capacity increase or new compute service is included.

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
- [Notebook-specific parameterised execution](https://learn.microsoft.com/rest/api/fabric/notebook/background-jobs/run-on-demand-notebook)
- [Fabric on-demand job submission and retry timing](https://learn.microsoft.com/rest/api/fabric/core/job-scheduler/run-on-demand-item-job)
- [Durable Functions orchestrations](https://learn.microsoft.com/azure/azure-functions/durable/durable-functions-overview)
- [Fabric pause/resume and billing implications](https://learn.microsoft.com/fabric/enterprise/pause-resume)
