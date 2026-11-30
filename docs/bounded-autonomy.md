# Bounded autonomy for medicine-shortage decisions

*By Sam Goudie, Azure Infrastructure Solution Engineer · Reference implementation: [samgoudie/supplyguard-copilot](https://github.com/samgoudie/supplyguard-copilot)*

> SupplyGuard is a synthetic reference
> implementation, not a clinical or regulatory service. This article
> presents an architectural position and engineering observations, not
> evidence of real-world shortage reduction or clinical safety.

## The decision

A language model can help a supply team investigate unfamiliar evidence. That
does not mean it should decide what stock exists, determine clinical
equivalence or place an order. The useful boundary is not "AI or human" across
the whole workflow: it is **which decision is being made, what evidence it
depends on, and who can authorise the consequence**.

My recommendation is to let AI explore an allowlisted set of read-only tools
and explain a proposed response, while ordinary code calculates and checks
operational facts. Bind any review to the proposal and source evidence the
reviewer actually saw. Keep consequential actions separate and explicitly
authorised. Start with a simulation; expand authority only when the data,
owners, controls and evidence justify it.

SupplyGuard applies this approach to a fictional medicine-shortage scenario.
The [case study](../usecase.md) supplies the problem framing, not verified
statistics about a real agency. The
[European Shortages Monitoring Platform](https://esmp.ema.europa.eu/) is a real
platform, but its existence does not validate the case study's cost,
notification-volume or intervention claims.

## Choose the boundary before the model

| Decision or activity | Recommended authority | SupplyGuard example |
|---|---|---|
| Forecast and prioritise | Code calculates from declared inputs; a person owns the policy and assumptions. | Stock balance, synthetic criticality and regional allocation use deterministic rules. |
| Investigate alternatives | AI may select from authorised read-only tools; code checks the returned facts. | The sourcing step can request supplier data, but cannot create stock or establish therapeutic equivalence. |
| Handle an assessment | Apply explicit policy; route exceptions to a qualified reviewer or escalate. | A qualifying low-risk assessment can be automatically handled; a price shock requires review and other unmet conditions may prevent automatic handling. This does not authorise a real-world action. |
| Act on a proposal | A named decision-maker approves the relevant proposal and evidence; a separate action rechecks them. | The demonstration records only a simulated receipt. It sends no order or external message. |

This is not a claim that every assessment requires a human, or that an
automatically handled assessment is a clinical decision. The actual decision
rights, threshold values and reviewer qualifications need the responsible
organisation's approval before real use. The repository's
[design decisions](decisions.md) describe the implementation and its limits.

### When to choose a different pattern

- **Rules only:** use when the inputs, choices and outputs are stable and
  explainable without model interpretation. It is cheaper to reason about and
  easier to test, but struggles with open-ended investigation.
- **Bounded AI investigation:** use when selecting or interpreting evidence is
  useful, but tools can remain read-only and results can be checked. It adds
  model cost, latency and failure modes; a tool call is a request to
  application code, not independent authority.
- **External action:** treat this as a separate design, not a configuration
  switch. It needs verified partner contracts, identity, authorisation,
  idempotency, recovery and an agreed human accountability model. None is
  established by this synthetic demonstration.

The [Microsoft AI agent orchestration guidance](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/ai-agent-design-patterns)
describes general patterns. The boundary above is this project's application
of those ideas, not a claim that Microsoft guidance endorses the specific
medicine workflow.

## The decision contract: evidence, policy and version

The core design choice is to make the decision auditable outside the model's
conversation. A case pins its source; a proposal carries a version and hash;
the application records a review against that proposal and rechecks the
evidence before simulated execution. A changed proposal or evidence must not
quietly inherit a previous approval.

![The Bounded Autonomy Decision Contract: five stages across ADLS Gen2 and .NET Core deterministic rules, Azure Durable Functions and Azure OpenAI bounded read-only investigation, Azure SQL Database hash-locked ledger, Microsoft Entra ID human authorisation, and App Service plus Blob Storage pre-execution recheck and idempotent receipt](architecture/bounded-autonomy-flow.svg)

The implementation uses Azure Functions for orchestration, with application
code executing the permitted tool calls. SQL stores business decisions rather
than treating orchestration history as the approval ledger. That separation
costs more operational components, but makes the decision record and its
failure boundary explicit. A managed agent runtime is a legitimate alternative;
reconsider it when its operational benefits outweigh the added state,
networking and governance dependencies for the workload.

These are engineering controls, not clinical or legal certification. In
particular, the demonstration has no authorised real supplier feed, partner
write, prescribing function or statutory reporting integration. See the
[regulatory boundaries](regulatory-boundaries.md).

## Concrete implementation patterns you can adapt

An architect adopting this pattern in a regulated workflow can reuse three
concrete mechanisms directly from the codebase:

1. **Deterministic-first orchestration with hard execution budgets
   ([`AzureOpenAiAgentService.cs`](../src/SupplyGuard.Core/AzureOpenAiAgentService.cs)).**
   The service computes `ProjectForecast`, `ScoreCriticality`, `AssessCandidates`
   and `Allocate` in ordinary .NET code *before* calling Azure OpenAI, then passes
   those values as read-only grounded evidence. Hard guardrails cap every run at
   `MaxTokens = 16000`, `MaxRounds = 10`, `MaxToolCalls = 12` and a 90-second
   cancellation timeout, with `JsonUnmappedMemberHandling.Disallow` rejecting
   unexpected response fields. Only the **Sourcing** specialist receives read-only
   tools (`supplier_catalogue`, `supplier_list`, `supplier_read`); the other four
   specialists run with zero tools. If live model settings are missing, the
   service fails closed rather than silently falling back to Replay. Finally,
   `SupplyRules.ValidateOutput` verifies the combined result against the pinned
   source snapshot before anything is saved.
2. **Evidence- and version-bound approval hashing
   ([`Rules.cs`](../src/SupplyGuard.Core/Rules.cs)).**
   `SupplyRules.BuildProposal` computes a SHA-256 hash over
   `{ version, summary, facts }` — binding the source-evidence hash, forecast,
   criticality, candidates and regional allocation into the proposal identity.
   Before simulated execution can proceed, `SupplyRules.CanExecute` verifies the
   optimistic concurrency version, confirms the approval status, recomputes the
   proposal hash from persisted evidence and rechecks 24-hour supplier freshness
   and allocation conservation. Any tampered or changed proposal fails closed
   with HTTP 409, and duplicate execution requests return the same persisted
   simulated receipt.
3. **Explicit cost and latency budgeting
   ([`cost-model.md`](cost-model.md), [`build-status.md`](build-status.md)).**
   Private networking dominates standing platform cost in a small regulated
   environment (nine private endpoints and seven private DNS zones account for
   £51.92/month of an estimated £85–£150/month list-price envelope before VAT
   and Microsoft Defender for Cloud charges), whereas pay-per-token inference is
   small per case. In single-sample live probes on the normal-shortage synthetic
   release (16 October 2026, EU Data Zone), `gpt-5.4-mini` completed 4 model
   calls and 4 tool calls in 8.284 seconds using 4,398 input and 657 output
   tokens (~£0.0052 uncached list-price estimate), while `gpt-5-mini` took
   14.072 seconds using 5,037 input and 1,651 output tokens. These are
   single-run observations, not a production benchmark, and failed attempts must
   always remain in the unit-economics numerator.

## A concrete failure: five regions, no shortfall

One synthetic Amoxicillin assessment showed **five regions affected** even
though each regional projected shortfall was zero. This was a deterministic
scoring defect: the rule counted regional rows rather than regions with a
positive shortfall. It was not evidence of a model hallucination.

The correction counts only regions with positive projected shortfall. In the
[regression test](../tests/SupplyGuard.Core.Tests/RulesTests.cs), five zero
shortfalls produce zero affected regions; a fixture with one positive
shortfall produces one. Other factors still contribute to the score, so zero
affected regions does **not** mean zero overall criticality.

The previously saved assessment was deliberately left unchanged. New
assessments use the corrected rule (`SupplyRules.ScoreCriticality` in
[`src/SupplyGuard.Core/Rules.cs`](../src/SupplyGuard.Core/Rules.cs), verified by
`CriticalityCountsOnlyRegionsWithProjectedShortfall` in
[`tests/SupplyGuard.Core.Tests/RulesTests.cs`](../tests/SupplyGuard.Core.Tests/RulesTests.cs),
commit `c1faf53`); an old decision should not be silently rewritten to make
history look consistent with later code.

The transferable lesson is that model guardrails cannot compensate for a
wrong deterministic input. Make the calculation testable, retain the evidence
and version behind a decision, and make reassessment explicit.

## A practical starting checklist

1. **Name the decision and owner.** Separate a recommendation from an
   approval, and an approval from an external action. Agree who can do each.
2. **List the evidence and its limits.** Identify source, observation time,
   version and permitted use. Decide what happens when evidence is missing,
   inconsistent or unsuitable.
3. **Constrain investigation.** Allow only the tools and data needed for the
   task; bound calls, time and spend. Treat model output as untrusted until
   checked.
4. **Bind and recheck.** Record the proposal and evidence reviewed; reject
   stale or changed proposals and make retries idempotent.
5. **Test the uncomfortable paths.** Include incompatible or stale supplier
   evidence, no alternative, changed evidence and duplicate execution—not
   just a successful demonstration.
6. **Measure before expanding authority.** Record the source version, model
   configuration, sample sizes, failures, latency and cost. Review outcomes
   with the people who would own the real decisions.

The [evaluation protocol](evaluation.md) separates deterministic engineering
tests, local Replay and live model evaluation. Passing a unit test does not
prove clinical safety; Replay does not prove live model tool selection; and a
synthetic forecast does not prove earlier real-world shortage detection.

## Production readiness boundaries

This reference implementation demonstrates enforceable engineering boundaries on
synthetic data. Moving from a demonstrator to a production medicine-supply
service requires organisational and assurance work that code alone cannot
supply:

- **Clinical, legal and reporting governance:** real-world deployment requires
  current duty-holder and statutory reporting analysis, clinical safety
  validation, qualified multilingual review and approved data-sharing
  agreements.
- **Segregation of duties and security assurance:** a single demo identity
  conveniently combines operator and reviewer roles here; production use
  requires distinct reviewer/approver roles, formal threat-model sign-off and
  independent security testing.
- **Repeated live evaluation:** synthetic forecasts and single-sample probes do
  not prove real-world lead-time improvement or production model reliability.
  Before expanding automated authority, run repeated held-out evaluations across
  candidate models and review failures with domain owners.

## References and supporting evidence

- [SupplyGuard architecture decisions](decisions.md),
  [dated cost model](cost-model.md) and
  [architecture overview](architecture/README.md).
- [Bounded agent orchestration](../src/SupplyGuard.Core/AzureOpenAiAgentService.cs),
  [deterministic rules and proposal hashing](../src/SupplyGuard.Core/Rules.cs) and
  [focused regression tests](../tests/SupplyGuard.Core.Tests/RulesTests.cs).
- [Evaluation protocol](evaluation.md) and
  [regulatory boundaries](regulatory-boundaries.md).
- [Microsoft: AI agent orchestration patterns](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/ai-agent-design-patterns).
- [Microsoft: Azure Well-Architected Framework — Responsible AI in Azure workloads](https://learn.microsoft.com/en-us/azure/well-architected/ai/responsible-ai).
- [Microsoft: Azure Well-Architected Framework — Design principles for AI workloads](https://learn.microsoft.com/en-us/azure/well-architected/ai/design-principles).
- [Microsoft: Durable Functions code constraints](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-code-constraints).
- [European Medicines Agency: European Shortages Monitoring Platform](https://esmp.ema.europa.eu/).
