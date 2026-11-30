# Build and deployment evidence

> **Historical baseline note:** This file preserves the dated 15–16 October 2026
> baseline build, probe and deployment observations (six-medicine phase) for
> audit traceability. For current repository architecture, live Fabric
> integration and automated Continuous Integration (CI) checks, see the
> [README](../README.md), [Bounded autonomy](bounded-autonomy.md) and GitHub
> Actions history.

Recorded 15 October 2026; deployment and regression evidence updated 16 October. All scenario data is synthetic.

## Current publication status - 16 October 2026

The six-medicine dashboard, 26-week history/forecast, selectable portfolio and individual charts, and Durable gateway compatibility fix are included in the repository. The frontend, API and Functions Release builds pass; the domain suite passes 19 tests. The latest hosted dashboard and unchanged simulated-case baseline are recorded in [Azure deployment](azure-deployment.md). Web and Function apps remain stopped for the weekend; no cloud restart is part of repository publication. The following dated observations retain the sequence of earlier engineering and deployment checks.

| Check | Observed result |
|---|---|
| Integrated Release build | React/TypeScript, ASP.NET Core API and isolated-worker Functions build successfully; .NET builds report zero warnings/errors |
| Domain tests | 13 passed, 0 failed, including six distinct medicine source bindings, source-publication integrity, communication character thresholds and exact source-product binding |
| Local API journey | 30 assertions passed across four scenario families plus approval denial, duplicate execution and source-change invalidation |
| Restart persistence | Existing cases, statuses and simulated receipts survived process restart |
| Publication / export | Six complete local staged releases found; evidence bundle includes approval and simulated receipt |
| Approval boundary | Unapproved execution and tampered proposal rejected with HTTP 409 |
| Duplicate execution | Same persisted simulated receipt returned |
| Source change | Previous approval cannot execute |
| Local Replay UI journey | Case creation, investigation, rationale, approval and simulated execution exercised in browser |
| Dependency audit | npm production and full dependency audit reported zero vulnerabilities at build time; not a comprehensive security review |
| Azure provisioning | Approved deployment succeeded in Sweden Central; nine private endpoints and seven private DNS zones are present |
| Model deployments | `gpt-5.4-mini` version `2026-03-17` and `gpt-5-mini` version `2025-08-07`; both deployment resources succeeded |
| Live model inference | Both corrected adapters passed real synthetic inference plus strict output validation: primary 4,398 input / 657 output tokens, 4 model calls, 4 tools, 8.284 s; comparator 5,037 / 1,651 tokens, 4 calls, 4 tools, 14.072 s |
| SQL, managed identity, ADLS and Blob startup | API started after the human SQL administrator was restored and temporary bootstrap disabled; private dependency initialisation succeeded |
| Key Vault reference | Web credential reference reports `Resolved`; credential values are not in source or deployment arguments |
| Publishing security | SCM/FTP basic publishing is disabled on both apps. App Service used the Entra-authenticated ZIP route; Functions used the documented `config-zip` route after temporary SCM publishing enablement, then SCM publishing was restored to disabled and verified |
| Hosted human authentication | Authorised user signed into the Azure Live workspace and reviewed the pending case and proposal |
| Hosted Durable integration | `WorkflowGateway` scheduled the instance; `BeginAnalysis` succeeded in 11.111 s; the orchestrator resumed and entered its external-decision wait. The authenticated case shows `Awaiting Approval`, a persisted proposal, 4 model calls, 4 tool calls, 5,205 tokens and 7.3 s |
| Gateway diagnostics | Flex Consumption did not provide `WEBSITE_INSTANCE_ID`; removing that invalid guard allowed the API caller through while retaining the platform-authentication, exact caller-object-ID and tenant checks. Diagnostic package deployed successfully; SCM publishing was restored to disabled |
| API log inspection | A bounded warning-level filesystem log check surfaced no outbox/gateway errors; original API filesystem logging setting was restored to `Off`. No HTTP response telemetry was found |
| Pending human decision | Proposal v3 for Amoxicillin (MED-1042) expires at 17:00 displayed time on 16 October. Approve, reject and execute controls were left untouched; zero simulated receipts |
| Clinical/legal acceptance | Not performed |

