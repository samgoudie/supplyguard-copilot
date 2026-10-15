# SupplyGuard Copilot: panel narrative and demo

Confirm the actual panel slot before choosing a slide count. This is a runbook, not evidence of a rehearsal or a completed assessment.

## Outcome hook

"We can investigate a medicine-supply risk without delegating clinical authority or stock-control powers to a language model. SupplyGuard makes the evidence, the limits and the approval boundary visible."

Open a clearly labelled previously completed **synthetic** case to show the outcome within two minutes. Do not present a saved run as current inference.

## Main argument

1. Problem and decision: fragmented supply evidence, scarce stock and accountable mitigation.
2. Options: deterministic workflow alone, application-controlled agents, managed runtime, low-code or self-hosted models.
3. Recommendation: bounded autonomous investigation inside deterministic authorisation.
4. Simple six-component architecture: browser -> App Service -> Durable Functions; Foundry reasons, SQL records decisions, ADLS holds sources, Blob preserves evidence.
5. Demonstration: real tool choices, rejection of an incompatible/stale candidate, a version-bound approval and simulated receipt.
6. Evidence: actual measured quality/latency/cost and failure counts, with synthetic labels and denominators.
7. Honest boundaries: no live agency feeds, clinical approval or patient-outcome evidence.

## Live sequence

- Create normal-shortage scenario. Explain that the generated source release is reproducible and initially has no generated results.
- Start investigation. Show the model/deployment/version/profile and activity log.
- Inspect forecast tool output, explicit synthetic criticality factors, retrieved candidate records and stock-conserving allocations.
- Open both draft languages; point out that professional translation and clinical advice have not been validated.
- Enter a reviewer rationale and approve the current proposal. Execute a simulation and export its evidence.
- Create stale-supplier or incompatible-formulation case. Inspect rejection/escalation.
- Approve a fresh proposal, simulate a source change and demonstrate that old approval cannot execute.

## Recovery

If a service fails, show the explicit error first. Retry only within the configured policy. If unavailable, announce a switch to an actual saved evidence bundle/recording from a known commit. Never silently replace live output with replay fixtures. A recording cannot prove an unimplemented path.

## Likely challenges

| Challenge | Defensible answer |
|---|---|
| Why five agents? | Five domain responsibilities, not five microservices. Bounded model autonomy is useful for investigation, not arithmetic or authority. |
| Why not Fabric? | The reference design uses ADLS for the small synthetic dataset; local Replay uses files. Azure storage is not yet deployed. Fabric is a justified analytical extension, not a prerequisite. |
| Why SQL and Durable storage? | Business decisions/transactions and orchestration history have different responsibilities. |
| Is this clinically safe? | This is a synthetic engineering demonstrator, not a clinically validated service. |
| Does approval solve regulation? | No. Competent decision rights, legal classification and real data contracts remain gates. |
| What if data changes? | Proposal/evidence version invalidates approval; execution rechecks it. |
| Does synthetic forecasting prove value? | No. Real point-in-time backtests and prospective evaluation are still required. |
| What is the cost? | Separate standing platform charges, inference per case and security-plan charges; use the dated cost report, not a token-only number. |

## Rehearsal

Practise executive and technical variants. Restate the actual challenge, answer it first and acknowledge uncertainty. Record real feedback only. Do not invent assessor/practitioner engagement, rehearsal results or distribution metrics.
