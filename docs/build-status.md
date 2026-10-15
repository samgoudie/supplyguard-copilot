# Build and deployment evidence

Recorded 15 October 2026. All scenario data is synthetic.

| Check | Observed result |
|---|---|
| Integrated Release build | React/TypeScript, ASP.NET Core API and isolated-worker Functions build successfully; .NET builds report zero warnings/errors |
| Domain tests | 9 passed, 0 failed, including source-publication manifest integrity |
| Local API journey | 30 assertions passed across four scenario families plus approval denial, duplicate execution and source-change invalidation |
| Restart persistence | Existing cases, statuses and simulated receipts survived process restart |
| Publication / export | Six complete local staged releases found; evidence bundle includes approval and simulated receipt |
| Approval boundary | Unapproved execution and tampered proposal rejected with HTTP 409 |
| Duplicate execution | Same persisted simulated receipt returned |
| Source change | Previous approval cannot execute |
| UI journey | Case creation, investigation, rationale, approval and simulated execution exercised in browser |
| Dependency audit | npm production and full dependency audit reported zero vulnerabilities at build time; not a comprehensive security review |
| Azure provisioning | Not performed; infrastructure approval outstanding |
| Live model inference | Not performed; no quality/autonomy claim from Replay |
| SQL, managed identity, ADLS, Blob and hosted Durable integration | Source adapters only; cloud behaviour unverified |
| Clinical/legal acceptance | Not performed |

Environment: Windows, .NET SDK 8.0.426, Node.js 24.16.0, npm 11.13.0. Local Replay uses the same API and domain calculations but substitutes file persistence, in-process work and a deterministic agent adapter. These results do not establish model quality, service-level performance, compliance or clinical safety.

Reproduce using `scripts\Build.ps1` and, with the local server running, `scripts\Test-LocalJourney.ps1`. Raw journey output is intentionally excluded from version control because it contains runtime identities and generated case records. CI reruns builds/domain tests, the production dependency audit and the local Replay journey; it does not claim hosted Azure validation.
