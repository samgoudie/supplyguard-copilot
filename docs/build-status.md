# Build and deployment evidence

Recorded 15 October 2026; deployment and regression evidence updated 16 October. All scenario data is synthetic.

| Check | Observed result |
|---|---|
| Integrated Release build | React/TypeScript, ASP.NET Core API and isolated-worker Functions build successfully; .NET builds report zero warnings/errors |
| Domain tests | 12 passed, 0 failed, including source-publication integrity, communication character thresholds and exact source-product binding |
| Local API journey | 30 assertions passed across four scenario families plus approval denial, duplicate execution and source-change invalidation |
| Restart persistence | Existing cases, statuses and simulated receipts survived process restart |
| Publication / export | Six complete local staged releases found; evidence bundle includes approval and simulated receipt |
| Approval boundary | Unapproved execution and tampered proposal rejected with HTTP 409 |
| Duplicate execution | Same persisted simulated receipt returned |
| Source change | Previous approval cannot execute |
| UI journey | Case creation, investigation, rationale, approval and simulated execution exercised in browser |
| Dependency audit | npm production and full dependency audit reported zero vulnerabilities at build time; not a comprehensive security review |
| Azure provisioning | Approved deployment succeeded in Sweden Central; nine private endpoints and seven private DNS zones are present |
| Model deployments | `gpt-5.4-mini` version `2026-03-17` and `gpt-5-mini` version `2025-08-07`; both deployment resources succeeded |
| Live model inference | Both corrected adapters passed real synthetic inference plus strict output validation: primary 4,398 input / 657 output tokens, 4 model calls, 4 tools, 8.284 s; comparator 5,037 / 1,651 tokens, 4 calls, 4 tools, 14.072 s |
| SQL, managed identity, ADLS and Blob startup | API started after the human SQL administrator was restored and temporary bootstrap disabled; private dependency initialisation succeeded |
| Key Vault reference | Web credential reference reports `Resolved`; credential values are not in source or deployment arguments |
| Publishing security | Both App Service and Functions report SCM/FTP basic publishing disabled; Entra-authenticated ZIP publishing succeeded |
| Hosted Durable integration | Functions code published and bindings enumerated; full authenticated callback/investigation journey remains unverified |
| Hosted human authentication | Code-flow redirect with Proof Key for Code Exchange (PKCE) reaches the tenant sign-in page; human callback/API journey remains unverified |
| Clinical/legal acceptance | Not performed |

Environment: Windows, .NET SDK 8.0.426, Node.js 24.16.0, npm 11.13.0. Local Replay uses the same API and domain calculations but substitutes file persistence, in-process work and a deterministic agent adapter. These results do not establish model quality, service-level performance, compliance or clinical safety.

The model probes ran on 16 October at 09:31 UTC against the normal-shortage synthetic release. They used real managed identity, private Azure OpenAI connectivity and deployed model endpoints, not Replay. The first earlier attempt was rejected rather than accepted with invalid communication metadata. The corrected request explicitly preserves the exact medicine name in both languages, and tool telemetry comes from executed calls, not model self-report. One successful sample per model is not a quality benchmark or the full hosted Durable workflow. The startup probe is disabled again to avoid repeat billable calls on platform restarts; temporary SQL administrator privileges are also removed.

Reproduce using `scripts\Build.ps1` and, with the local server running, `scripts\Test-LocalJourney.ps1`. Raw journey output is intentionally excluded from version control because it contains runtime identities and generated case records. CI reruns builds/domain tests, the production dependency audit and the local Replay journey; it does not claim hosted Azure validation.
