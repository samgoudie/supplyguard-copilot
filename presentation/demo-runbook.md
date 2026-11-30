# SupplyGuard Copilot: panel narrative and demo

Confirm the actual panel slot before choosing a slide count. This is a runbook, not evidence of a rehearsal or a completed assessment.

**Status context:** This prototype depicts the integration state of 16 November 2026.
The application subsequently gained delegated Fabric chat and public-news briefings;
the presentation remains offline and does not call either live service. See the
[current application notes](../README.md#how-it-works).

## Interactive process prototype

Open [SupplyGuard process explorer](supplyguard-process-explorer.html) directly in a
browser. It is an offline, standalone HTML prototype: no build, dependencies,
credentials, service calls or live application changes are required.

The visual design takes its presentation cues from Ubiquitous Innovation: an
atmospheric dark canvas, large serif headlines, warm accents, restrained panels
and a persistent chapter rail. Its content, illustrations and code are original;
system fonts and embedded vectors keep the page self-contained. The RMG HTML
remains the inspiration for grouped product cards, colour-coded animated
connections and path highlighting. There are no RMG components or alternative
"Option A/B" architectures. Seven opening chapters frame the presentation:

1. **01 / Introduction** (`Case Study 10 / Introduction`): simple title slide
   for *Multi-Agent Medicine Shortage Management for Contoso Pharma*,
   presented by Sam Goudie, Sr Solution Engineer at Microsoft.
2. **02 / Why we are here** (`Case Study 10 / Why we are here`): the case-study
   problem statement in italics on the starry ambient background.
3. **03 / The state of today** (`Business challenge`): surging
   shortage alerts across marketing-authorisation holders (MAHs), wholesalers
   and hospitals; the four-step manual triage/sourcing bottleneck; and where
   outputs are sent in the process (pharmacies and wholesalers for EU/EEA alternative
   import orders and regional stock allocation, clinicians and patients for
   substitution guidance and public alerts, and the EMA shortage platform for
   European Shortages Monitoring Platform filings).
4. **04 / The business case** (`Case Study 10 / The business case`): the three
   core business drivers and objectives—**Regulatory mandate** (Feb 2025 mandatory
   EMA ESMP reporting), **Financial cost** (up to 5× emergency import costs when
   shortages are not detected early), and **Public trust** (shortage notifications
   tripling over two years with parliamentary escalation).
5. **05 / Target outcome** (`Target outcome & SupplyGuard Copilot`): target board
   outcomes (6–8 weeks earlier detection, faster Nordic/EU sourcing, fewer
   unmitigated critical shortages and ESMP reporting compliance) and how
   SupplyGuard Copilot delivers them through five governed specialist AI roles
   (Prediction, Criticality, Sourcing, Allocation, Communication) with a human
   gate for anything outside of standard practice.
6. **06 / Specialist agents** (`SupplyGuard Copilot / Specialist AI agents`): an
   animated orchestration stage showing SupplyGuard Copilot at the top command hub
   managing the five specialist agents (Shortage Prediction, Criticality
   Assessment, Alternative Sourcing, Allocation Coordination, and Communication),
   highlighting what each agent represents, the end-to-end job it owns, and how
   all outputs consolidate into the human pharmacist approval gate.
7. **07 / Agent governance** (`Agentic architecture brief`): three-circle Venn
   composition with the SupplyGuard Copilot shield at the central intersection
   between the shortage case supervisor and clinical pharmacist panel approval
   authority, surrounded by Every specialist agent (`L2–L4`), Every autonomy tier,
   and Every guardrail (human approval, partner APIs, ESMP formats, zero patient
   data).

These are grounded in the supplied Case Study 10, read from
`C:\Users\sagoudie\.copilot\repos\copilot-worktrees\supplyguard-copilot\samgoudie-verbose-sniffle\usecase.md`.
That source was present in the other chat's checkout, not this checkout at the
time of editing. It is an authoring reference, not a runtime dependency.
The current-state narrative is a case-study scenario, not an observed assessment
of agency operations. The **6-8 weeks earlier** detection goal is visibly a target,
not a measured result or a claim based on the forecast horizon. Clinical
validation, real procurement and reporting compliance are not claimed for the
prototype. It still uses generated data and simulated actions.

The opening chapters use dedicated stages (`#intro-stage`, `#challenge-stage`,
`#business-case-stage`, `#target-outcome-stage`, `#agent-jobs-stage` and `#agent-network-stage`) that pause cleanly when motion
is paused or reduced-motion is enabled. They use the existing staggered entrances,
motion controls and chapter slider; nothing advances automatically.

**Explore the app** leads into **08 / Overview**, with
an original, luminous infinity-shaped story map inspired by the lifecycle
composition on Ubiquitous Innovation slide 9. A centred, width-capped composition
keeps the loop's natural 5:2 proportions and fits above the chapter slider rather
than stretching to fill the viewport. The route draws from **Anticipate** at the upper left; unnumbered
stage labels follow the loop in story order, then their business needs appear.
The softly glowing highlight starts just after **Connect** once the entrance
finishes, completing a lap in about 8.5 seconds. Opening the overview again
resets it to that starting point.
Each stage briefly glows in its own accent colour as the light passes through.
All eight stages are clickable; this is story navigation, not a diagram of live
service calls or an automatic monitoring cycle. It introduces
earlier warning, prioritisation, evidence, external context, investigation,
human control, traceability and the connected application. Fact-chat and news
are dashed and marked as potential, unconnected experiences here as well as in
their scenes. Narrow or short browser windows turn the map into a connected vertical
journey so the business summaries remain readable.
Choose a topic or **Follow the process** to continue. The existing eight stages
now occupy chapters **09-16**, with **Previous / Next chapter** controls: prepare the
forecast upstream, sign in and review an automatically flagged warning, ask about source facts, explore external news, investigate
supplier options, review/approve, simulate/retain the outcome, then reveal the
whole application. **Start again** returns to the opening introduction.

An original, low-contrast space-like background uses softly glowing stars at
three depths and faint nebula washes. Particles drift in mixed horizontal and
diagonal directions, with nearer stars moving faster than distant ones.
Repeated star fields wrap seamlessly, without back-and-forth motion or a
visible reset. There are no
network lines, medicine icons, flashes or fast particles.
It is purely decorative, not telemetry or an additional application connection.
It is embedded SVG/CSS with no network requests. The header's **Pause motion**
control stops the background, story loop, animated walkthroughs and application-flow
animation, and prevents scene entrance transitions. Selecting a chapter while
paused shows its complete, still visual; resuming restores its motion.
Reduced-motion preferences stop animation automatically; hidden browser tabs
also pause the background and data flows.

The bottom chapter slider uses full business-topic labels and can jump to any
of the sixteen chapters. Scroll or swipe the strip, or use its earlier/later
arrows to advance or step back through the chapters. Selecting a chapter keeps it in view; resizing
recentres the selection. Reduced motion and manual pause disable smooth sliding.
On phones and portrait tablets it sits above Previous/Next; wider landscape
screens keep a single row. The slider remains available at every screen size. The
**Overview** button beside the chapter count returns to chapter 08 on every screen size.
Left/right arrow
keys move through the story; they do not intercept typing or forecast-step
controls. Navigation returns to the top of the selected scene. Narrow screens
retain Previous/Next and the chapter count without squeezing all sixteen chapters
into the footer. **Full screen** enters presentation mode when supported;
Escape or **Exit full screen** returns to the browser. Scene transitions and flow
animation respect reduced-motion preferences. Chapters never advance automatically.
An embedded browser may refuse full screen; the page shows that error and keeps
the story usable in its existing window.

The **Classic version** link opens the pre-redesign layout, preserved as
[SupplyGuard process explorer (classic)](supplyguard-process-explorer-classic.html).
Its new **Back to modern version** link returns to the primary story.
An untouched, byte-for-byte copy is retained separately as
[SupplyGuard process explorer (original)](supplyguard-process-explorer-original.html).
To restore that original as the primary page, use:

```powershell
Copy-Item -LiteralPath 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\supplyguard-copilot\presentation\supplyguard-process-explorer-original.html' -Destination 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\supplyguard-copilot\presentation\supplyguard-process-explorer.html'
```

The classic page changes only its header navigation; its original layout and
story remain intact. All versions work offline. Keep the primary and classic
files together for two-way navigation; keep the original file for a clean rollback.

Chapter 09 distinguishes automated detection from generative AI. The Fabric
notebook calculates demand and projected stock when explicitly run, then
publishes a serving release. On loading that forecast, the dashboard
automatically identifies the first projected stock balance at or below zero and
highlights risks within eight weeks. The planner reviews these warnings rather
than calculating them. There is no recurring refresh, continuous AI monitor,
automatic case creation or notification service. Forecast preparation precedes
sign-in; the dashboard warning is derived on load.

Chapter 09 includes four selectable explanations with annotated graphics:
read past usage, estimate future need, balance stock against assumed
replenishment, and flag the first projected shortfall. These explain the actual
seasonal/recent-demand approach and stock-balance calculation in plain English,
not an invented AI thought process. Demand evaluation is not claimed to measure
shortage-detection accuracy, and assumed replenishment is not a confirmed order.

The same small lifecycle appears above each chapter's walkthrough, with the
current stage highlighted. Its route draws before the scene's elements build
and implemented tool/data-flow animations become visible. Text, route drawing,
stage labels and explanatory details have separate entrance timings; navigation
can interrupt them without leaving stale or hidden content. Keyboard focus
completes the overview entrance so its selected stage is immediately visible.

Each chapter builds its text and diagram elements in sequence rather than
swapping a static picture. The eight original, embedded vector walkthroughs
show a drawing stock outlook, a dashboard warning, required evidence for a
proposed conversation, proposed source-verification checks, the bounded
AI/tool exchange, a proposal awaiting human review, a simulated receipt trail,
and the connected application map. Forecast-step controls also highlight the
matching calculation stage in the main visual. Only the selected chapter's
walkthrough is mounted and animated. Nothing animates an approval, retrieves
news, contacts a supplier or calls a service. Captions and accessible descriptions identify
these as concept illustrations, not screenshots, live news or real transactions.
They require no external image service or network requests. Each stage also
explains the automation/AI contribution and the retained human or code controls.

The on-page wording presents an application journey, without implementation-status
badges, repeated prototype disclaimers or deployment-evidence dates. This is a
presentation change, not a live-service health assertion. Material boundaries
remain visible: generated data, simulation-only execution and the prototype's
unconnected conversational/news scenes.

Fact-chat and external-news scenes are visibly marked as potential experiences:
the presentation does not connect to the application's Fabric conversational
agent or public-news briefings. Local Replay chat is bounded and rule-based. No
news is fetched or treated as verified inventory, and external research is not
an input to the current supplier tools or an authority to approve action.

Only the selected scene and its relevant product cards are shown. Each card
explains its responsibility at that stage; moving connections show the
corresponding implemented paths. Unrelated products stay hidden rather than
adding visual noise. Select a visible product for implementation detail. The
final step restores all eight products, their complete descriptions and the
whole application's connections.

The fact-chat and news stages show the existing interface separately from
dashed cards for missing integrations. They do not animate a working Fabric
conversation or news search. The text connection table follows the current
stage, while technical overview notes remain hidden until the finale.

The example is not an app screenshot, live case,
measured result or executable workflow: clicks do not create a case, record
approval or contact services. Example suppliers and release/proposal IDs are
fictional. There is no automatic advance.

The final architecture has two layers. The request starts with the **end user** and
passes through **Azure App Service**, **Durable Functions** and **Azure OpenAI
inference in Microsoft Foundry**. Paired arrows distinguish requests, tool calls
and returned results. The data foundation shows **Microsoft Fabric**, its
published **Azure Blob serving copy**, the **Azure SQL ledger**, and separate
**Data Lake Gen2 case-source / Blob evidence storage**.

Each product explains its work in-place. Select one for implementation details
and safeguards. The model chooses authorised supplier tools; Functions executes
them against the pinned source. Code calculates and validates policy results.
There is deliberately no model-to-Fabric or Functions-to-SQL/lake/evidence arrow:
the API owns store access. The completion strip explains return to the web
interface, human approval and the separate simulated execution request.

What-if planning and chat remain in a separate, initially collapsed section.
The header's Pause/Resume motion control is available on the overview as well
as all eight detailed stages; reduced-motion settings disable animation.
On narrow screens the products stack without horizontal scrolling. A text
connection table preserves direction and meaning independently of the arrows.

Moving lines are **not live telemetry**. Five specialist capabilities belong to
one workflow, case execution is simulation-only, and the what-if/chat descriptions
explicitly distinguish implemented UI from gated or unconnected hosted execution.
The visual revision is dated 16 November 2026; deployment evidence in this
checkout remains dated 27 October. The diagram does not assert current service
health or baseline freshness. Supporting Markdown links require the file to remain in
the repository; the diagram itself works as a single copied HTML file.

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
