# SupplyGuard Copilot: panel narrative and demo

Confirm the actual panel slot before choosing a slide count. This is a runbook, not evidence of a rehearsal or a completed assessment.

## Outcome hook

"We can investigate a medicine-supply risk without delegating clinical authority or stock-control powers to a language model. SupplyGuard makes the evidence, the limits and the approval boundary visible."

Open a clearly labelled previously completed **synthetic** case to show the outcome within two minutes. Do not present a saved run as current inference.

## Main argument

1. Problem and decision: fragmented supply evidence, scarce stock and accountable mitigation.
2. Options: deterministic workflow alone, application-controlled agents, managed runtime, low-code or self-hosted models.
3. Recommendation: bounded autonomous investigation inside deterministic authorisation.
4. Simple six-component architecture: browser -> App Service -> Durable Functions; Azure OpenAI handles the role-specific model calls, SQL records decisions, ADLS holds sources, Blob preserves evidence.
5. Demonstration: real tool choices, rejection of an incompatible/stale candidate, a version-bound approval and simulated receipt.
6. Evidence: actual measured quality/latency/cost and failure counts, with synthetic labels and denominators.
7. Honest boundaries: no live agency feeds, clinical approval or patient-outcome evidence.

## Website sequence

1. Open the hosted [SupplyGuard home](https://app-supplyguard-dev-def4.azurewebsites.net/)
   and show the four medicines needing review. Open [Warfarin's outlook](https://app-supplyguard-dev-def4.azurewebsites.net/outlook?medicine=MED-7029).
   Use **Jump to next delivery** to show how a planned receipt lifts stock, then
   **Jump to first gap** to show what happens when the next delivery is missed.
2. Open the [saved Warfarin investigation](https://app-supplyguard-dev-def4.azurewebsites.net/agents?medicine=MED-7029&case=8b7892a936de417dac695b1e0e43d972).
   It records a completed hosted Azure OpenAI run, not Replay. Opening it does
   not start inference. **Run demo investigation** creates another saved,
   metered run. The five roles are steps in one workflow, not five Foundry agents.
3. While it runs, show the overall status. Individual progress is not streamed.
   Once completed, show the five role outputs. Expand **Recorded evidence** on
   Sourcing to show which read-only catalogue tools actually ran. Tool arguments,
   tool results and hidden reasoning are not captured in this trace.
   Point out **Estimated AI cost: NOK 0.16** on the saved run. Expand **How this
   was estimated** to show the recorded input and output tokens and dated
   retail rates. This is a model-token estimate, not the cost of running
   SupplyGuard or an Azure invoice.
4. Open **Case review** to inspect the deterministic forecast, operational
   criticality, candidate checks and allocation. The sourcing role alone can
   select read-only supplier tools. Review the English and Norwegian drafts;
   translation and clinical advice have not been validated.
5. Return to **Medicine outlook** to show Supplier 01 (Fjordhaven Medical):
   a demo placeholder offering 7,080 units,
   five-day lead time, £13 versus £10 per unit (£21,240 extra). The baseline
   does not change until an intervention is modelled. The saved proposal was
   left pending human approval until 14:49 UTC on 19 November 2026. After that
   window the trace can still be shown, but a fresh investigation is needed
   to demonstrate a pending decision. No order or external message is sent.

An older case can lack specialist execution records. **Replay is rule-based and
does not demonstrate AI.** A new live trace must be obtained and verified before
claiming these model steps or tool calls as assessment evidence.

## Recovery

If a service fails, show the explicit error first. Retry only within the configured policy. If unavailable, announce a switch to an actual saved evidence bundle/recording from a known commit. Never silently replace live output with replay fixtures. A recording cannot prove an unimplemented path.

## Likely challenges

| Challenge | Defensible answer |
|---|---|
| Why five agents? | Five domain responsibilities, not five microservices. Bounded model autonomy is useful for investigation, not arithmetic or authority. |
| Why Fabric? | The hosted baseline is generated synthetic data published through Fabric and Azure storage; local Replay uses files. Neither represents live supplier or pharmacy feeds. |
| Why SQL and Durable storage? | Business decisions/transactions and orchestration history have different responsibilities. |
| Is this clinically safe? | This is a synthetic engineering demonstrator, not a clinically validated service. |
| Does approval solve regulation? | No. Competent decision rights, legal classification and real data contracts remain gates. |
| What if data changes? | Proposal/evidence version invalidates approval; execution rechecks it. |
| Does synthetic forecasting prove value? | No. Real point-in-time backtests and prospective evaluation are still required. |
| What is the cost? | Separate standing platform charges, inference per case and security-plan charges; use the dated cost report, not a token-only number. |

## Rehearsal

Practise executive and technical variants. Restate the actual challenge, answer it first and acknowledge uncertainty. Record real feedback only. Do not invent assessor/practitioner engagement, rehearsal results or distribution metrics.