Employee dashboard code release at 14:41 BST on 16 October: frontend build and API publish succeeded; all six catalogue medicines matched API-created synthetic sources in isolated local Replay checks, invalid medicine returned HTTP 400, and the 30 local journey assertions passed again. The API publish package excludes local App_Data fixtures. App Service OneDeploy `c33138be-c90d-42ca-9155-43b25d606b3e` completed, liveness is HTTP 200, anonymous workspace access is HTTP 401, and exact new static assets are served. Authenticated verification at 14:43 BST confirmed six medicines, dark styling, the capsule illustration, hidden technical navigation and medicine-specific chart selection (Salbutamol: 45 units, 15/day, three days' illustrative cover). The pre-release hosted case was already version 5, simulated, with a receipt; its version, status and receipt remain unchanged. No hosted case mutation was made during this release. Earlier pending-proposal rows above describe the previous observation, not the latest case state.

### Long-range forecast upgrade - local only, 16 October 2026

The subsequent local source changes add 26 weekly synthetic observations per medicine, fitted linear demand regression and 13/26-week delivery-aware stock scenarios. They have not been deployed to Azure; the preceding hosted release remains the two-week chart version.

The expanded domain suite passes 19 tests, including rolling-origin horizon metrics, exact trend learning, invalid data rejection, inventory conservation, stress-range ordering and six-to-eight-week synthetic warning scenarios. `scripts\Test-Forecast.ps1` verifies the real local API response, each week's inventory balance and a Salbutamol current-stock investigation through awaiting approval. The existing 30 Replay journey assertions pass again. No hosted cases were touched.

The local browser confirmed the 13-week default, switching to 26 weeks, six months of history, two charts, visible backtest evidence and no horizontal page overflow at the observed 737-pixel viewport. In the Amoxicillin synthetic scenario, first net shortfall is week 7. Six/eight-week demand backtests report 2.47%/2.10% weighted absolute percentage error versus 4.05%/5.37% for last-observed demand. These figures are on deliberately generated synthetic data, not observed forecasting performance or shortage-warning accuracy. The scripted delivery interruption is an assumption, not an AI-discovered event; stock stress ranges are not calibrated probabilities.

The long-range view is separate from existing case snapshot rules; the UI explicitly states that distinction. Polling no longer silently replaces an empty case selection with an unrelated first case.

### Long-range and portfolio release - deployed, 16 October 2026 at 15:10 BST

This release supersedes the local-only status above. Fresh frontend/API builds, 19 domain tests and diff checks passed. The public API now provides 26 history and 26 future weeks for each medicine. The main graph has six uniquely coloured stock-balance lines and a selectable legend. All six row selections were verified both locally and in the authenticated public app: each updates the correct medicine details and a small no-delivery daily stock-duration chart. Both horizon controls stay synchronised, including 26-week views with 27 graph points per medicine.

Plain-language stock cards, explicit daily units, arithmetic for days of supply, planned delivery details, warning definitions and chart explanations replace shorthand. The long-range demand-history chart remains under forecast evidence. Visual checks confirmed the overview and Salbutamol detail view, with no horizontal page overflow at 737 pixels.

Final OneDeploy `0bcf7ebd-5d87-478f-8b65-aad53e4133cb` completed and is active; exact live assets match the final publish. Public liveness is 200 and anonymous workspace is 401. Authenticated payload and UI checks pass. The existing simulated case remains version 5 with its original receipt; no case mutations were performed. An intermediate old-API/new-static rollout mismatch was resolved by restarting App Service before the final revision. See the latest deployment record for package identity and timing.

Environment: Windows, .NET SDK 8.0.426, Node.js 24.16.0, npm 11.13.0. Local Replay uses the same API and domain calculations but substitutes file persistence, in-process work and a deterministic agent adapter. These results do not establish model quality, service-level performance, compliance or clinical safety. The hosted Durable investigation, model-backed activity, API completion and authenticated proposal review succeeded. The human decision boundary was preserved: no approval, rejection or simulated execution was made.

The model probes ran on 16 October at 09:31 UTC against the normal-shortage synthetic release. They used real managed identity, private Azure OpenAI connectivity and deployed model endpoints, not Replay. The first earlier attempt was rejected rather than accepted with invalid communication metadata. The corrected request explicitly preserves the exact medicine name in both languages, and tool telemetry comes from executed calls, not model self-report. One successful sample per model is not a quality benchmark or the full hosted Durable workflow. The startup probe is disabled again to avoid repeat billable calls on platform restarts; temporary SQL administrator privileges are also removed.

Reproduce using `scripts\Build.ps1` and, with the local server running, `scripts\Test-LocalJourney.ps1`. Raw journey output is intentionally excluded from version control because it contains runtime identities and generated case records. CI reruns builds/domain tests, the production dependency audit and the local Replay journey; it does not claim hosted Azure validation.
