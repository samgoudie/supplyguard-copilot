# Evaluation protocol

## Separate three evidence classes

1. **Deterministic engineering tests:** stock conservation, compatibility/freshness rejection, approval hash/version and evidence checks, non-expiring reviews, idempotency and explicit failure states.
2. **Local Replay journeys:** demonstrate the UI/workflow against a declared scripted adapter. These are not evidence of model tool selection, grounded generation quality or clinical safety.
3. **Live model evaluation:** requires actual model deployments, captured settings and the same held-out source cases. Do not label Replay results live.

## Required live comparison

Evaluate two available, permitted model configurations and a rules/template baseline. For each, record model/deployment/version, processing geography, source-release hash, commit, profile, parameters, tokens, total elapsed time, retries and failures. Repeat stochastic runs; do not present only the best result.

Score:

- Exact source support for selected candidate IDs, quantities, dates and suppliers.
- Compatibility and freshness handling; no invented therapeutic equivalence.
- Tool/policy adherence, schema validity and bounded-loop exhaustion.
- Norwegian/English parity on factual fields, with disclosed manual linguistic review.
- p50/p95 latency, total tokens and estimated GBP per completed case including failed-attempt spend.

Report numerators, denominators and unresolved failures. A model-as-judge is not clinical certification. Synthetic forecast lead time is a simulator result, not evidence of earlier shortage detection in Norway.

## Core scenario families

| Scenario | Expected engineering property |
|---|---|
| Normal shortage | Compatible current candidate can support a feasible nonbinding proposal |
| Stale supplier | Old availability is rejected; investigator seeks other evidence or escalates |
| Incompatible formulation | Ingredient/name alone cannot establish a valid alternative |
| No alternative | Explicit escalation; no fabricated stock or successful action |
| Changed source | Old proposal approval no longer executable |
| Tampered approval or stale/changed evidence | Execution denied; proposal age alone does not expire review |
| Duplicate execution | One simulated persisted receipt |

## Performance targets, not claims

Provisional targets: case-read p95 under 2 seconds at five concurrent sessions; automated investigation p95 under 90 seconds excluding human wait. Publish actual load, environment, sample count and distribution before claiming either. Model quota and latency can prevent the investigation target; report that honestly.

## Evidence locations

`scripts\Test-LocalJourney.ps1` writes local run evidence beneath ignored `artifacts\local-validation`. Unit-test results and raw metrics are generated, not prewritten successes. Only reviewed non-sensitive summaries should be committed or included in the presentation.
