# Design decisions

## Application-controlled hybrid

Five specialist capabilities each receive a role-specific Azure OpenAI inference step over shared typed case evidence; they are not five independent Azure deployments. Only the sourcing step can select among bounded read-only supplier tools. Durable Functions runs investigations; SQL owns persistent review status. Activities perform nondeterministic model/network work; orchestration replay does not repeat arbitrary side effects.

The sourcing model may choose authorised read-only supplier tools and revise its investigation; the other model steps explain deterministic results or draft review text. Code computes forecasts and allocations, checks compatibility and controls execution. The recorded tool trace is evidence of bounded sourcing autonomy, not evidence that all five capabilities are independent agents or that the system meets the use case's L2–L4 autonomy claims.

**Alternative:** Foundry Agent Service provides managed conversation/tool lifecycle, but adds runtime storage, networking constraints and state ownership. Direct inference keeps the capstone's business approval ledger explicit. Reconsider when managed runtime capabilities justify those dependencies.

## One web deployment

React/TypeScript is compiled into ASP.NET Core `wwwroot`; App Service serves UI and API at one origin. No second frontend host, anonymous backend or browser model credentials.

**Alternative:** Static Web Apps plus a separate API offers frontend scaling but adds authentication/integration surfaces without a demonstrated capstone need.

## SQL is the operational ledger

Cases, proposal versions, approvals and idempotency are transactional business state. Durable history is process history; neither model conversation state nor a blob export replaces an approval ledger. Version checks reject stale writes. Reviews and synthetic snapshots do not expire, but approval binds the current proposal hash and execution rechecks evidence integrity.

Automatic handling requires an eligible supplier, a low outlook with no projected shortfall or one more than 56 days away, non-critical priority, verified evidence and recorded Azure OpenAI specialist activity. A recorded price at least three times the usual price requires human review; missing prices are disclosed. The UI calls a genuinely AI-handled assessment “AI approved”; it creates no order, message, stock change or simulated receipt. Unassessed, failed and no-supply cases are not described as AI approved.

Reopened legacy expired reviews retain their historical deadline and audit trail, but require reassessment using their existing source-bound evidence before a decision. Synthetic stock and supplier snapshots do not age out as time passes; supplier eligibility still checks age relative to the original snapshot. New proposals use the maximum representable legacy timestamp for compatibility; the current application does not treat it, or an earlier recorded timestamp, as a deadline. Old Durable orchestration histories retain their original code, while their expiry callbacks cannot change the case. Rolling back to an older API restores its expiry behaviour and must not be presented as preserving this policy.

At most one current case is permitted per medicine, including an AI-handled assessment. A duplicate may be explicitly superseded by a retained case for the same medicine; its evidence, recommendation and audit history remain available under past cases. Completed simulations and superseded cases do not block a new current case.

**Trade-off:** SQL is a standing cost. A local file adapter supports explicit development replay only and is not the Azure persistence strategy.

## ADLS first; Fabric optional

Hierarchical-namespace storage holds versioned raw/validated/curated source releases with hashes and manifests. Synthetic source data is distinct from restricted scenario labels. SQL serving state is derived.

Fabric is not required to generate or store synthetic data. Add a Lakehouse/capacity when shared historical analytics, notebooks and Power BI justify governance and cost. OneLake shortcuts are not a blanket private-networking or per-viewer authorisation solution.

## Separate evidence and workflow storage

Non-HNS Blob Storage holds case exports and approved source attachments. ADLS HNS does not support every Blob feature, including native Blob versioning. Durable Azure Storage backing uses queues, tables and blobs, with a separate account to avoid hidden coupling.

**Alternative:** Durable Task Scheduler is Microsoft's recommended managed backend. The reference starts with Azure Storage for mature local tooling and simple pay-per-use persistence. Backend migration is not assumed seamless.

## EU processing boundary

Sweden Central is the infrastructure target. The owner explicitly permits EU Data Zone model inference; processing is not represented as Sweden-only. Global model deployments are not authorised. Model version, deployment, geography and observed token/latency metrics must be visible.

## Small corpus without AI Search

Allowlisted lookups by product/formulation and evidence ID are sufficient for a small synthetic corpus. They are deterministic retrieval, not vector search. Add AI Search only after retrieval scale/quality tests establish the need.

## Synthetic first, not a clinical service

No patient identifiers, dose equivalence, clinical approvals, real reporting or partner writes. The reference can demonstrate technical enforcement without asserting legal certification or patient benefit. Simulated reviewer feedback is always labelled fictional. The single demo owner combines reviewer roles for convenience; production segregation of duties remains a readiness gate.

## Failure boundaries

| Failure | Required behaviour |
|---|---|
| Model unavailable / budget exhausted | Explicit failed or escalated investigation; no invented success |
| SQL unavailable | Approval and execution fail closed |
| Supplier stale or incompatible | Candidate rejected or escalated |
| Changed proposal/evidence | Previous approval invalidated |
| Duplicate execute request | One persisted simulated receipt |
| Evidence storage unavailable | Export pending/error, never falsely sealed |
| Workflow restart | Recover durable state and reconcile persisted requests |

## References

- [Agent design patterns](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/ai-agent-design-patterns)
- [Durable code constraints](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-code-constraints)
- [Durable storage providers](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-storage-providers)
- [ADLS introduction](https://learn.microsoft.com/en-us/azure/storage/blobs/data-lake-storage-introduction)
- [Storage feature support](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-feature-support-in-storage-accounts)
- [Model data privacy](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/openai/data-privacy)
