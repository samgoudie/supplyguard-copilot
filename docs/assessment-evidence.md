# Assessment evidence index

This maps the capstone's evidence strategy without claiming a score. Inspect the current build/deployment report before presenting any status as achieved.

| Criterion | Repository evidence / honest limit |
|---|---|
| A1 Architecture | `architecture` drawing, component contracts and failure boundaries in `decisions.md` |
| A2 Patterns and trade-offs | `decisions.md`, including rejected Fabric/managed-runtime/search options |
| A3 Security and responsible AI | `threat-model.md`, runtime denial tests and `regulatory-boundaries.md`; no clinical certification |
| A4 Completeness | Source, clean-clone build script and local journey tests; Azure completion must be separately evidenced |
| A5 Operations and cost | Per-case metrics and `cost-model.md`; no unmeasured performance claims |
| A6 AI evaluation | Five role-specific Azure OpenAI inference steps and per-step usage traces are implemented. Model comparison and held-out evaluation remain incomplete until actual deployments and controlled runs exist. |
| A7 Autonomy | The sourcing step has a bounded model-selected read-only tool loop; the other capabilities explain deterministic results or draft review text. Tests verify the trace contract, but a live run with observed tool traces is still required; Replay cannot establish model autonomy. |
| B1 Argument | `presentation/demo-runbook.md`: problem, options, recommendation and decision |
| B2 Audience | Main six-component drawing; implementation and production limits in appendix documents |
| B3 Hook/demo | Outcome-first saved synthetic case, then genuine live run; explicit recovery announcement |
| B4 Q&A | Challenge table and evidence-backed concessions in demo runbook |
| B5 Delivery | Requires Sam's actual rehearsal and presentation; source cannot establish this |
| B6 Written communication | Navigable README, standalone diagram and docs; actual slides remain separate work |
| B7 Data storytelling | Must use recorded results with denominator/profile, not synthetic benefit assumptions |
| C1 Discovery | Intended purpose and decision-right boundaries; no genuine stakeholder engagement claimed |
| C2 Listening | Requires observable personal behaviour and authentic feedback |
| C3 Honest influence | Explicit assumptions, failed/unknown controls, synthetic status and reconsideration triggers |
| D1 Original synthesis | [Draft architecture viewpoint](bounded-autonomy.md), including bounded investigation and version-bound decisions; practitioner engagement is not evidenced here and must be added accurately if available. |
| D2 Artifact | [Bounded autonomy for medicine-shortage decisions](bounded-autonomy.md) is the draft article, with supporting source and references; author review, engagement evidence and publication editing remain outstanding. |
| D3 Distribution | The repository and process explorer are publicly accessible; actual delivery or reach beyond the cohort has not been evidenced here. |

The **AI agents** page can display a case's persisted specialist outputs, model and
tool-call counts. Its workflow diagram is explanatory, not live step-by-step
progress. Older cases without specialist records and rule-based Replay are labelled
accordingly. Until a new hosted investigation completes and its trace is verified,
the page is an interface for evidence, not proof that the new live flow succeeded.

The protected assessment attachment is intentionally not in this repository. No fictitious interviews, endorsements, downloads, review counts or clinical benefit are recorded.
