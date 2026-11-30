# Case Study 10

> **Scenario boundary:** This is the supplied fictional case study, not verified
> evidence about a named agency. Its notification volumes, cost multiples,
> reporting claims and proposed outcomes are assumptions or objectives, not
> measured results or proof of a working reporting integration. See
> [regulatory boundaries](docs/regulatory-boundaries.md) and the
> [EMA platform](https://esmp.ema.europa.eu/) for separately sourced context.

## Multi-Agent Medicine Shortage Management for a Norwegian Medicines Agency

| Attribute | Details |
|---|---|
| **Industry** | Public Health (Medicines Regulatory) |
| **Operating Region** | Norway, with EMA coordination and Nordic joint procurement |
| **Headquarters** | Norway |
| **Regulatory Context** | EU Pharmaceutical Strategy shortage rules; EMA ESMP; GDPR; Norwegian Health Registry Act |

## Business Challenge

The national medicines agency receives thousands of shortage notifications a year from marketing-authorisation holders, wholesalers and hospitals. Assessing criticality, finding alternatives, coordinating with pharmacies and communicating with clinicians is manual and slow. Winter shortages of antibiotics and paediatric formulations led to public criticism. The agency must also report to the EMA shortage platform in new formats.

## Transformation Objective

Implement an agent network that predicts and detects shortages, assesses clinical criticality, sources alternatives across Nordic and EU markets, coordinates allocation with wholesaler agents, and drafts clinician and public communications.

## Agentic Architecture Brief

| Agent | Owns end-to-end | Autonomy level |
|---|---|---|
| **Shortage Prediction Agent** | Forecasts risk from supply, demand and manufacturer signals | L4 - autonomous |
| **Criticality Assessment Agent** | Scores clinical impact using therapeutic-alternative data | L2 - recommend to pharmacists |
| **Alternative Sourcing Agent** | Searches EU/EEA availability; contacts wholesaler agents | L3 - acts, pharmacist approves imports |
| **Allocation Coordination Agent** | Proposes rationing across regions and hospitals | L2 - recommend |
| **Communication Agent** | Drafts clinician guidance and public notices in Norwegian and English | L3 - drafts, communications approves |

**Orchestration:** Shortage case supervisor per molecule; wholesaler and hospital pharmacy agents integrate via secure APIs; clinical pharmacist panel is the approval authority.

**Governance, safety and evaluation:** Public-sector transparency of agent recommendations; no patient-level data required; EMA reporting formats validated; human accountability documented per case.

## Expected Outcomes

Shortage detection 6-8 weeks earlier, faster alternative sourcing, consistent criticality decisions, and improved public confidence.

## Why Now (2026-2028)

Since February 2025 shortage notifications also flow to EMA's European Shortages Monitoring Platform; the Norwegian Medical Products Agency (DMP) launched new notification processes in 2026 after Nordic antibiotic and paediatric shortages became a political issue.

## Business Case

**Each avoided critical shortage prevents cancelled treatments and political escalation; the agency's mandate depends on visible responsiveness.**

Value at stake: a critical shortage cancels treatments and triggers emergency imports at 3-5 times normal cost; the agency's mandate and budget depend on visible responsiveness. Cost of inaction: shortage notifications have tripled, the EMA platform imposes new reporting formats, and last winter's antibiotic shortages became a parliamentary issue. Executive sponsor: Director-General of the agency, with the Ministry of Health. Success measures: shortage detection lead time, time to secure alternatives, number of critical shortages with unmitigated impact, and reporting compliance.
