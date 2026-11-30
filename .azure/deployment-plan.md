# Amoxicillin regional shortfall correction

Status: Validated
Targets: `app-supplyguard-dev-def4` and `func-supplyguard-dev-def4`,
`rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

Correct the inconsistency where Amoxicillin shows five regions affected while
every regional forecast shortfall is zero. Count only regions with positive
shortfall in the operational criticality calculation, and make zero-shortfall
regional rows explicit in the UI. Add focused regression tests. The user
approved deploying the coordinated App Service and Function App code
correction while leaving the saved AI-approved case and all case data
unchanged. No infrastructure, settings, runtime or role changes are in scope.

- [x] Implement the correction and frontend regression test
- [x] Run backend tests
- [x] Validate the complete release
- [x] Deploy the approved application-code change to the test apps

- [ ] All validation checks pass
  - [x] 1. Core Validation (CLI, authentication, Bicep, validate, what-if)
  - [x] 2. Docker Build (not applicable; App Service)
  - [x] 3. Azure Policy Validation

## Validation Proof

Release build: staged frontend `npm test` passed 70/70; `npm run build` passed
TypeScript and Vite. Backend: temporary .NET SDK 8.0.428 was installed in the
session workspace;
`dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj
--no-restore --verbosity quiet` passed 129, skipped 2; `dotnet build
src\SupplyGuard.Api\SupplyGuard.Api.csproj --no-restore --verbosity quiet`
passed with zero warnings or errors. API and Function App packages published
successfully. A clean isolated Function publish hit a missing generated worker
extension asset; publishing from the repository with its existing generated
extension cache succeeded.

Azure CLI and authentication passed. `az bicep build --file
infra\main.bicep`, subscription-scope `az deployment sub validate`, and
preview-only `az deployment sub what-if` passed using the existing app's
parameters; what-if showed 15 creates, 74 modifications and 85 deletes. This
is preview only; none of those infrastructure changes are authorised or
applied. Azure Policy states for the resource group: 19 Compliant, 70 Exempt,
zero NonCompliant. No infrastructure or RBAC files changed. Docker is not
used by this App Service deployment.

Frontend build Node version: 26.13.0; package engine requires >=24. App Service
runtime remains `DOTNETCORE|8.0` and is not changed by this release. The saved
Amoxicillin case remains unchanged; deployment approval applies to application
code only.

## Deployment scope and gate decision

The existing Function App is Azure Storage-backed (`AzureWebJobsStorage__*`
settings are present; no Durable Task Scheduler connection setting is
configured). The deployment checklist calls for Durable Task Scheduler, but on
30 November 2026 the user directed proceeding with the regional-distribution
correction on this test app without that additional migration/check. Deploy only
the coordinated App Service and Function App code packages. Do not change
infrastructure, settings, runtime, identities, roles, or saved case data. A
partial App Service-only release is unsafe because the API and Function App
must use the same criticality rules.

## Deployment outcome — 30 November 2026

- App Service `app-supplyguard-dev-def4`: deployment
  `db1861a5-0203-4ab6-b6b7-c61aec6aaa9a`, `RuntimeSuccessful`.
- Function App `func-supplyguard-dev-def4`: deployment
  `781e58ae-3be6-4fba-a145-45de4793c5f5`, successful; all seven functions
  registered.
- Package SHA-256: API
  `CD9CACBDC0812660214F9B8445D4C028CE4B3D17887445863E03A0CB151BD25A`;
  Functions
  `9174A6F96C6D9393FF003068B8AE8D3AA6278EF58423C9BB25ECA5B20AB44B3D`.
- `GET /healthz` returned HTTP 200. The browser confirmed the Amoxicillin
  regional panel now says “No projected regional shortfall in the published
  forecast”; JavaScript and stylesheet assets returned HTTP 200.
- The stored case was not refreshed or edited. It remains AI Approved, v3,
  with its previously saved priority/criticality; the corrected scoring applies
  to new assessments.

---

# Failed cases display release

Status: Validated
Target: `app-supplyguard-dev-def4`, `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

On 30 November 2026 the user approved a frontend-only change to display all
failed cases under Past cases, without archiving or changing their stored
state. Failed cases remain current in the backend and can be retried; they
continue to occupy their medicine's current-case slot. Publish only the
frontend assets and index on the exact live baseline. No data, API,
infrastructure, role, setting or other case change is authorised.

Validation must include frontend tests, build, and a live-based browser check.
Upload fingerprinted assets before switching the index, preserve the current
index and assets for rollback, and verify health and the authenticated case
list after deployment. The user explicitly confirmed replacement of the live
index after validation. No resources will be created or resized.

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

30 November 2026: worktree frontend tests passed 70/70; an isolated copy of
the exact live source passed 69/69 and TypeScript/Vite production build.
Before the change, rebuilding this source reproduced the live JavaScript
and CSS SHA-256 hashes. A synthetic browser confirmed active cases appear
above Past cases, failed cases appear under Past cases with their status,
other past cases remain present, and the explanatory note is visible.

The Azure CLI helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if (14 create, 71 modify,
84 delete; none authorised or applied). The resource group's policy states
were 19 Compliant and 70 Exempt, with no NonCompliant states. No
infrastructure or role assignment files changed. The live runtime is
`DOTNETCORE|8.0`; Node 26.13.0 was used only for the frontend build.

Candidate JavaScript SHA-256:
`57292397EB9D97FBEBF4A19F76C738C940D393400C8811CF5C353AA7B4BBC21F`.
Candidate index SHA-256:
`0DF9EE9685C16503498348218D4FDE32DDDC41D1D05F2EDD1D3392FDD690AEC3`.
The generated CSS is unchanged from the live release.

## Deployment verification

30 November 2026: OneDeploy uploaded the JavaScript as deployment
`8e621abb-8917-4336-9769-13020e4f83ff` and switched the approved index as
deployment `0f303630-665f-46eb-a6b0-55d602169b36`; both returned status 4.
Live index, JavaScript and CSS hashes matched the candidate, `/healthz`
returned 200, and the previous JavaScript and both shared stylesheets
remained available.

The authenticated live case list showed five active cases above Past cases.
Past cases contained Budesonide labelled Failed and the retry explanation.
The workspace API still reported that case as `failed`, version 3. No case
action was performed.

Live role-assignment queries confirmed the existing API and Function identities'
Key Vault, storage and OpenAI roles match the resource-scoped assignments in
`infra/modules/role-assignments.bicep`; no role changes were made.

---

# Shortage cases visual release

Status: Validated
Target: `app-supplyguard-dev-def4`, `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

The user approved deploying the blue case panels, investigation-card contrast,
severity-coloured outlook and priority tiles, and removal of the highlighted
historical supplier notice on 30 November 2026. Build a static frontend from the
last deployed source with only these changes. Publish fingerprinted assets before
switching the existing index; retain the exact previous index and existing chat
stylesheet. Do not deploy infrastructure, restart the app, or change case data,
settings or role assignments.

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Role Assignment Verification

The existing Bicep assigns the API and Functions identities resource-scoped
Key Vault, storage, OpenAI and scheduler roles. This release adds no backend,
identity or role changes.

## Section 7: Validation Proof

30 November 2026: the isolated live-based candidate passed 68 frontend tests
and `npm run build` with TypeScript checking. An unmodified rebuild reproduced
the current live JavaScript and CSS hashes. The candidate differs from that
source only in the approved case presentation files. A synthetic browser check,
without injected preview CSS, confirmed the case colours, neutral unassessed
state, historical notice removal, current supplier warning, specialist text and
existing chat heading in all three themes.

The Azure CLI helper passed CLI, authentication, Bicep compilation, subscription
validation and preview-only what-if at 10:05 UTC (14 create, 71 modify,
84 delete; none to apply). Policy returned ten Exempt states and no
NonCompliant states. The App Service runtime is `DOTNETCORE|8.0`; Node 26.13.0
was used only to build the static frontend, whose package requires `>=24`.

Candidate SHA-256: index
`6BA748EEC102A143EB27546E5F006A6171C0097086EBAFDF4B9D056285348F0A`;
JavaScript `73809E3E4544083B7289B352D19ED91F6B819F74013656C10D293692DAD788F3`;
CSS `2E07C80980D220C812830B4AB98A80D99A2946636BE8CA4836151F4D405AC6F2`.

## Deployment verification

30 November 2026: deployed the CSS, JavaScript and index in that order using
static OneDeploy with cleaning and restart disabled. Deployment IDs
`e5fd3fa2-04c8-477f-a36f-f281dad5b52a`,
`add52bc6-1e17-49f6-bbce-8822103e573c` and
`30eb407a-35d1-4103-9c74-8b363a48fc9a` completed with status 4.
The live index and both new assets matched the candidate hashes, the previous
assets and chat stylesheet remained available, and `/healthz` returned 200.
The App Service was running.

After reloading the authenticated live app without preview styles, the three
themes showed the expected low, moderate, high and unassessed colours. The
historical notice was absent, the other supplier warning remained, and the
investigation trace and chat heading were readable. The lowest measured text
contrast was 5.32:1 for the metric tiles, 4.79:1 for specialist details and
10.69:1 for the chat heading.

Live role verification for the App Service managed identity confirmed
`Cognitive Services OpenAI User`, `Key Vault Secrets User`, `Storage Blob Data
Contributor` on both storage accounts, and `SupplyGuard Scenario Capacity
Operator` on the Fabric capacity. No infrastructure or role assignments were
changed.

The previous index is retained for rollback at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\case-visual-live-release\previous-index.html`.

---

# Chat theme stylesheet release

Status: Validated
Target: `app-supplyguard-dev-def4`, `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

The user approved releasing both chat designs on 30 November 2026. Upload
only the fingerprinted stylesheet and add its link to the current live index;
retain the original index for rollback. Do not deploy infrastructure, restart
the app, or change data, settings or role assignments.

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static stylesheet)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

30 November 2026: `npm --prefix frontend test` passed 66 tests and
`npm --prefix frontend run build` passed with TypeScript checking. Node
26.13.0 was used for building; the live runtime is `DOTNETCORE|8.0`.
The Azure CLI validation helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if (14 create, 71 modify,
84 delete; none to apply). Policy returned ten Exempt states and no
NonCompliant states. No role definitions, assignments or backend code are
part of this static release.

## Deployment verification

30 November 2026: uploaded `supply-chat-theme-5f1718bbff0851df.css` and
switched the index only after verifying the stylesheet hash and unchanged
baseline index. The published index matched the candidate, `/healthz`
returned OK, and the live browser confirmed both chat surfaces followed
all three theme selections. The original index is retained in the session
release folder as `previous-index.html`.

30 November 2026 follow-up: the live heading inherited the dark message
colour, so added an explicit light heading colour for the dark-theme headers.
Uploaded `supply-chat-theme-809c4768455ff3ab.css` and updated the index after
checking the stylesheet hash and confirming the live index still matched the
expected baseline. The updated index hash matched, `/healthz` returned OK,
and computed live heading contrast is 10.69:1 in Midnight navy and was
verified in both full-page and pop-up chat for Midnight navy and Warm graphite.

---

# News filter alignment frontend release

Status: Validated
Approval: User approved pushing the previewed fix live and explicitly approved
replacing the frontend index on 24 November 2026.
Target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

## Scope and release plan

Release only the News filter and briefing button alignment on top of the last
deployed frontend. Leave backend, settings, data and prior static assets
unchanged. Upload fingerprinted assets before replacing the index with static
OneDeploy, with cleaning and restart disabled; retain the old index for rollback.

## Validation

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Role Assignment Verification

Static review: API and Functions roles remain unchanged; Bicep assigns
resource-scoped Key Vault, storage, OpenAI and scheduler roles. This release
deploys no infrastructure or role assignments.

## Section 7: Validation Proof

24 November 2026: isolated live-based candidate passed `npm test` (65/65) and
`npm run build -- --outDir <release>\output`, including TypeScript checking.
Only `src\news.css` differs from the last deployed frontend. Browser checks
confirmed alignment at desktop and tablet widths, mobile wrapping and no
horizontal overflow using a local fixture.

The Azure CLI validation helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if against an isolated copy of
the preceding validation template. What-if reported 14 creates, 71 modifications
and 84 deletes; no infrastructure deployment is authorised or planned.
`az policy state list` returned ten Exempt states and no NonCompliant states.
The App Service runs `DOTNETCORE|8.0`, not Node.js; Node 26.13.0 was used only
to build the static frontend, whose package requires `>=24`.

Candidate SHA-256: index
`223A964205C8B03208D5C1A72E6413136D1AB567E6C344EDF6D241C620502E14`;
JavaScript `4BEB386D71685BCB83301A8CAE533238F64DD9F9C34736BF44FDA8F2137A66A2`;
CSS `E180A713C46DC0A76FCDD2E9E9A4E1D067C4BA2AB6C10C31477D25C42248A307`.

## Deployment verification

24 November 2026: deployed CSS, JavaScript and index in that order using
static OneDeploy with cleaning and restart disabled. Deployment IDs
`aa54d5d6-b0d5-405c-8e0d-1912b50d0756`,
`2bc9adff-c52d-43cc-9bf0-0715127e8895` and
`c01c444c-a212-4d23-83e0-e5f2417010cb` completed with status 4.
The live index and assets matched candidate hashes, `/healthz` returned 200,
and the previous JavaScript and stylesheets remained available.
The previous index is retained at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\news-inline-live-release\previous-index-live.html`.
No infrastructure, backend or role assignments changed; alignment was checked
against a local fixture before deployment.

---

# Historical Fabric chat and external research integration - 16 November 2026

Status: Deployed; feature acceptance blocked
Mode: MODIFY
Recipe: AZCLI (existing deployment, no reinitialisation or replacement infrastructure)

This is the historical 16 November record; the later 17 November chat recovery
supersedes its blocked status.

## Approved scope and target

The owner selected "Configure and deploy both to dev; allow F2 running costs"
and separately confirmed this exact target and plan. Implement real read-only
Fabric chat and official-regulator research, deploy to existing dev, and remove
each presentation capability warning only after its authenticated acceptance.
Preserve all existing cases, approvals, receipts and simulation boundaries.

- Subscription: `837e8181-490b-4b26-88de-1e3a895924e0`
- Directory: `b1687307-eff6-4c06-98a5-b11dd5b1c503`
- Resource group: `rg-supplyguard-dev-def4`
- Region: Sweden Central
- Web app: `app-supplyguard-dev-def4`
- Fabric workspace: `20eee20c-3de0-4ff4-9e49-fa97788979cf`
- Lakehouse: `f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2`
- Existing paid F2: `fabsgdevdef4`; running costs explicitly approved
- Azure CLI profile: sibling `.azure-capstone-auth`; do not change global login

## Implementation and acceptance

- [x] Inspect code and actual Azure/Fabric state: no agent item; F2 Inactive.
- [x] Verify official management SDK, MCP runtime and delegated permission IDs.
- [x] Implement bounded authenticated MCP chat with the caller's delegated
      DataAgent.Read.All and DataAgent.Execute.All; no elevated/Replay fallback.
- [x] Implement real MHRA/GOV.UK search with source links, dates, relevance
      warnings, cancellation and explicit errors; no case-evidence writes.
- [x] Add source/query/validation tests, management helper and configuration docs.
- [x] API build, frontend build and 24 existing frontend tests pass.
      All 23 focused Core tests pass. Isolated HTTP chat regression and real
      GOV.UK query pass; case/approval JSON unchanged.
- [x] Validate configuration, deployment recovery, authentication and costs.
- [x] Resume existing F2; create/configure/publish one data agent; add only the
      two delegated query permissions while preserving existing permissions;
      deploy existing API/frontend, preserving App_Data and disabled basic SCM.
- [ ] Verify real authenticated chat/research and unchanged case/approval state.
- [ ] Correct presentation capability labels only for accepted features.

No new ARM resources, SKU/model deployments, paid search service, quotas or
recurring schedules. Existing infrastructure and Functions remain unchanged.
One new Fabric agent brings the observed four-item workspace to five items.
Fabric manages its agent model; the official C# MCP client queries it, and
Microsoft.Identity.Web keeps delegated tokens server-side. The management
SDK and Azure CLI credentials are operator tooling, never runtime credentials.
Research shows publisher descriptions, not generative summaries/general news.

Tenant feature settings are unknown (administrative read returned 403), and
interactive sign-in/consent and actual current baseline freshness remain live
acceptance dependencies. Do not silently enable geographic/tenant-wide settings,
weaken freshness, or republish the analytical baseline. Any necessary baseline
publication or broader setting change requires the promised separate decision.
Keep a capability warning if blocked. Retain recovery archive/settings fingerprints
before deployment, use no-clean deployment and verify anonymous API denial.

Official references:
- https://learn.microsoft.com/en-us/fabric/data-science/fabric-data-agent-sdk
- https://learn.microsoft.com/en-us/fabric/data-science/data-agent-mcp-server
- https://learn.microsoft.com/en-us/entra/identity-platform/scenario-web-app-call-api-app-configuration
- https://learn.microsoft.com/en-us/azure/app-service/deploy-zip

## All validation checks pass

- [x] Core validation: Azure CLI present; isolated profile resolves the exact
      approved directory/subscription. API and UI compile; focused tests and
      real local HTTP regulator query pass.
- [x] ARM build/validate/what-if: not applicable to this code-only deployment.
      No Bicep or ARM resource declaration is changed or deployed; do not run
      the historical full-foundation template as if it represented this change.
- [x] Docker build: not applicable; existing .NET App Service ZIP deployment.
- [x] Azure Policy: effective assignments retrieved through Azure MCP with
      explicit directory/subscription. No region, SKU, network, authentication
      weakening, new ARM resource or policy exemption. Resource-creation deny
      was inspected and applies to classic resource types, not this deployment.
- [x] Static role verification: no new Azure role assignment. Existing managed
      identity retains verified private-serving access; new agent runtime uses
      delegated Read/Execute only. No app-only/Write/Reshare role is introduced.
- [x] Packaging excludes App_Data in the project; no-clean ZIP rollout preserves
      hosted state. Capture current site archive and changed-setting baselines
      before execution; retain rollback package. Basic SCM publishing stays off.

## 7. Validation Proof

23 focused Core tests; 24 frontend tests; Release API build
with zero warnings/errors; frontend TypeScript/Vite build; full isolated Replay
HTTP contract; real Amoxicillin query returned 12 official MHRA matches with
dated links. Case JSON compared unchanged. Python helper compiles.
These are preparation checks, not authenticated hosted feature acceptance.
The existing site recovery archive is `.artifacts\before-chat-20261116.zip`,
98 entries, SHA-256 `924EB352BF0FAB4F9585D5615C6282B2750E0507139F85F13638FE740D32DE7A`.
Fabric consent is incremental through `/auth/login?fabric=true`; ordinary
application sign-in does not require the optional Fabric scopes.
Final package `.artifacts\api-chat-20261116.zip` SHA-256:
`311FE7449224546C575B3EAF4974B0E1F40DADC60115127541D42432AA604FB4`.
The owned smoke-test child initially held the DLL after shell termination;
its exact PID/listener/command were verified and it was stopped. Final publish
then succeeded. No unrelated process was stopped.

## Deployment outcome - 16 November 2026, 18:16 UTC

The final API/frontend package was deployed with cleaning disabled through Entra
OneDeploy `2261393d-6781-4e53-b59b-9c2e2022cb39`. The final JS bundle matches;
public health is 200 and anonymous workspace/chat/research requests are 401.
The existing app roles remain resource-scoped and SCM basic publishing remains false.
No Functions/infrastructure, case, approval, receipt or baseline publication action
was requested. Signed-in case fingerprints could not be collected.

One agent `bf7a9c84-6bf5-4be1-a966-fc0ecfb37bf5` was created and published.
Its source selection contains exactly the eight approved baseline tables, configured
from actual read-only SQL column metadata using the supported definition API.
SQL independently exposes all expected tables, but agent discovery still marks
the selected schema/tables NotAvailable. Do not equate selected metadata with
working source discovery. The helper now refuses unavailable selected tables.

Actual MCP initialise/tool discovery succeeds and exposes one `userQuestion` tool.
Its real release-pinned query returned is_error=true:
"No tables are selected. Select at least one table, view, or function in a data
source and try again." The underlying discovery fault is not established.
No fabricated answer, Replay fallback, tenant/geographic-setting change or new
Lakehouse migration was used to disguise this failure.

Live chat is explicitly disabled (`Chat__Enabled=false`) until this is fixed.
The agent ID and only delegated Read/Execute registration permissions are retained;
no tenant-wide consent grant or new Azure role was added. Research is deployed
and tested against the real publisher locally, but authenticated hosted acceptance
and current serving-release freshness remain unverified. Both presentation warnings
remain. The original browser login page became unresponsive; a fresh app browser
is open at `supplyguard-acceptance` and remains unsigned-in.

After confirming no active notebook jobs, the owned F2 was suspended and independently
confirmed Paused at 18:16 UTC. A transient CLI connection error occurred during a
status read; subsequent polling confirmed the paused state. No background jobs or
local smoke-test process remain. Remaining work is blocked, not complete.
The Chat setting restart temporarily produced HTTP 503/timeouts. A bounded
warm-up check subsequently confirmed public health HTTP 200 at 18:21:20 UTC;
no rollback, extra restart or authentication/network relaxation was needed.
Both original/classic presentation SHA-256 values still match their preserved
baselines. The final publisher guard was exercised with available/unavailable
table metadata and rejects unavailable selections explicitly.

---

# Chat window persistence frontend release

Status: Validated
Approval: User approved pushing this fix live and explicitly approved replacing
the frontend index on 24 November 2026.
Target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

## Scope and release plan

Release only the chat-window persistence fix on top of the last deployed
frontend. Leave backend, settings, data and prior static assets unchanged.
Upload fingerprinted assets before replacing the index with static OneDeploy,
with cleaning and restart disabled; retain the old index for rollback.

## Validation

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Role Assignment Verification

Static review: API and Functions roles remain unchanged; Bicep assigns
resource-scoped Key Vault, storage, OpenAI and scheduler roles. This release
deploys no infrastructure or role assignments.

## Section 7: Validation Proof

24 November 2026: isolated live-based candidate passed `npm test` (65/65) and
`npm run build -- --outDir <release>\output`, including TypeScript checking.
Only `src\SupplyChat.tsx` and `src\SupplyResearch.tsx` differ from the last
deployed frontend. Browser checks with synthetic data covered empty and unsent
drafts, pending and completed questions, reset and in-flight research.

The Azure CLI validation helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if against an isolated copy of
the preceding validation template. What-if reported 14 creates, 71 modifications
and 84 deletes; no infrastructure deployment is authorised or planned.
`az policy state list` returned ten Exempt states and no NonCompliant states.
The App Service runs `DOTNETCORE|8.0`, not Node.js; Node 26.13.0 was used only
to build the static frontend, whose package requires `>=24`.

Candidate SHA-256: index
`B365F439CDAFD8DDE5319060A94F5D0AA3835508677C6D7985E25A92DF6701AE`;
JavaScript `4BEB386D71685BCB83301A8CAE533238F64DD9F9C34736BF44FDA8F2137A66A2`;
CSS `731025EFAAB35C95DF379847B12157522AC25329A54E7DF2AD01D94702C1C831`.

## Deployment verification

24 November 2026: deployed JavaScript then index with static OneDeploy,
cleaning and restart disabled. Deployment IDs
`2c4ef715-49fd-464c-a420-3fd665eac781` and
`232c5c0f-7e62-470f-89f7-627673fa7960` completed with status 4.
The live index and assets matched candidate hashes, `/healthz` returned 200,
and the previous JavaScript and shared stylesheets remained available.
The previous index is retained at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\chat-window-live-release\previous-index-live.html`.
No infrastructure, backend or role assignments changed; chat interactions
were checked against synthetic data before deployment.

---

# Draft copy controls frontend release

Status: Validated
Approval: User approved pushing the copy controls live and explicitly approved
replacing the live frontend index on 24 November 2026.
Target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

## Scope and release plan

Release only the English and Norsk draft copy buttons and their styling on top
of the last deployed frontend. Preserve the backend, settings, data, and old
assets. Upload fingerprinted assets before replacing the index with static
OneDeploy, cleaning and restart disabled; retain the old index for rollback.

## Validation

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Role Assignment Verification

Static review: API and Functions roles remain unchanged; the reviewed Bicep
assigns resource-scoped Key Vault, storage, OpenAI and scheduler roles. This
release deploys no infrastructure, role assignments or backend code.

## Section 7: Validation Proof

24 November 2026: the isolated live-based candidate passed `npm test` (65/65)
and `npm run build -- --outDir <release>\output` including TypeScript checking.
Only `src\App.tsx` and `src\styles.css` differ from the last deployed source.
The copy buttons and clipboard-error path were exercised against a synthetic
case; no production case was modified.

The Azure CLI validation helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if using an isolated copy of the
previous validation template. What-if reported 14 creates, 71 modifications
and 84 deletes; no infrastructure deployment is authorised or planned.
`az policy state list` returned ten Exempt states and no NonCompliant states.
The App Service runs `DOTNETCORE|8.0`, not Node.js; Node 26.13.0 was used only
to build the static frontend, whose package requires `>=24`.

Candidate SHA-256: index
`758C1444D4BA4DB86D980A1183C387C54A4FD38DC9FD2B3C2F519FC289EFB58F`;
JavaScript `3EC3FCCCBE4C373A6CEBB4D71A334FA811164F21C35B50D677F7677103717CF9`;
CSS `731025EFAAB35C95DF379847B12157522AC25329A54E7DF2AD01D94702C1C831`.
The shared case-panel stylesheet hash is
`5D30178DA07CF1F1BCC85788363597435D5372E9B3264A5B705A6D6F422BCE92`.

## Deployment verification

24 November 2026: deployed the JavaScript, CSS and index in that order using
static OneDeploy with cleaning and restart disabled. Deployment IDs
`23f252d5-c03b-45c4-b19c-ee5315f1c27c`,
`f1bfac7e-654e-491f-908b-2b2161dd6909` and
`7914c006-a08d-4a69-8403-167910a9f4ac` completed with status 4.
The public index and assets matched the candidate hashes, `/healthz` returned
200, and all assets referenced by the previous index remained available.
The previous index is retained at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\draft-copy-live-release\previous-index-live.html`.
No infrastructure, backend or role assignments were changed. Clipboard
interaction was verified with synthetic data before deployment, not on a
production case.

---

# Scenario results chart tracking and medicine shortfall colours

Status: Validated
Approval: User approved deploying the reviewed chart interaction and medicine
shortfall colours on 24 November 2026.
Target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

## Scope and release plan

Extend the previously deployed scenario-results frontend with pointer/touch and
keyboard day tracking on the stock trajectory chart, and colour-coded medicine
impact rows based on the earliest baseline or scenario shortfall: red on days
0–7, yellow on days 8–29, and green from day 30 onward. Preserve all backend,
settings, data and prior static assets. Build and upload only the frontend
bundle; publish fingerprinted assets before the index using static OneDeploy,
with cleaning and restart disabled.

## Validation

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Role Assignment Verification

Verified: this static frontend release makes no infrastructure, identity or
role-assignment changes. The previously provisioned API and Functions roles
remain unchanged.

## Section 7: Validation Proof

24 November 2026: the isolated live-based frontend candidate passed `npm test`
(65/65) and `npm run build -- --outDir <release>\output`, including TypeScript
checking. The candidate uses the previous deployed UI source plus only
`ScenarioPlanningPage.tsx`, `scenario-planning.css` and
`scenario-shortfall.ts`; the focused test adds coverage for threshold
boundaries, already-empty stock, baseline/scenario precedence and a forecast
shorter than 29 days. No unrelated dirty-worktree source is included.

The Azure CLI validation helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if using the existing isolated
validation template. The what-if reported 14 creates, 71 modifications and
84 deletes; no infrastructure deployment is part of this release. The target
App Service has ten Exempt policy states and no NonCompliant states. The app
runtime is `DOTNETCORE|8.0`. Build-time Node.js is 26.13.0; the frontend
`package.json` requires `>=24`. No Node.js runtime upgrade is involved.

Candidate SHA-256: index
`61D7992F157A1F55867CD9FA9DF4E9A8A56BCE91FB061440C3F9A4DEC19DE3A2`;
JavaScript `89D8E6EB03569C99E267512ED70FD03657A2C8CA3743FDDA210E49941F570065`;
CSS `8864890BEAB7C415B71B33310B1631ACD9735D908D6E66338B0C5B4E2DEBBB6A`.
The shared case-panel stylesheet hash is
`5D30178DA07CF1F1BCC85788363597435D5372E9B3264A5B705A6D6F422BCE92`.

## Deployment and verification

Deployed 24 November 2026 using Entra-authenticated static OneDeploy with
`--clean false --restart false`. JavaScript
`index-NIVHFO3R.js` (`e80ac058-b450-4197-a7de-0626a546b706`) and CSS
`index-DmN1fyW_.css` (`3ed5c868-1c7c-4e2a-9d9a-d4a55a5a8f2b`) were uploaded
before the index. The index was switched last
(`e9979dee-0fed-4579-8ade-ac5a5d697552`). All three App Service deployment
records report status 4, and public SHA-256 hashes match the candidate:
JavaScript `89D8E6EB03569C99E267512ED70FD03657A2C8CA3743FDDA210E49941F570065`,
CSS `8864890BEAB7C415B71B33310B1631ACD9735D908D6E66338B0C5B4E2DEBBB6A`,
and index
`61D7992F157A1F55867CD9FA9DF4E9A8A56BCE91FB061440C3F9A4DEC19DE3A2`.
The shared case-panel stylesheet was retained unchanged. `/healthz` returned
200 and the App Service is Running.

The exact pre-switch live index was retained at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\scenario-shortfall-live-release\previous-index-live.html`.
The live browser loaded the application but has no authenticated account
context; no live scenario was opened or modified. The chart and shortfall
behaviour were validated in the isolated build and synthetic preview.

---

# AI Agents and scenario results frontend release

Status: Validated
Approval: User approved pushing the reviewed UI changes live and confirmed the
existing subscription on 24 November 2026.
Target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

## Scope and release plan

Build from the deployed chat pop-up frontend baseline with only the reviewed AI
Agents layout, readability and colour changes and scenario result navigation,
full-screen results and banner removal. Retain the existing backend, settings,
data, prior index and fingerprinted assets. Upload new assets before the index
with static OneDeploy, cleaning and restart disabled.

## Validation

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Role Assignment Verification

Verified: this static-only release changes no identities or role assignments.
The existing infrastructure assigns the API identity resource-scoped Key Vault
Secrets User, Storage Blob Data Contributor and OpenAI User roles, and the
Functions identity its respective Key Vault, storage, OpenAI and scheduler roles.

## Section 7: Validation Proof

24 November 2026: the isolated live-based candidate passed `npm test` (62/62)
and `npm run build -- --outDir <release>\output`, including TypeScript checking.
Only `App.tsx`, `agent-demo.css`, `ScenarioPlanningPage.tsx`,
`scenario-planning.css` and `workspace-navigation.ts` differ from the live
frontend source. Unrelated worktree changes are excluded.

The Azure CLI validation helper passed CLI, authentication, Bicep compilation,
subscription validation and preview-only what-if using the previous isolated
validation template. The what-if reported 14 create, 71 modify and 84 delete
lines; no infrastructure is being deployed. The target App Service has ten
Exempt policy states and no NonCompliant states. Its runtime is
`DOTNETCORE|8.0`; Node.js 26.13.0 satisfies the frontend's `>=24` build
requirement and is not the application runtime.

Candidate SHA-256: index
`2411B6AAED48ABA31B36E4C3CF70CBDB90BFF16D4A18B63ADFC66CF5AE6DB151`;
JavaScript `C57DF2B4031E6A2788F740B838C1D25F5ED7031361B6591E558C91AD1B49BEA9`;
CSS `51C8C6F14D9ADB2997554EBFE2BB640FA5F6565537940EA6CAFE8AAC2BDE2A46`.
The shared case-panel stylesheet remains unchanged.

## Deployment and verification

24 November 2026: the first JavaScript upload received HTTP 403 under the
different default Azure CLI context. Retrying with the previously confirmed
isolated deployment context succeeded; no access restrictions were changed.
Static OneDeploy uploaded JavaScript (`ad41325d-be2c-453c-83d6-15e5892b9c64`)
and CSS (`5e504224-dbea-4ab2-b266-5bc5242f5ae5`), verified both public
hashes and the unchanged live index, then switched the index
(`1076b120-0242-46fa-8c7b-cf659811b0bf`). All three deployments reported
success. Public hashes match the candidate; prior assets and the saved index at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\agents-scenario-live-release\previous-index.html`
remain available for rollback. `/healthz` returned 200.

The authenticated live app opened an existing completed scenario in the
full-window result view with chart and table, and the AI Agents demonstration
form appeared below the recorded investigation at full content width. No new
simulation or paid-compute action was run.

Live role verification using `az role assignment list --assignee-object-id
<principal-id> --all` confirmed the existing API Key Vault, lake, evidence,
OpenAI and Fabric capacity roles and the Functions Key Vault, workflow storage
and OpenAI roles. No identity or role assignment was changed.

---

# News paraphrase fix release

Status: Validated
Approval: User approved live deployment after validation on 24 November 2026.
Target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
recipe.type: azcli

## Scope

Release only the clarified Azure OpenAI instruction in
`SupplyGuard.Core.SupplyNewsService` that keeps the paraphrase below the existing
200-character verbatim-source limit. Preserve the validator, citation checks,
News/AppID settings, identities, roles, data and frontend. Build from the isolated
live-based source candidate, not the dirty worktree. Retain the current API package
for rollback; do not change infrastructure or unrelated app settings.

## All validation checks pass

- [x] 1. Core Validation (CLI, authentication, Bicep compilation, ARM validation and what-if): passed using the existing isolated validation template. What-if was preview-only; no infrastructure was deployed.
- [x] 2. Docker Build: not applicable; this is a .NET App Service release.
- [x] 3. Azure Policy Validation: ten Exempt states; no NonCompliant states.
- [x] Runtime check: target App Service runs `DOTNETCORE|8.0`; Node.js 26.13.0 is build-only for the frontend, whose `package.json` requires `>=24`.
- [x] Build verification: isolated live-based API publish succeeded with the session-local .NET SDK; focused `SupplyNewsTests` passed 14/14.
- [x] Static role verification: application-only Core assembly patch; no infrastructure, identity or role assignment changes.

## Role Assignment Verification

- Status: Verified; no RBAC changes are included in this release.
- Identities checked: none changed; the existing API identity is preserved.
- Roles confirmed: no role assignments are added, removed or modified.
- Issues: none.

## Section 7: Validation Proof

24 November 2026: `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj --no-restore --filter FullyQualifiedName~SupplyNewsTests` passed (14/14). The isolated live-based API candidate published successfully with the session-local .NET SDK using `dotnet publish` in Release configuration and `--no-restore`. The changed Core assembly SHA-256 is `32E7A8C312B8D33E3D5BFD3A1733F52EBABBF3BF1AF4A837F341F73ED24D6702`; the retained pre-change Core assembly hash is `4D48C26A8ED2C50BD9F1EEBE3AC7022ECAC1D03A1FFADBC14DBC0424C4DA5C41`.

The deployment patch ZIP contains only `SupplyGuard.Core.dll` and its matching PDB; it does not include the API host or frontend. Patch ZIP SHA-256: `D391410461B97E588543DF4AE9A22563FD74307BF6E98260B7582638995E8F9F`. Rollback ZIP SHA-256: `80AD6D0C3A870E84297913748CF7E357AC08C1116CFA9EB874271C709B6F08C1`. The retained full API package SHA-256 is `363DB8960CF038614B18EA2C84F78BFB826B8850F8F2851EF53E14767128D895`; it remains untouched.

Temporary App Service filesystem application logging was restored to `Off` and verified with `az webapp log show`. Deployment `91228f17-931f-4c04-b1c7-cabf32cf843b` was applied by OneDeploy; its deployment log reports “Deployment successful”. The `az webapp deploy` client nevertheless exited 1 after its 610-second startup wait, reporting that a worker failed to start. Startup diagnostics recorded a SQL connection reset during one attempt, followed by a later successful container start. The App Service is now Started and `/healthz` returns HTTP 200.

## Post-deployment verification

- [x] Confirm `/healthz` returns HTTP 200 after the later successful container start.
- [x] Authenticated live UI verification: the Overview's automatic briefing request initially returned HTTP 503; the app's built-in automatic retry returned HTTP 200 and rendered a cited briefing with seven reports. The validator and citation checks remain unchanged. No manual duplicate request was made.

---

# Ask SupplyGuard pop-up release

Status: Validated
Approval: User approved publishing the reviewed chat preview on
24 November 2026. Target remains `app-supplyguard-dev-def4` in
`rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`.
Deployment: Completed 24 November 2026 using static OneDeploy. JavaScript
`16be0fb0-24cc-426f-9bf0-67c10a1827f7`, CSS
`14ebdaf2-39b1-4026-a347-d422f6e07b35`, and index
`5b7515be-7024-4cd2-a0d1-6d12f6bdb272`.
recipe.type: azcli

## Scope and release plan

Publish only the reviewed chat pop-up positioning, full-page-to-pop-up
transition and removal of the identified chat labels and information strips.
Preserve conversation state, access to the full-page chat, safety warnings,
and the existing live backend-provided suggestions. Build from the deployed
frontend baseline, using the two reviewed chat source files only. Upload
fingerprinted static assets before the index with cleaning and restart
disabled; retain prior assets and index for rollback. No backend,
infrastructure, settings or data changes.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

24 November 2026: the isolated live-based candidate passed `npm test`
(61 tests), `npm run build -- --outDir <release>\chat-popup-output` including
TypeScript checking, and `chat-popup-check.cjs` browser checks for transitions,
drafts, in-flight requests, draggable positioning, responsive layouts and
blocked states. Only `SupplyChat.tsx` and `supply-chat.css` differ from the
previous release source.

The Azure CLI `validate-deployment.ps1` helper passed CLI, authentication,
Bicep compilation, validation and what-if against the existing validation
template in Sweden Central. The what-if reported 14 create, 71 modify and 84
delete lines; this is informational only and no infrastructure is deployed.
Azure Policy returned ten Exempt states and no NonCompliant states for the
target app. The App Service runtime is `DOTNETCORE|8.0`; Node.js 26.13.0 is
used only to build the static frontend.

Candidate SHA-256: index
`A9CAEE20E6CD4CE2554BEF16DEB4A04E91CF8077AA32A11C103D8CF05EA1E854`;
JavaScript `B0B3EC5E3F0164D4AD8AFB6D884ACA59AC2054BC66C37FA35272CA334886582E`;
CSS `C659E0348171291B4518950D1D904D57447A322E2900652E582E9F63C9AC1493`.
The shared case-panel stylesheet matches the previous release.

The public index and both new assets matched these hashes; the prior index and
assets were retained for rollback. `/healthz` returned 200. In the
authenticated app, navigating away from full-page chat opened the pop-up
beside the left navigation, preserved a temporary draft and omitted the
specified labels. The test draft was cleared; no question was submitted.

## Role Assignment Verification

No identity or permission changes are included. The existing template assigns
the API and Functions identities resource-scoped Key Vault, storage and
OpenAI data roles; the Functions identity also has a task-hub role. The live
API identity retains Key Vault Secrets User, Storage Blob Data Contributor
and Cognitive Services OpenAI User at the corresponding resource scopes.

---

# Ask SupplyGuard full-page chat release

Status: Validated
Approval: User approved deploying the reviewed full-page chat preview on
24 November 2026 and confirmed subscription
`837e8181-490b-4b26-88de-1e3a895924e0`.
Deployment: Completed 24 November 2026 using static OneDeploy. JavaScript
`679a08e6-1b1d-4a02-bd88-03601f001709`, CSS
`867a5853-75be-4d22-a4a0-ece230205d5a`, and index
`e4454f6a-c55b-4689-9547-080b1eef587d`.
recipe.type: azcli

## Scope and release plan

Add a full-page Ask SupplyGuard chat entry under Tools at `/ask`, preserving the
floating chat and current Medicine outlook release. Build from the currently
deployed frontend. Deploy fingerprinted assets before switching the index using
static OneDeploy with cleaning and restart disabled; retain existing assets for
rollback. No backend, infrastructure, settings, or data changes.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

24 November 2026: the isolated candidate passed `npm test` (61 tests),
`npm run build -- --outDir <release>\ask-chat-output-2`, and TypeScript
checking. The Playwright `full-page-chat-check.cjs` verified Tools navigation,
direct `/ask` context, full-width layout, conversation continuity, floating
chat, research and read-only blocking, and no horizontal overflow at desktop,
tablet and mobile widths.

`validate-deployment.ps1 -Scope sub -Location swedencentral -Template
<non-expiring-cases-release>\validation-infra\main.bicep -Parameters
<non-expiring-cases-release>\validation-infra\main.parameters.json
-Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
authentication, compilation, validation and what-if. What-if reported 14
create, 71 modify and 84 delete lines; informational only, with no
infrastructure deployment. Policy states for the target App Service were
ten Exempt, none NonCompliant. The app runtime is `DOTNETCORE|8.0`;
Node.js 26.13.0 is build-only.

Candidate SHA-256: index
`DAB00C500D6F9F6FD4AED08015A7128FBF8CBA31DA859E84938B49D47CF3ABF8`;
JavaScript `ED23B299B4AA4731A6503C26994667673012E50F3C64E68E83EE7CA22417EE17`;
CSS `D03EC2C87E9F4628D2FE5AFE89CDE558E1B6C16AD1001379DBD3B95447C291E3`.
The shared case-panel stylesheet is unchanged and matches the live hash.

## Role Assignment Verification

No identity or permission changes. The live API managed identity retains
resource-scoped Key Vault, Storage Blob Data and Cognitive Services OpenAI
roles. Bicep role assignments were reviewed; no infrastructure is deployed.
Live verification confirmed the API identity retains Key Vault Secrets User,
Storage Blob Data Contributor, and Cognitive Services OpenAI User roles at
their resource scopes.

The deployed index and fingerprinted assets returned HTTP 200 and matched the
candidate hashes. Previous Medicine outlook assets remain available for
rollback; `/healthz` returned 200. The authenticated `/ask?medicine=MED-1042`
page rendered Ask SupplyGuard with the selected medicine context, Tools
navigation and the full-page composer. Medicine outlook remains intact.

---

# Medicine outlook release

Status: Validated
Approval: User approved publishing the reviewed Medicine outlook preview on
24 November 2026 and confirmed subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
Deployment: Completed 24 November 2026 using static OneDeploy.
recipe.type: azcli

## Scope and release plan

Publish only the reviewed full-width Medicine outlook, clearer axes and chart
inspector, and removal of the watchlist and chart legend. Build from the
currently deployed Overview baseline, retaining all other live functionality.
Deploy fingerprinted assets before the index using static OneDeploy without
cleaning or restarting; preserve prior assets for rollback. No backend,
infrastructure, settings or data changes are included.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

24 November 2026: the isolated candidate passed `npm test` (61 tests) and
`npm run build -- --outDir <release>\medicine-outlook-output`, including
TypeScript checking. Browser fixture `outlook-axis-check.cjs` verified both
charts, axis labels, controls, and responsive layouts at 1440, 768 and 375 px.

`validate-deployment.ps1 -Scope sub -Location swedencentral -Template
<non-expiring-cases-release>\validation-infra\main.bicep -Parameters
<non-expiring-cases-release>\validation-infra\main.parameters.json
-Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
authentication, compilation, validation and what-if. What-if reported 14
create, 71 modify and 84 delete lines; informational only, with no
infrastructure deployment. Policy states for the target App Service were
ten Exempt, none NonCompliant. The app runtime is `DOTNETCORE|8.0`;
Node.js 26.13.0 is build-only.

Candidate SHA-256: index
`C1E13EB8ADBEF2993E92D9D8565CD08CD75B07C38E32FB041F856D9904DDFD91`;
JavaScript `83D7C93D39BE5B4A19580D38CC07E403547A514277600C163C68E9FA731C2299`;
CSS `D5E27F7D95FD362DD2133A1539229D8C1DA4380A2AC40DDDC255F8D53995AC7A`.
The shared case-panel stylesheet matches the currently deployed hash.

## Role Assignment Verification

The static frontend introduces no identity or permission changes. The
validation template's resource-scoped API and Functions assignments for Key
Vault, storage and Foundry were reviewed; no infrastructure is being deployed.
Live verification confirmed the API identity retains Key Vault Secrets User,
Storage Blob Data Contributor and Cognitive Services OpenAI User roles.

Live verification: index and assets returned HTTP 200 and matched the candidate
hashes; previous assets remain accessible for rollback and `/healthz` returned
200. The authenticated Medicine outlook displayed the full-width chart with
labelled axes and without the watchlist or chart legend.

---

# Overview metric charts release

Status: Validated
Approval: User approved updating the live app and confirmed subscription on
24 November 2026.
Deployment: Completed 24 November 2026 using static OneDeploy. JavaScript
`97e1640f-0026-47f8-87a9-5e0d994e9b4b`, CSS
`508253bb-c09a-4b23-b102-eacbc5885256`, and index
`2e38370f-71eb-46fb-bd94-26ae967eeffd`.
recipe.type: azcli

## Scope and release plan

Publish only the reviewed Overview chart changes to `app-supplyguard-dev-def4`
in `rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`. The shortage and human-review
lines are illustrative, not historical; the risk line uses cumulative
first projected shortfalls. The user requested no visible example captions.
The forecast axis reads “Weeks”. No backend, infrastructure, settings, or data
changes are included.

Build an isolated candidate based on the currently deployed frontend; verify
tests, asset hashes, responsive layout and current live index. Upload
fingerprinted assets before switching the index using static OneDeploy without
cleaning or restarting, retaining previous assets for rollback.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

24 November 2026: isolated candidate `npm test` passed 61 tests and
`npm run build -- --outDir <release>\graphs-output` passed. A Playwright
fixture verified chart containment and no horizontal overflow at desktop,
tablet and mobile widths; the axis labels were visually checked.

`validate-deployment.ps1 -Scope sub -Location swedencentral -Template
<non-expiring-cases-release>\validation-infra\main.bicep -Parameters
<non-expiring-cases-release>\validation-infra\main.parameters.json
-Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
authentication, compilation, validation and what-if. What-if reported 14
create, 71 modify and 84 delete lines; informational only, with no
infrastructure deployment. Azure Policy returned ten Exempt states and no
NonCompliant states for the target App Service. The app runtime is
`DOTNETCORE|8.0`; Node.js 26.13.0 is build-only.

Candidate SHA-256: index
`A6CE4077E97E0F539702A450B5ECB662F40FF33FBECA2B0171A08A0FEF8E4B7D`;
JavaScript `8E38C624370551063E5D17CCC335962C43BF4BB2146D3FEE2E45D4889A3460E9`;
CSS `36AAB0C76255A094FE41A7BE6F8037E0713F56F5D819FF590EDDBF8B985B02E9`.
The shared case-panel CSS is unchanged and its live hash matches.

## Role Assignment Verification

The static frontend introduces no identity or permission changes. Existing
infrastructure defines resource-scoped Key Vault, storage and Foundry roles
for the API and Functions identities; no infrastructure is being deployed.
Live verification confirmed the API identity retains Key Vault Secrets User,
Storage Blob Data Contributor and Cognitive Services OpenAI User roles.

Live verification: index and assets returned HTTP 200 and matched the candidate
hashes; `/healthz` returned 200. The authenticated Overview rendered three
charts, with all horizontal axes labelled “Weeks”.

---

# Overview card alignment release

Status: Validated
Approval: User approved deploying the grid-alignment change to the live app on 24 November 2026.
Deployment: Completed 24 November 2026 using static OneDeploy. JavaScript
`f8f89057-3666-45f9-ba88-5509c4b1c3ce`, CSS
`0b27cffc-e1c4-4ef3-8a63-f973abd50b24`, and index
`9f04a3ff-3473-491a-902a-5eb7e3b9ce21`.
recipe.type: azcli

## Scope and release plan

Publish only the Overview grid alignment to `app-supplyguard-dev-def4` in
`rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`. Reuse the validated, currently deployed
frontend baseline; no backend, infrastructure, settings, or data changes.
Align the three-column lower content grid with the three metric cards, while
retaining the responsive single-column layout below 900px. Deploy the isolated
fingerprinted assets before `wwwroot/index.html` using static OneDeploy with
cleaning and restart disabled; retain existing assets for rollback.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

24 November 2026: isolated candidate `npm test` passed 59 tests and
`npm run build -- --outDir <release>\auto-grid-output` passed. A Playwright
fixture verified exact horizontal alignment between the third metric card and
the outlook panel, 16px row spacing, and equal widths for stacked panels at
tablet width; all metric cards remain aligned on mobile. No application data
was accessed by the fixture.

`validate-deployment.ps1 -Scope sub -Location swedencentral -Template
<non-expiring-cases-release>\validation-infra\main.bicep -Parameters
<non-expiring-cases-release>\validation-infra\main.parameters.json
-Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
authentication, compilation, validation and what-if. What-if reported 14
create, 71 modify and 84 delete lines; informational only, with no
infrastructure deployment. Azure Policy returned ten Exempt states and no
NonCompliant states for the App Service. This frontend-only change adds no
identity or role assignments.

Candidate SHA-256: index
`DEB53E84CF6226BDDDFD9ED7B0E4635A12B33C69F1BE8854EA886EA9BAFFDB55`;
JavaScript `CF4E550A45C4F0110344D7E055FFDC0941D0B5F4500CFA2655615E2EF25812C2`;
CSS `CAD794CC74479717A107FC9EF639CB9619D8B4E0B624B95F38BD6192EC97D53A`.

Live verification: index and assets returned HTTP 200 and matched these hashes;
`/healthz` returned 200. The authenticated Overview shows the lower-right
outlook panel aligned to the third metric column.

---

# Automatic news retrieval frontend release

Status: Validated
Approval: User approved deployment to the live app on 24 November 2026.
Deployment: Completed 24 November 2026. JavaScript OneDeploy
`cbd78eee-58fa-4865-9ef2-683c92f5c5bf`; index OneDeploy
`4407c64b-62b7-4302-a1bc-e6f1b04578e9`. The existing CSS already matched.
recipe.type: azcli

## Scope and release plan

Deploy only the automatic-news frontend change to `app-supplyguard-dev-def4`,
`rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`. Starting from the previous isolated
release, integrate the News page and API error changes only. Do not deploy the
backend, infrastructure, settings, cases, or unrelated worktree changes.

Retrieve the metered news briefing when opening Overview or News; reuse the
briefing across pages. Retry HTTP 429 or 503 at most twice, then show the
failure. Keep the existing manual refresh control and do not poll periodically.
Build and exercise an isolated candidate, upload fingerprinted assets before
switching the index using static OneDeploy without cleaning or restarting,
and retain rollback files. Verify candidate hashes and the live app.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

## Section 7: Validation Proof

24 November 2026: isolated candidate `npm test` passed 59 tests and `npm run
build -- --outDir <release>\auto-news-output` passed. A browser fixture
confirmed direct News auto-load, retry after HTTP 503, shared briefing reuse,
and a maximum of two retries. The App Service runs `DOTNETCORE|8.0`;
Node.js v26.13.0 is build-only.

`validate-deployment.ps1 -Scope sub -Location swedencentral -Template
<non-expiring-cases-release>\validation-infra\main.bicep -Parameters
<non-expiring-cases-release>\validation-infra\main.parameters.json
-Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
authentication, compilation, validation and what-if. What-if reported 14
create, 71 modify and 84 delete lines; it was informational only, and no
infrastructure deployment is authorised. Azure Policy returned ten Exempt
states and no NonCompliant states for the target App Service.

Candidate SHA-256: index
`0963218D707B908EE360BB5ECC680D5E8B31E92F060849B49E322BC788057F55`;
JavaScript `CF4E550A45C4F0110344D7E055FFDC0941D0B5F4500CFA2655615E2EF25812C2`;
CSS `D0531AF7966127CE20CA9D3E16CA9AE2EB769D9D35408012CC17FB500D899CEB`.

## Role Assignment Verification

Static review: existing API and Functions identities retain their resource-scoped
Key Vault, storage and Foundry assignments. This frontend-only release introduces
no identity or permission changes.

Live verification: the new index hash matched and `/healthz` returned 200.
Opening News directly issued a briefing request without a click. Its first
attempt returned 503; an automatic retry returned 200 and displayed seven
reports. Navigating to Overview reused that briefing without another request.
The existing API identity has its expected resource-scoped Key Vault Secrets
User, Storage Blob Data Contributor, and Cognitive Services OpenAI User roles.

---

# Rotating supply signals frontend release

Status: Validated
Approval: User explicitly approved deployment of the rotating supply signals on 24 November 2026.
Deployment: Completed 24 November 2026 using static OneDeploy; JavaScript `c81172f8-009e-43e8-8d08-cb8f839b659f`, CSS `b9c2ab2d-b0cd-4635-8df1-1482aeab6a6a`, and index `849ddeb0-1095-4eb7-86b9-32018eb16b42`.
recipe.type: azcli

## Intended scope

Publish only the rotating supply-signals panel to the existing
`app-supplyguard-dev-def4` App Service in `rg-supplyguard-dev-def4`,
Sweden Central, subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
Build from the last deployed frontend, integrating only the signal panel and
shared News briefing changes. Do not deploy unrelated worktree changes or
change backend packages, Functions, Fabric, case data, settings, permissions
or infrastructure.

On Overview, show one news signal in a card matching the News feed: source
thumbnail, topic, headline, cited summary, expandable relevance and original
source link. Automatically request a briefing when Overview is opened, reuse
that briefing on the News page, and cycle through its signals with manual
controls. Pause on hover/focus and for reduced-motion preferences. No example
signals are presented as live data.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

Build and test the isolated candidate against the last deployed frontend.
Verify that automatic retrieval is issued once, the signal rotates, controls
work, the News page reuses the same briefing, and mobile layout remains usable.
Deploy only fingerprinted frontend assets and index using static OneDeploy,
JavaScript and CSS before index, with cleaning/restart disabled and rollback
assets retained. Verify live hashes, `/healthz`, and the deployed panel.
Do not submit a live chat question or change a case.

Live verification: `/`, the fingerprinted JavaScript and CSS, and `/healthz`
returned HTTP 200; all three deployed file hashes matched the validated
candidate. The Overview loaded the Supply Signals panel, but its automatic
`/api/news/briefings` request returned HTTP 503 and reported that a current
cited news briefing could not be confirmed. No fallback feed was used. The UI
deployment is complete; live briefing retrieval remains unavailable and was
not changed by this release.

## Section 7: Validation Proof

Validated 24 November 2026 for subscription
`837e8181-490b-4b26-88de-1e3a895924e0`.

- `npm test` passed in the isolated candidate: 58 tests. `npm run build
  -- --outDir <supply-signals-live-release>\output` passed TypeScript and
  Vite production build. Node.js v26.13.0 is build-only; the running App
  Service is `DOTNETCORE|8.0`.
- A read-only Playwright browser fixture against the isolated candidate
  confirmed one automatic briefing request, signal rotation, previous/next
  controls, and reuse of the briefing on the News page without a second
  request. The fixture mocked all API calls; no live question or case change
  was made.
- `validate-deployment.ps1 -Scope sub -Location swedencentral -Template
  <non-expiring-cases-release>\validation-infra\main.bicep -Parameters
  <non-expiring-cases-release>\validation-infra\main.parameters.json
  -Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
  authentication, Bicep compilation, validation and what-if. The preview
  reported 14 create, 71 modify and 84 delete lines; it was informational
  only and no infrastructure deployment is authorised.
- Docker is not applicable; this is a static frontend update. Azure Policy
  state for the target App Service returned ten Exempt states and no
  NonCompliant state. The Azure Policy MCP request failed with a tenant
  mismatch; the equivalent read-only Azure CLI query succeeded.
- Candidate SHA-256: index
  `4D27673448F9538667D089209640D0B67907782D2B61AF380EAE221D02BBBB45`;
  JavaScript `AE9A9E2DE40A0374A2313C4229B160AF6D8E33D5D5028A730BD029A6617112F2`;
  CSS `D0531AF7966127CE20CA9D3E16CA9AE2EB769D9D35408012CC17FB500D899CEB`.

## Role Assignment Verification

- Status: Verified; this release changes no role assignments.
- Identities checked: Existing API and Functions service principals.
- Roles reviewed in `non-expiring-cases-release\validation-infra\modules\role-assignments.bicep` remain scoped to the existing Key Vault, storage accounts and Foundry account. No new identity or permission is required for this frontend-only release.
- Issues: None introduced by this release.

## Deployment and live verification

Pending.

## Previous release: Overview and chat cleanup

Status: Validated
Approval: User approved the scoped frontend update on 24 November 2026.
Deployment: Deployed and verified on 24 November 2026.

## Intended scope

Publish only the isolated overview and chat cleanup to the existing
`app-supplyguard-dev-def4` App Service in `rg-supplyguard-dev-def4`,
Sweden Central, subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
Use `recipe.type: azcli`. Do not deploy unrelated worktree changes or change
backend packages, Functions, Fabric, case data, settings, permissions or
infrastructure.

Remove the visible chat Move controls, retain pointer dragging and keyboard
arrow movement, remove the four pictured overview/header labels, and remove
the incomplete-forecasts metric card. Keep forecast checks and the remaining
metrics and navigation intact.

Upload fingerprinted JavaScript and CSS before the index using static
OneDeploy with cleaning and restart disabled. Retain the previous assets and
index for rollback. Recheck the live index immediately before switching.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

Verify the isolated frontend build and browser interaction, deployed asset
hashes and app health. Do not send a live question or change a case.

## Section 7: Validation Proof

Validated 24 November 2026 for subscription
`837e8181-490b-4b26-88de-1e3a895924e0`.

- `npm test` and `npm run build -- --outDir <release>\output` passed in the
  isolated frontend; 56 tests passed. A read-only Playwright fixture verified
  the requested removals, three-card responsive layout, mouse and touch
  dragging, keyboard movement, reopen and viewport bounds at desktop, tablet
  and mobile sizes.
- Rebuilding the prior release reproduced live index SHA-256
  `7045FF4E4AA3C107EF01F5314BE23792348FAD5B85972CC6F58B461AF560ECEC`,
  JavaScript `5C77D0B475FF45485D7B0AA00A30E59F245D538083DA12915960C83198352246`
  and CSS `FCEECA93F5B16709F9AF1771A5E450D89C088FEC373B8F05195637DF7A0ABD22`.
  The isolated candidate differs only in the requested overview and chat
  components, their related styling, and focused overview tests.
- `validate-deployment.ps1 -Scope sub -Location swedencentral -Template
  <non-expiring-cases-release>\validation-infra\main.bicep -Parameters
  <non-expiring-cases-release>\validation-infra\main.parameters.json
  -Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
  authentication, Bicep compilation, validation and what-if. The preview
  reported 14 create, 71 modify and 84 delete lines; it is informational only
  and no infrastructure deployment is authorised.
- Azure Policy reported ten Exempt states and no non-compliant state for the
  App Service. Inherited assignments were read, and the unchanged role
  assignment module was statically reviewed; no identity or role is changed.
- Node.js 26.13.0 is build-only; the existing App Service reports
  `DOTNETCORE|8.0`. Docker is not applicable.
- Candidate SHA-256: index
  `26F294A5159F8B42874020FD60261E290A5CA456DD66FF4FC8A84A1FD9A4273B`;
  JavaScript `9C3BB4F8F1887C8BACC876A60A03EF18CE56BBD1E80A7ADAA8D42EC970192E3E`;
  CSS `6FC358E8FC9DEBDB6FD4CCA76C41B0AF3B8CD4147B3215D69DF84AA8D150AB06`.

## Deployment and live verification

Static OneDeploy published JavaScript as
`c21f1a26-94be-41c9-be90-a108a66df5ca`, CSS as
`454a8229-8c93-4547-87e9-cb021ca43cf3`, and the index as
`c87140b8-cb2f-40a3-9178-38d9049df904`; all completed with status 4.
Cleaning and restart were disabled. The prior index and assets were backed
up; the live index was unchanged and both new assets matched their hashes
immediately before the switch.

After deployment, the live index, JavaScript, CSS and retained case-theme
stylesheet matched the expected SHA-256 hashes, and `/healthz` returned 200.
The deployed UI passed overview, mouse, touch, keyboard and responsive
checks using mocked API responses with writes blocked. No live chat question
was submitted. The App Service's existing OpenAI, Blob, Key Vault and Fabric
capacity role assignments remain present. No backend, settings,
infrastructure or case changes were made.

## Previous release record

# Draggable chat frontend release

Status: Validated
Approval: User approved the scoped frontend update on 24 November 2026.
Deployment: Deployed and verified on 24 November 2026.

## Intended scope

Publish only the isolated draggable chat frontend to the existing
`app-supplyguard-dev-def4` App Service in `rg-supplyguard-dev-def4`,
Sweden Central, subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
Use `recipe.type: azcli`. Do not deploy the dirty worktree or change backend
packages, Functions, Fabric, case data, settings, permissions or infrastructure.

Upload fingerprinted JavaScript and CSS before the index using static
OneDeploy with cleaning and restart disabled. Retain the previous assets and
index for rollback. Recheck the live index immediately before switching.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; static frontend)
  - [x] 3. Azure Policy Validation

Verify the isolated frontend build and browser interaction, deployed asset
hashes, app health and read-only chat availability. Do not send a live
question or change a case.

## Section 7: Validation Proof

Validated 24 November 2026 for subscription
`837e8181-490b-4b26-88de-1e3a895924e0`.

- `npm test` and `npm run build -- --outDir <release>\output` passed in the
  isolated frontend; 56 tests passed. A read-only Playwright fixture verified
  mouse and touch dragging, movement controls, reset, reopen and mobile bounds.
- Rebuilding the unmodified release baseline reproduced live index SHA-256
  `3D70F094885F0DD6E88A74434020130FBE2A6E422101ED21202915A48AFDF89D`,
  JavaScript `1872D05B79615E01A20FB38CBD5988400159D5B26AC048C4ED7F501B2E08849E`
  and CSS `21C8FAC662034390775E251712EC479A57E71242F60043294786CF1F76514C88`.
  The candidate differs only in the chat component, styling and position
  helper and its test.
- `validate-deployment.ps1 -Scope sub -Location swedencentral -Template
  <non-expiring-cases-release>\validation-infra\main.bicep -Parameters
  <non-expiring-cases-release>\validation-infra\main.parameters.json
  -Subscription 837e8181-490b-4b26-88de-1e3a895924e0` passed CLI,
  authentication, Bicep compilation, validation and what-if. The preview
  reported 14 create, 71 modify and 84 delete lines; it is informational only
  and no infrastructure deployment is authorised.
- `az policy state list --subscription <subscription> --resource <app-id>`
  returned ten Exempt states and no non-compliant state. The unchanged
  role-assignment module was statically reviewed; no role or identity change
  is part of this release.
- Node.js 26.13.0 is build-only; the existing App Service reports
  `DOTNETCORE|8.0`. Docker is not applicable.
- Candidate SHA-256: index
  `7045FF4E4AA3C107EF01F5314BE23792348FAD5B85972CC6F58B461AF560ECEC`;
  JavaScript `5C77D0B475FF45485D7B0AA00A30E59F245D538083DA12915960C83198352246`;
  CSS `FCEECA93F5B16709F9AF1771A5E450D89C088FEC373B8F05195637DF7A0ABD22`.

## Deployment and live verification

Static OneDeploy published JavaScript as
`3666b7c3-9c72-46c3-87ee-1fc61aac59f3`, CSS as
`3c6ee5ad-01ab-463e-b410-1674a644b81e`, and the index as
`fa32d00a-5d6a-4a08-9f78-dbe9c135a3ac`; all completed with status 4.
Cleaning and restart were disabled. The prior index and assets were backed
up; the live index was unchanged and both new assets matched their hashes
immediately before the switch.

After deployment, the live index, JavaScript, CSS and retained case-theme
stylesheet matched the expected SHA-256 hashes, and `/healthz` returned 200.
The deployed UI passed the mouse, touch, keyboard, reset, reopen and mobile
bounds checks using mocked API responses with writes blocked. The unauthenticated
`/api/chat` request returned 401, so authenticated chat availability was not
rechecked and no live question was submitted. The App Service's existing
OpenAI, Blob, Key Vault and Fabric capacity role assignments remain present.
No backend, settings, infrastructure or case changes were made.

## Previous release record

# Synthetic case handling and deduplication

Status: Validated
Approval: User approved the scoped release and duplicate retirement on 24 November 2026.

## Intended scope

Update the existing dev-labelled SupplyGuard application and Functions in
Sweden Central, subscription `837e8181-490b-4b26-88de-1e3a895924e0`,
resource group `rg-supplyguard-dev-def4`. Use `recipe.type: azcli`; do not
change infrastructure, app settings, permissions, Fabric datasets or other
unrelated worktree changes.

- Keep verified synthetic snapshots usable regardless of age. Reopened
  recommendations remain blocked until an AI reassessment against their
  existing immutable evidence; no refresh is required. Invalid timestamps,
  source integrity, product compatibility, and supplier age relative to
  the snapshot still require validation.
- Label genuinely AI-handled assessments **AI approved**, with no simulated
  or external action implied. Unassessed cases must not be labelled approved.
- Maintain one current case per medicine and preserve older cases and audit
  history. Guard creation and relevant transitions against duplicates, and
  keep history accessible separately.
- Retain price-shock Warfarin `fa764c41c6ea4e0eae35b63c947625eb` and the
  15-day Amoxicillin `f30072d71f4848bc8488dce9dac97663`; mark standard
  Warfarin `8b7892a936de417dac695b1e0e43d972` and zero-stock Amoxicillin
  `9f9a40ed2b8e4a8b89044dc495dde62a` inactive with audit history preserved.
  Keep the simulated Amoxicillin receipt in history.

The user explicitly authorised one paid investigation on the 15-day
Amoxicillin case. It completed as `aiHandled` at version 3, with five Azure
OpenAI specialist traces and no receipt or external action. No other paid
investigation or decision is authorised.

## Release and verification

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if)
  - [x] 2. Docker Build (not applicable; neither host is containerised)
  - [x] 3. Azure Policy Validation

Complete and test the code locally, including repeat/concurrent duplicate
creation, reassessment against original evidence, preserved audit history and
the case-list labels. Isolate changes against the last deployed sources rather
than deploying the dirty worktree. Build matching shared Core binaries for the
API and Functions, retain the previous deployment packages and static assets
for recovery, and validate before replacing the API, Functions and frontend.
Package replacements may restart both hosts and clear the delegated chat token
cache. No infrastructure template will be applied.

After deployment, verify live package and frontend versions, readiness,
case-list results and the two individually authorised status changes. Do not
run additional live AI calls, record decisions, simulate an action, or remove
case history. Rollback to the previous release restores its age and
reassessment restrictions; existing workflow histories require care.

## Section 7: Validation Proof

Validation evidence recorded 24 November 2026 at 09:32 UTC for subscription
`837e8181-490b-4b26-88de-1e3a895924e0`. The Azure CLI validation helper was
run at subscription scope in Sweden Central. CLI availability and
authentication, Bicep compilation, subscription validation and what-if all
passed. The informational what-if reported 14 creates, 71 modifications and
84 deletions. This is a package-only release: no infrastructure template was
or will be applied.

- Isolated API and Functions Release builds completed with .NET SDK 8.0.428,
  zero warnings and zero errors. `dotnet test -c Release --no-restore`
  completed with 118 passed and two environment-dependent tests skipped.
- The isolated frontend `npm run build` passed; `npm test` passed all 54
  tests. Node.js is build-only: the App Service runs `DOTNETCORE|8.0`, and
  the live Functions app is configured for `dotnet-isolated` 8.0. The local
  build used Node.js 26.13.0; the package requires Node.js >=24 and CI uses
  Node.js 24.
- `az policy state list` returned ten Exempt states for the App Service and,
  for Functions, one Compliant and five Exempt states. Neither host had a
  non-compliant state. Static Bicep role review and live role-assignment
  verification passed; no role assignments or settings were changed.

### Pre-deployment baseline

Read-only checks on 24 November 2026 confirmed App Service `/healthz` is
healthy, authenticated `/readyz` is ready, and the App Service is Running.
Readiness reports Durable Functions as `notProbed`; the authenticated
workspace showed no case in an investigation-in-progress state.

The authenticated workspace still contains eight records. Re-read target
versions and retained records immediately before deployment:

- Retain AI-handled Amoxicillin `f30072d71f4848bc8488dce9dac97663`, v3,
  `aiHandled`, no receipt.
- Retain price-shock Warfarin `fa764c41c6ea4e0eae35b63c947625eb`, v5,
  `awaitingApproval`, no receipt.
- Supersede standard Warfarin `8b7892a936de417dac695b1e0e43d972`, v5,
  `awaitingApproval`, no receipt.
- Supersede zero-stock Amoxicillin `9f9a40ed2b8e4a8b89044dc495dde62a`,
  v1, `open`, no receipt.
- Preserve the separate simulated Amoxicillin receipt
  `43d8da6f822042d985a0eaa3b42523e4`, v5; its receipt remains in history.

The isolated packages were published from `synthetic-case-release`, not the
dirty worktree. `packages\api.zip` SHA-256:
`363DB8960CF038614B18EA2C84F78BFB826B8850F8F2851EF53E14767128D895`.
`packages\functions.zip` SHA-256:
`5DEC16BA230838A375ECC6387ED8C1C5A26B9B99213948DA86C36FB40567A217`.
The shared `SupplyGuard.Core.dll` SHA-256 is
`4D48C26A8ED2C50BD9F1EEBE3AC7022ECAC1D03A1FFADBC14DBC0424C4DA5C41`
in both packages. The API package includes the candidate UI; its index,
JavaScript and base CSS hashes are respectively
`3D70F094885F0DD6E88A74434020130FBE2A6E422101ED21202915A48AFDF89D`,
`1872D05B79615E01A20FB38CBD5988400159D5B26AC048C4ED7F501B2E08849E`,
and `21C8FAC662034390775E251712EC479A57E71242F60043294786CF1F76514C88`.
The retained case-theme CSS hash is
`5D30178DA07CF1F1BCC85788363597435D5372E9B3264A5B705A6D6F422BCE92`.

## Deployment and live verification

On 24 November 2026, the approved API/frontend package was published to
`app-supplyguard-dev-def4` as deployment
`c58c1b48-9155-4d28-9469-1e39c5594ce6`. Kudu reported the package deployment
successful, but the Azure CLI startup monitor exited with
`UnknownDeploymentError` after 609 seconds because the site had not started
within its 10-minute window. The first startup logged a SQL connection reset
and a .NET `COMException`; a subsequent host start recovered. The live
`/healthz` returned 200 and authenticated `/readyz` returned 200 with database,
Blob, ADLS, operational data and model configuration ready. The live index,
JavaScript and both stylesheets match the approved hashes above.

The initial `az functionapp deploy --type zip` attempt was rejected with HTTP
415 and did not publish the package. The Flex Consumption managed-package
command `az functionapp deployment source config-zip` then completed
successfully as deployment `69aaeed9-2331-430d-9c8c-b3c34edbed3a`. The host
indexed `SupplyGuardOrchestratorV2` and the other Functions. Durable workflow
readiness remains `notProbed`; no live Durable investigation was run.

Immediately before mutation, the authenticated workspace showed the approved
target and retained-case versions, matching medicine codes, no receipts and
exactly two current cases for each affected medicine. Both audited supersede
requests succeeded:

- Standard Warfarin `8b7892a936de417dac695b1e0e43d972`: v5 to v6,
  `superseded`; price-shock Warfarin remains current at v5,
  `awaitingApproval`.
- Zero-stock Amoxicillin `9f9a40ed2b8e4a8b89044dc495dde62a`: v1 to v2,
  `superseded`; AI-approved Amoxicillin remains current at v3, `aiHandled`.

The superseded records and their audit histories remain in the workspace.
The simulated Amoxicillin receipt `43d8da6f822042d985a0eaa3b42523e4` remains
unchanged at v5 in past cases. Final verification found eight total records,
five current cases, one current case per medicine and no duplicate current
medicine codes. The live case list shows **AI Approved** for Amoxicillin and
three past cases. No additional investigation, decision, evidence refresh or
simulated action was performed.

## Previous release record

# Non-expiring shortage case reviews

Previous deployment: Deployed and verified

## Intended scope

Modify the existing web/API and Durable Functions packages so shortage-case
reviews no longer expire. Reopen the four specifically authorised expired cases
for human review without changing their evidence, approving a proposal,
running an investigation or performing an action.

A completed, recorded AI investigation can be marked AI-handled only when
eligible supply exists, there is no projected shortfall within 56 days, the
case is not critical and no recorded supplier price is three times or more
its usual price. Missing prices are disclosed, not treated as verified safe
prices. Other cases require human attention; no simulated or external action
is taken automatically. Reopened cases retain their historical deadline and
audit history and require fresh evidence and reassessment before a decision.
Non-Fabric stock evidence retains its existing freshness check.

`recipe.type: azcli`. Modify the existing App Service
`app-supplyguard-dev-def4` and Function App `func-supplyguard-dev-def4` in
`rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`. The existing live resource is labelled
`dev`; no separate production resource is assumed. The user previously chose
this target and location. The architecture remains one .NET 8 web/API app and
one Azure Storage-backed Durable Functions app with shared Core rules.

Do not deploy unrelated worktree changes or modify infrastructure, app
settings, identities, permissions, Fabric data, Scheduler routing or capacity
governance. No paid live AI investigation, case approval, evidence refresh or
simulated/external action is authorised by this plan.

## Candidate and release sequence

The isolated baseline is Git checkpoint `1e9bc16`, verified against the
retained API and Functions portable-symbol source checksums. Only the
case-policy changes were overlaid. The separate frontend candidate is based
on the exact previous live frontend, not the unrelated worktree chat feature.
The API and Functions publish outputs contain identical shared Core binaries.
New Durable work uses a timer-free V2 orchestration; the existing V1
orchestration is retained for replay and its legacy expiry callback is a
no-op. See
[Durable Functions versioning](https://learn.microsoft.com/azure/durable-task/durable-functions/durable-functions-versioning).

Candidate artifacts, rooted at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\non-expiring-cases-release`:

- `packages\api.zip`: SHA-256
  `2775A8FCE11329EC05A63224B125D085EDF5E6C3C90B535D95E9F8A5F25C0411`.
- `packages\functions.zip`: SHA-256
  `BDA7FF054464E9D3FA13E83B391668CDF677307E547BE21F219F3128A8E63C54`.
- `ui-output\index.html`: SHA-256
  `40670906E10967AF82C1FD87C5C8E4A494EB0597B72ED17ADEF34D10D5B35A3F`.
- `ui-output\assets\index-D3Nuryig.js`: SHA-256
  `0E9C0A9E3A7EE977C12E61D0288E5BA1B2F2F332C4B4689619FAA771F870B6DC`.
  The existing base and case-theme stylesheets remain byte-identical.

After approval and successful fresh validation, recheck the authenticated
workspace, scenario-run states, host health and live baseline immediately
before deployment. Stop if the four cases or deployment baselines have
changed, or if active work makes the restart unsafe. Deploy the API package
without cleaning static assets, then the Functions package, and finally the
fingerprinted frontend JavaScript and index. Package deployments may briefly
restart the apps. Check health and the actual active deployment after each
step; do not apply the infrastructure template. Reopen the four cases only
after the release is verified, using their current versions and confirming
each result. Verify the review count, retained history, health and chat
availability without asking a paid question.

The currently observed cases are all `expired`, version 4, with no receipt:
`fa764c41c6ea4e0eae35b63c947625eb` (price-shock Warfarin),
`5c0e7db79bde48bc9c54d07059e10072` (Finasteride),
`8b7892a936de417dac695b1e0e43d972` (Warfarin), and
`795b4580c1984b579a9bbd52c14fa203` (Paracetamol). The Paracetamol
non-Fabric evidence is stale. No case is decision-ready until reassessed.

## Recovery and limitations

The running API DLL, Core DLL, dependency manifest and runtime configuration
match the retained previous API package. A rollback ZIP excluding frontend
assets is at `packages\api-rollback.zip`, SHA-256
`EE62B713467F40F7B91E7BA9C96AAE8B36B4CC4FB410C269562A2BB0BFD44E7F`;
the current live index and referenced assets are backed up in
`live-frontend-backup`. Functions deployment
`66fc0fca-cd03-4724-aa4f-58c41b059194` is active, and its retained
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\release-package-20261118-2019\functions.zip`
has SHA-256
`800AA6B0E9D768BBC32793D6C2F3D099CBE6B5F6A1E64589FBDD707A688B8E61`.
The private Functions package container could not be read from this client, so
the active Functions binaries were not independently compared byte-for-byte.

Local rehearsal confirmed the retained previous API reads a reopened case and
rejects a decision using its retained past deadline. A full Azure rollback has
not been rehearsed: older binaries restore expiry behaviour, and rolling back
the Functions app after V2 instances start requires handling those histories
safely. Do not claim rollback preserves the new no-expiry policy.

The user previously accepted the temporary unsupported .NET 8 runtime risk;
this release does not upgrade it. The current `/readyz` response does not
probe Durable Functions. Fabric F2 may incur charges and may be paused by
governance; this plan does not alter it.

## Preparation gates

- [x] Verify the live API and frontend; identify the active Functions
  deployment and disclose the private-package readback limitation.
- [x] Isolate the requested changes; test local policy, endpoint safeguards,
  frontend states and the previous API's reopened-case barrier.
- [x] Present the complete deployment scope and obtain explicit confirmation.
  The owner selected "Deploy and reopen after validation" for the named
  subscription, Sweden Central, scoped packages and disclosed rollback limits.
- [x] Complete fresh Azure validation before deployment.
- [x] Deploy and verify; reopen only the four authorised cases.
- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if).
  - [x] 2. Docker Build (not applicable; neither host is containerised).
  - [x] 3. Azure Policy Validation.

## Role Assignment Verification

- Status: Verified by static review; no role changes are in scope.
- API identity: Key Vault Secrets User, Storage Blob Data Contributor on
  the lake and evidence accounts, and Cognitive Services OpenAI User.
- Functions identity: Key Vault Secrets User, Storage Blob Data Owner,
  Storage Queue Data Contributor and Storage Table Data Contributor on
  workflow storage, and Cognitive Services OpenAI User. Blob Data Owner is
  required for the identity-based Functions host storage connection.
- The deployer's Key Vault Secrets Officer assignment is scoped to the
  existing vault and is not modified or used to change secrets here.
- These assignments are scoped to individual resources. The API's SQL
  access is separately controlled by its contained database identity.
  The existing Fabric capacity operator role is not changed by this release.

## Section 7: Validation Proof

Fresh validation on 23 November 2026 used the isolated current Bicep sources,
with identity parameters checked against the live hosts. Azure CLI,
authentication, Bicep build and subscription-scope template validation
passed. The structured what-if reported no resource creates or deletes,
42 modifications, 21 unchanged resources, 19 ignored resources and nine
unsupported role-assignment expressions. The actual existing identity roles
were checked separately; no template will be applied.

Azure Policy returned inherited assignments. The current policy states for
the App Service are ten exempt; the Functions app has seven exempt and one
compliant. No non-compliant state was returned for either host. The inherited
deny initiative and resource-creation deny rule do not list App Service as a
denied resource type; this does not guarantee a deployment operation succeeds.

Fresh isolated API, Functions and frontend builds passed. The frontend
JavaScript matches the approved candidate. The candidate API, Core and
Functions binaries match their retained original build outputs; all
hand-written portable-PDB source checksums match the isolated sources, and
the three generated Functions source checksums match the fresh build. Fresh
rebuild DLLs differ byte-for-byte under the different intermediate paths, so
binary reproducibility is not claimed. The hosted runtimes are .NET 8 and
Node.js is build-only, making the Node hosting-runtime check inapplicable.

Local candidate checks passed: 115 .NET tests, two environment-dependent
tests skipped, 54 frontend tests and read-only browser fixtures. A local Replay
HTTP test verified version guards, history retention, blocked decisions
pending reassessment, and a pending review with a past deadline. The exact
published API was also started locally.

Commands and checks:

```powershell
$env:AZURE_CONFIG_DIR = 'C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\azure-release-cli'
$validation = 'C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\non-expiring-cases-release\validation-infra'
$sub = '837e8181-490b-4b26-88de-1e3a895924e0'
& 'C:\Users\sagoudie\.agents\skills\azure-validate\references\recipes\scripts\validate-deployment.ps1' -Scope sub -Location swedencentral -Template "$validation\main.bicep" -Parameters "$validation\main.parameters.json" -Subscription $sub
az deployment sub what-if --location swedencentral --template-file "$validation\main.bicep" --parameters "$validation\main.parameters.json" --subscription $sub --result-format FullResourcePayloads --no-pretty-print -o json
az policy state list --subscription $sub --resource <existing-site-resource-id>
```

Inherited policy assignments were also read through the Azure Policy MCP;
deny definitions and existing managed-identity assignments were inspected
read-only. `dotnet build` succeeded for the isolated API and Functions
projects with the installed SDK 10.0.404 and `--no-restore`. The isolated
frontend passed `npm run build`; its JavaScript hash matched the candidate.

## Deployment verification

On 23 November 2026 the separately confirmed API, Functions and frontend
replacements were deployed without applying infrastructure or cleaning static
assets:

- API deployment `5a4d924d-5dfc-4cf5-b9f5-5063d59ce156` completed. The
  live API and Core DLLs, dependency manifest and runtime configuration match
  the approved API package.
- Functions deployment `8f2f86a6-1571-4566-b8c3-ab2ee0bd30c5` is active
  and complete. Its indexed functions include both orchestrator versions.
  Functions host telemetry recorded startup and no error-level traces since
  deployment through 16:28 UTC. A new live investigation was not run, and
  the API readiness endpoint does not probe Durable Functions. The private
  Functions package was not independently read back byte-for-byte.
- Static JavaScript deployment `0a4321d9-3cd3-40f8-bd60-c7b5c65f1036`
  and index deployment `3a9ea536-c95d-4582-bda2-d74a7d903a7a` completed.
  The live index and JavaScript match the approved hashes; both retained
  stylesheets still match their prior hashes.
- All four authorised cases were reopened individually from version 4 to
  version 5. Each retained its proposal, evidence and prior activity,
  appended a reopening audit entry, has `RequiresReassessment=true`, and
  has no receipt. No evidence refresh, reassessment or decision was made.
  The live overview shows four cases requiring human review; the Warfarin
  price-shock case displays no approval deadline and disabled decision
  controls pending reassessment.
- `/healthz` and authenticated `/readyz` are healthy. Fabric chat reported
  available after reauthorising the user's existing delegated session,
  which the API restart had cleared. No paid chat question was run.

### Live Role Verification

Both current managed identities retain their expected resource-scoped roles:
four for the API and five for Functions, as listed in Role Assignment
Verification above. SQL schema and connectivity passed the readiness check.
No role assignments or settings were changed.

---

# Overview colours and case review release

Status: Deployed and verified

## Scope

Deploy only the requested frontend changes:

- Show recorded shortages in green at zero and red above zero; show pending
  human reviews in red and zero reviews in green.
- Show zero incomplete forecasts in green and incomplete forecasts in amber.
  Keep unavailable or empty source data neutral.
- Match the overview's shortfall colours: weeks 1–8 red and weeks 9–26
  amber, in both the priority list and the timeline.
- Release the previously approved compact case header and prominent approval
  reason, remove "(demo)" from the approval button and remove the simulated
  action button. If a recommendation has expired, retain its reason as
  historical and make clear that it can no longer be approved. Preserve
  backend behaviour and case data.

Do not include the unreleased full-page chat or other unrelated worktree
changes. This release does not change the API, Functions, Fabric,
infrastructure, configuration or data. Separately, the owner requested and
approved resuming the existing Fabric capacity to restore chat.

## Target and release

`recipe.type: azcli`. Target the previously confirmed existing App Service
`app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`, Sweden Central,
subscription `ME-MngEnvMCAP246494-sagoudie-1`
(`837e8181-490b-4b26-88de-1e3a895924e0`).

Build from checkpoint `b53aa02`: its JavaScript and stylesheet reproduce the
live `index-CGX8T94L.js` and `index-D2jgaJgq.css` byte for byte. Apply only
the scoped changes above and retain the separate live case-panel stylesheet.
Back up the live index and assets; validate the isolated release, upload
fingerprinted static assets first and the index last using OneDeploy with
`--clean false --restart false`. Recheck the live index before replacement and
verify asset hashes, health and read-only behaviour afterwards.

## Checklist

- [x] Identify and reproduce the live frontend source baseline.
- [x] Confirm the combined frontend-only release with the owner.
- [x] Rebuild and test the isolated release with the expired-review state.
- [x] Complete fresh azure-validate for the revised frontend.
- [x] Deploy the revised frontend and verify the live app.
- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if).
  - [x] 2. Docker Build (not applicable to static assets).
  - [x] 3. Azure Policy Validation.

The first isolated build and all 51 frontend tests passed. A read-only browser
fixture verified all three themes and case tabs, the bold price explanation,
week 8/9/18/26 timing, zero/nonzero metrics, missing/stale data, mobile width
and no mutating requests. Those assets were deployed, but the live Warfarin
proposal expired during release. The revised frontend retains its reason as
historical without changing the case or re-enabling approval.

## Section 7: Validation Proof

Revalidated on 23 November 2026 at 14:58 UTC for the revised candidate.

- `npm run build -- --outDir <release>\output-v2 --emptyOutDir` passed in the
  isolated frontend, as did `npm test` (52 tests).
- `node <release>\check-release.cjs` against the local revised build passed
  read-only checks for all themes, pending and expired approvals, disabled
  expired approval, overview colours, edge cases and mobile width.
- `validate-deployment.ps1 -Scope sub -Location swedencentral -Template
  <release>\validation-infra\main.bicep -Parameters
  <previous-validation>\infra\main.parameters.json -Subscription
  837e8181-490b-4b26-88de-1e3a895924e0` passed Azure CLI, authentication,
  Bicep build, subscription validation and informational what-if. The latter
  reported 14 create, 71 modify and 84 delete lines; **no infrastructure
  template will be applied**.
- `az policy state list --subscription <subscription> --resource <app-id>`
  returned ten Exempt states. Docker is not applicable.
- Static review of the unchanged role-assignment module confirmed
  resource-scoped API and Functions roles; this static release changes none.
- Candidate SHA-256: index
  `A3DAA28DC83ABC59486E84BEFFF36E89BB992A579AC94B902A52518BD4B257BD`;
  JavaScript `71D1886EBD8A9964A2102252DAACFC40963610327653B12CC4C2AC66AC634488`;
  CSS `21C8FAC662034390775E251712EC479A57E71242F60043294786CF1F76514C88`;
  retained case-theme CSS
  `5D30178DA07CF1F1BCC85788363597435D5372E9B3264A5B705A6D6F422BCE92`.

## Previous candidate validation

Validated on 23 November 2026 at 14:49 UTC.

- The Azure CLI validation helper passed CLI, authentication, Bicep build,
  subscription validation and what-if against the isolated infrastructure
  copy. The initial attempt lacked application parameters; the successful
  retry used previous validation parameters whose four app/function identity
  values were checked against the live hosts.
- The informational what-if reported 14 create, 71 modify and 84 delete
  output lines. The template is **not** part of this static release and will
  not be applied.
- Applicable inherited and subscription policies were read; all ten returned
  App Service policy states are Exempt. SCM basic publishing remains disabled.
- `npm run build` and all 51 tests passed in the isolated frontend. The hosted
  runtime is .NET 8, not Node.js; local build-only Node.js is 26.13.0. There are
  no deployment slots or containers in this release.
- Static review of `infra\modules\role-assignments.bicep` found the existing
  API and Functions data roles scoped to their respective resources. This
  release creates or changes no identities or role assignments.
- Candidate SHA-256: index
  `B18E5A4784B2E4C0590F25635511A73ECCC5CD9D6B4FBBF8604049C0FAC22309`;
  JavaScript `C8202A68F76C11D0AB26D60FF936F443EF9A7F6861E4EA3DC55327B3B6836B35`;
  CSS `21C8FAC662034390775E251712EC479A57E71242F60043294786CF1F76514C88`;
  retained case-theme CSS
  `5D30178DA07CF1F1BCC85788363597435D5372E9B3264A5B705A6D6F422BCE92`.

## Deployment and live verification

On 23 November 2026 the first static release deployed JavaScript, CSS, then
index using OneDeploy IDs `197c9867-5d83-402b-bbf3-fd9f2c66c50b`,
`dca464ff-90c8-4f43-91b9-fa0a50dbb1fa` and
`5403b9ac-6a5c-4fba-8a19-b3c15385b322`. The revised release deployed the
new fingerprinted JavaScript at 15:00 UTC
(`6fc65802-1361-4d11-acf3-903c9f5a2cc6`), then switched the index at
15:01 UTC (`4a4f0471-405c-4107-b93a-e8732557f006`); both completed with
status 4. The unchanged CSS and case-theme assets were retained. All uploads
used `--clean false --restart false`; no infrastructure was applied.

The previous live index was backed up and checked again immediately before
switching. The live index, JavaScript and both stylesheets matched the revised
candidate hashes, and `/healthz` returned OK. The overview displayed green
zero values for shortages, pending approvals and incomplete forecasts.
Warfarin case `fa764c41c6ea4e0eae35b63c947625eb` remained expired, with
the historical price explanation visible and both decision buttons disabled.
No case action or evidence refresh was performed.

The existing Fabric F2 capacity `fabsgdevdef4` was Active and `/api/chat`
reported available in Fabric mode. A previous single read-only question
returned the expected synthetic snapshot value. The capacity continues to
incur charges and may be paused again by governance.

Live role verification used `az role assignment list` for the existing App
Service and Functions identities. The expected resource-scoped Key Vault,
Storage and Azure OpenAI data roles were present; no assignments were changed.

---

# Shortage case panel colours

Status: Deployed and verified

## Scope and recipe

Modify the existing React application's case-detail panels only. Apply the
approved white and charcoal palettes across the case tabs for Midnight Navy
and Warm Graphite respectively. Preserve Nordic Light, menus and the page
background. No new resources, scaling, or change to application behaviour.

`recipe.type: azcli`. Target the existing `app-supplyguard-dev-def4` in
`rg-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`. Preserve the existing live JavaScript
and stylesheet and add a fingerprinted case stylesheet to the live index
using static OneDeploy (stylesheet first, index last, no clean or restart).
Save the original index for rollback. No infrastructure, settings, Functions,
Fabric or case data changes.

## Validation checklist

- [x] All validation checks pass
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if).
  - [x] 2. Docker Build (not applicable to the static release).
  - [x] 3. Azure Policy Validation.

## 7. Validation Proof

The owner confirmed the live, stylesheet-only rollout to the existing Sweden
Central app. The isolated frontend build and 42 tests passed. The unchanged
live index and bundles were captured alongside the new stylesheet and index
in the session's `files\case-panel-colours-release` directory. The new index
only adds the stylesheet link. Target lookup confirmed Running.

The Azure CLI validation helper passed authentication, Bicep compilation,
ARM validation and what-if. The infrastructure preview includes unrelated
changes (14 creates, 71 modifications and 84 deletes); the release does not
apply that template. The App Service runs .NET 8; Node.js v26.13.0 is used
only to build frontend assets. Existing application and Functions role
assignments were checked. All ten effective App Service policy states were
Exempt and `/healthz` returned `{"status":"ok"}`.

`validate-deployment.ps1 -Scope sub -Location swedencentral` used the
isolated existing Bicep and parameters with the target subscription.
The release adds no identities or assignments. Static review confirmed
resource-scoped Key Vault, Storage and Azure OpenAI data roles for the
existing managed identities. With the override temporarily applied in the
browser, all three Warfarin case tabs showed the expected panel and text
colours, and the shell colours matched the baseline in every theme.

## Deployment verification

On 23 November 2026, static OneDeploy published the stylesheet
(`2cc40345-f0c7-4436-ba63-2c56b893850f`), then the index
(`05551155-f56b-4793-9856-57e54cca7d46`). Both reached status 4. No restart,
clean, provisioning, or role changes were requested. The live stylesheet and
index matched their staged SHA-256 hashes; the existing JavaScript and base
stylesheet were byte-identical. `/healthz` returned `{"status":"ok"}`.
Verified all three Warfarin tabs in the live browser: Midnight Navy panels
are white, Warm Graphite panels are charcoal, and Nordic Light and the
surrounding shell are unchanged. No case was modified.

---

# Supplier scorecard frontend release - 20 November 2026

Status: Deployed and verified

## 1. Project overview

Deploy the previewed supplier scorecard, including its labelled scenario
assumptions and single lead-supplier highlight, to the existing live app.
Preserve the existing backend, data, settings and approval behaviour.

## 2. Requirements and Azure context

Existing development proof-of-value; no new services or hosting costs planned.

- Subscription: `ME-MngEnvMCAP246494-sagoudie-1`
  (`837e8181-490b-4b26-88de-1e3a895924e0`).
- Region: Sweden Central.
- App Service: `app-supplyguard-dev-def4`, resource group
  `rg-supplyguard-dev-def4`.
- Endpoint: `https://app-supplyguard-dev-def4.azurewebsites.net/`.

## 3. Components

React/TypeScript/Vite frontend; existing .NET App Service serves static files.
The comparison is client-side and does not change the proposal or authorise
an order.

## 4. Recipe

`recipe.type: azcli`. Use Entra-authenticated OneDeploy with individual static
file uploads to `/home/site/wwwroot/wwwroot`, new hashed assets first and
`index.html` last; `--clean false --restart false`. Check for concurrent index
changes before replacement. Never upload API, configuration or data files.

## 5. Architecture

Use the existing Linux App Service and hosting resources. No Functions,
Fabric, database, model, identity, network, policy or infrastructure changes.

## 6. Provisioning limits

No new resources or scaling: additional provisioning quota is not applicable.

## Release and rollback

- Current live index and both directly referenced static assets were downloaded
  to `C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\supplier-score-release-20261120\rollback`.
  The index SHA-256 is
  `2C5834FDE1A244821BA81661F65F31C1B2C09CEE7952265569D47ABD4386F769`.
  Retain existing server assets; restore this index if rollback is required.
- Release from `src\SupplyGuard.Api\wwwroot`: `index.html` SHA-256
  `7B8988ED09429C1C24B8FF488680A815036D25B2DA7CE242E5EA762C88936D21`,
  `index-CGX8T94L.js` SHA-256
  `06833BEFEAF1B0E84EEAEF33852A5D589ADA5FCF6DBEF0F01A9E7886819298CC`,
  and `index-D2jgaJgq.css` SHA-256
  `BA94E9385848DB3671CF45D42CCC76DD27951941F1530869EAA0993B0BF07E34`.
- Read-only checks on 20 November 2026 confirmed the target is running,
  the home page and `/healthz` return HTTP 200, and `/readyz` requires auth.
- Local TypeScript/Vite build and supplier-scoring tests passed. The separate
  read-only preview confirmed ranking, disclosure, all themes and lead-only
  highlighting; no live case action is part of this deployment.

## 7. Execution checklist

- [x] Prepare release and rollback; read target and baseline.
- [x] Confirm plan, subscription and region with owner.
- [x] Finish preparation and set Ready for Validation.
- [x] All validation checks pass:
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if).
  - [x] 2. Docker Build (not applicable; no container is being deployed).
  - [x] 3. Azure Policy Validation.
- [x] Run azure-validate and record actual validation proof.
- [x] Deploy frontend only and verify assets, health and read-only behaviour.

## 7. Validation Proof

Validated on 20 November 2026 at 14:59 UTC:

| Check | Command / evidence | Result |
|---|---|---|
| Core | `validate-deployment.ps1 -Scope sub -Location swedencentral -Template <isolated current infra>\main.bicep -Parameters <previous isolated validation parameters> -Subscription 837e8181-490b-4b26-88de-1e3a895924e0` | CLI, authentication, Bicep compilation, subscription validation and what-if all pass. |
| What-if scope | Isolated copy of current infrastructure, validation only | Helper counts 14 `+`, 71 `~`, 84 `-` output lines, not necessarily resources. No infrastructure changes are being deployed. |
| Policy | Azure policy MCP `policy_assignment_list` and scoped `az policy state list` | Applicable subscription and inherited assignments inspected; the ten returned App Service policy states are exempt. No infrastructure change is planned. |
| Build and tests | `npm run build -- --emptyOutDir false`; `npm test` in `frontend` | TypeScript/Vite build and all 42 tests pass; three release hashes match the manifest above. |
| Runtime | `az webapp config show`; `node --version` | Hosted runtime is .NET 8, not Node.js. The local frontend build used Node.js 26.13.0; no hosted Node.js runtime or container is being deployed. |
| Roles | Static review of `infra\modules\role-assignments.bicep` | Existing API and Functions roles are resource-scoped; no role or identity changes are included. |
| Authentication | `az rest` SCM basic publishing policy | Basic publishing remains disabled. |
| Behaviour and recovery | Local read-only supplier preview; live GET `/`, `/healthz`, `/api/workspace`; saved baseline | One lead supplier highlighted, score breakdown works, remaining suppliers neutral; existing app is healthy, and live index/assets were backed up. No live actions performed. |

Validated by the azure-validate workflow; user-approved frontend-only scope.

## Deployment and live verification

- On 20 November 2026, deployed only the validated CSS, JavaScript and index
  using Entra-authenticated OneDeploy, in that order. Cleaning and restart were
  disabled. The deployment IDs were
  `fc1f2273-61f1-43c6-8479-457103ac066d`,
  `32e779eb-a763-4b40-80e6-15b02c18e263`, and
  `0d9071a9-d3ad-4b18-b0a9-1221e62e1dc6`; all completed successfully.
- Each new asset and the live index were downloaded and their SHA-256 hashes
  matched the validated release. The old index was confirmed unchanged
  immediately before the switch.
- The App Service is running; `/` and `/healthz` return 200. Unauthenticated
  `/readyz` returns 401 as expected.
- An authenticated, temporary same-origin frame loaded the real expired
  Finasteride case. It displayed five suppliers, one highlighted historical
  leader, the historical disclosure and an expandable score breakdown.
  Case status and version snapshots were unchanged. The live workspace
  remained Azure Live with 50 medicines. No live case action was performed.
- `az webapp identity show`, `az functionapp identity show` and
  `az role assignment list --assignee-object-id <principalId> --all` confirmed
  the two identities and their five resource-scoped role assignments each
  matched the pre-deployment reads.
- The existing authenticated browser page was not reloaded because it contains
  input. A newly opened live browser page requires sign-in.
- No backend, Functions, Fabric, settings, identity or stored data was deployed
  or intentionally changed.

---

# Approved SupplyGuard UI redesign - 20 November 2026

Status: Deployed and verified

## 1. Project overview

Apply the approved three-theme design to the existing SupplyGuard frontend:
Nordic Light, Midnight Navy by default and Warm Graphite; the animated
background; more prominent and colour-coded overview metrics; and the
interactive five-role workflow on AI agents. Omit the preview's "Supply team"
placeholder. Preserve existing navigation, chat, News, safety disclosures,
data, investigation behaviour and authentication.

## 2. Requirements and Azure context

- Existing development proof-of-value; no new services or hosting costs planned.
- Subscription: `ME-MngEnvMCAP246494-sagoudie-1`
  (`837e8181-490b-4b26-88de-1e3a895924e0`).
- Region: Sweden Central.
- Existing target: `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`.

## 3. Components

- React/TypeScript/Vite frontend: `frontend`.
- Existing .NET App Service serves frontend and API; backend stays unchanged.

## 4. Recipe

Azure CLI, using the existing Entra-authenticated OneDeploy static-file path.
Back up current frontend files and upload the new assets before replacing the
entry point; do not clean the site, restart it, alter settings or provision.

## 5. Architecture

The existing Linux App Service and Basic B1 App Service plan remain in place.
No Functions, Fabric, database, model, identity, network or policy changes.

## 6. Provisioning limits

No Azure resources are being created or scaled; quota checks for additional
resources do not apply.

## 7. Execution checklist

- [x] Confirm the existing deployment target and frontend replacement.
- [x] Implement the approved design while preserving existing behaviour.
- [x] Build, test and verify accessibility, responsive layouts and themes.
- [x] Back up the current static release and fingerprint the frontend-only files.
- [x] Set status to Ready for Validation.
- [x] Run azure-validate.
- [x] All validation checks pass:
  - [x] 1. Core Validation (CLI, auth, build, validate, what-if).
  - [x] 2. Docker Build (not applicable; no container is being deployed).
  - [x] 3. Azure Policy Validation.
- [x] After validation, deploy and verify the live app and its health.

## Functional verification and recovery

- Frontend build succeeded; all 39 frontend tests passed.
- Isolated browser checks covered the three themes, responsive layouts,
  contrast, keyboard and touch interaction, reduced motion, source failure,
  chat and a completed Application-provider Replay investigation. No live
  investigation was run. The owner confirmed this verification was sufficient.
- A separate Fabric fixture with a seven-fractional-digit timestamp failed its
  Replay chronology/conservation check; it was not used to claim a passing
  investigation. A read-only live forecast check found no invalid records.
- The exact current index and referenced JavaScript, stylesheet and image were
  downloaded from the live App Service into
  `C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\ui-redesign-backup-20261120`.
  The current deployment ID is `0bbe4511-2dd2-4aa8-84c7-d91353ac85ba`;
  the backup index SHA-256 is
  `D44AD1EE439F01CCAE74EE20263643747D5972F6228BB2A886DE97997C64D114`.
- The intended frontend release comprises `index.html` (SHA-256
  `2C5834FDE1A244821BA81661F65F31C1B2C09CEE7952265569D47ABD4386F769`),
  `index-8HRfjYC-.css` (SHA-256
  `7A898004CC648035CFDDB688DAFE386058B8B45A01517E2095545BCD14947B86`)
  and `index-Bx7RrCMc.js` (SHA-256
  `C25E9FE1868466CBCFB06CEE3744D770FBB2A532D12E2FBFE87D966D9C8AEDDB`).
  No backend files are included.

## 7. Validation Proof

- Validation workflow completed at `2026-11-20 10:45:03 UTC`; the rebuilt
  frontend index was written at `2026-11-20 10:44:21 UTC`.
- Azure CLI authentication and the target App Service were checked explicitly
  against the approved subscription; the site is running in Sweden Central.
- The AZCLI validation helper passed CLI, authentication, Bicep compilation,
  subscription validation and what-if using an isolated copy of the existing
  infrastructure. This is a static-file release: the infrastructure preview is
  not a plan to deploy that template. The helper counted 14 `+`, 71 `~` and
  84 `-` output lines; its counting includes property lines and must not be
  interpreted as a resource change count. A separate `ResourceIdOnly` preview
  reported 63 `Deploy`, 19 `Ignore` and 9 `Unsupported`; no infrastructure
  deployment is authorised or being performed.
- The three subscription policy assignments were inspected. The web app's ten
  returned policy states are exempt, with no non-compliant states. SCM basic
  publishing remains disabled. The Azure MCP policy call used a different
  tenant and failed, so these checks used the explicitly scoped Azure CLI
  profile instead.
- Production serves the static frontend through `.NET 8`, not a Node.js
  runtime. The local build used Node.js `v26.13.0`, satisfying the frontend's
  `>=24` engine constraint; no container build is applicable.
- Static review of `infra\modules\role-assignments.bicep` confirmed the existing
  API and Functions assignments are scoped to their target resources; this
  frontend-only release introduces no role or identity changes.
- `npm test` passed all 39 tests and `npm run build` passed TypeScript and Vite.
  The rebuilt index and both assets match the recorded SHA-256 fingerprints.
- The rollback files match the previous independently verified live copy. At
  validation, the latest live deployment was
  `0bbe4511-2dd2-4aa8-84c7-d91353ac85ba`.

## Deployment and live verification

- On 20 November 2026, deployed only the validated CSS, JavaScript and index
  with Entra-authenticated OneDeploy, in that order. Cleaning and restart were
  disabled. The final index deployment was
  `c1feef31-68fc-4542-82f7-722aa817c654` and completed successfully.
- Live index and asset SHA-256 hashes match the validated files. App Service is
  running; `/healthz` returns 200, and authenticated `/readyz` and
  `/api/workspace` return 200. An unauthenticated readiness request returns
  401, as expected for the protected endpoint.
- An authenticated, temporary same-origin browser frame verified all three
  themes, unchanged metric content, five interactive agent roles, Escape,
  chat open/close, navigation and responsive widths. No non-read-only requests
  were made. The existing browser page was not reloaded or disturbed.
- The workspace remains Azure Live with a current Fabric source, 50 medicines
  and six cases. Case statuses and versions match the still-open pre-redesign
  page. The web and Functions identities and their five role assignments each
  are unchanged; SCM basic publishing remains disabled. The release did not
  deploy or change the backend, Functions, Fabric, settings or stored data.
- Live endpoint: `https://app-supplyguard-dev-def4.azurewebsites.net/`.

---

# Remove top safety banner - 20 November 2026

Status: Deployed and verified

Scope: remove the workspace-wide top banner with no replacement, as requested.
Page-specific snapshot context and case/forecast disclosures remain. No API,
stored data, or infrastructure changes.

Validation: `npm test` passed (37 tests); `npm run build` passed TypeScript and
Vite. The rebuilt JavaScript no longer contains the banner copy; CSS and the
photograph are unchanged.

Deployment and verification: published the frontend JavaScript and index only
with Entra-authenticated static deployment. Live index and bundle hashes match
the release. `/healthz` returns 200, and the authenticated browser confirms
there is no banner or replacement in that position. Pre-release static files
are backed up in
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\ui-banner-backup-20261120`.

---

# Remove dataset provenance strip - 20 November 2026

Status: Deployed and verified

Scope: remove the compact dataset provenance strip from the live workspace.
Keep a prominent synthetic-data and staff-review warning, and retain
snapshot-relative context on the medicine pages. No API, stored data, or
infrastructure changes.

Validation: `npm test` passed (37 tests); `npm run build` passed TypeScript and
Vite. The rebuilt bundle does not contain the removed “Synthetic snapshot”
label. The existing stylesheet and photograph match the live backups.

Deployment: static frontend bundle and index only, uploaded through
Entra-authenticated OneDeploy with cleaning and restart disabled. Bundle
deployment `99c2212d-6849-4d4a-9113-baaf349e19bd`; index deployment
`9f432667-459d-467b-ac2b-de43d712679a`. Recovery copies are in
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\ui-strip-backup-20261120`.

Verification: both deployment records completed successfully; live index and
bundle hashes match the local build. The app is Running, `/healthz` returns
200, and the authenticated browser shows the revised warning without the
provenance strip.

---

# Demo supplier display names - 19 November 2026

Status: Deployed and verified

Scope: show numbered supplier labels with made-up names in parentheses in
the hosted case review and medicine outlook. Keep the synthetic-data
disclosure, stored supplier values, quotes, evidence and approvals intact.
Use Fjordhaven Medical, Nordmere Pharma, Auroravale Supply, Lindevik Health
and Skarnfell Logistics for suppliers 01–05. Leave unrelated supplier
names alone. Keep the table's existing overflow handling and identify the
display names as demo placeholders.

Recipe: Azure CLI, existing `app-supplyguard-dev-def4` App Service in
Sweden Central, subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
Build and test the React frontend without a local preview; retain the
current package for rollback and reuse its .NET backend binaries.
No infrastructure, cost, configuration, policy, Functions, Fabric or
model-run changes are planned. Verify the five labels, readiness, preserved
case and unchanged dataset in the hosted app.

The user approved the names, subscription, region and replacing the live
web package with this display-only update on 19 November 2026.

## Preparation evidence

The Node 24.22.3 production build succeeded and all 37 frontend tests
passed. The staged bundle is `index-cCFdyNHA.js`. The ZIP reused all 90
backend files from the verified previous package; the original ZIP is
the rollback package. New ZIP SHA-256:
`28166CC9D2DD545A23EA6E691A1A868F46BB8366A1EF5BC5FF7B29E59E5FBF0B`.

## All validation checks pass

- [x] 1. Core Validation (CLI, auth, build, validate, what-if).
- [x] 2. Docker Build (if containerized) — not applicable to this .NET App Service package.
- [x] 3. Azure Policy Validation — current resource properties and applicable waiver verified; stale Key Vault reporting remains noted below.
- [x] Frontend build, label tests and backend package preservation.
- [x] Node is a build-time dependency only.
- [x] Confirm the existing hosted app is healthy after recovery; recheck immediately before replacement.

## 7. Validation Proof

The Azure CLI helper passed CLI authentication, Bicep compilation, ARM
validation and informational what-if. The existing App Service reports
`Running` in Sweden Central on `DOTNETCORE|8.0`. ARM confirms the
operator's deployment permissions. No infrastructure was applied.

The resource-group waiver exists and is inherited by the vault, but the
`Microsoft.KeyVault.Data` secret-expiry audit still evaluated as
`NonCompliant` at 11:27:24 UTC, after the waiver was created. A resource-group
reevaluation was requested at 11:39 UTC; the latest vault result was unchanged
when checked again. This audit is not an Azure deployment denial.

The hosted app returned HTTP 503 for `/healthz` and `/readyz` before any
supplier-label upload; later requests timed out. App Service startup logs
showed the SQL connection reset during login in `SqlCaseStore.InitializeAsync`
at 11:35:33 UTC and another login-phase exception at 11:39:12 UTC. The
container exited with code 134 during startup. Azure SQL reported the
database Online, but the cause of the connection resets is unconfirmed.
The installed deployment is still `1cc03570-c1b6-47d4-9a4e-0998fc7f64e3`.

At 11:46 UTC, one owner-approved App Service restart was issued. The platform
reported successful startup, and fresh signed-in requests for `/readyz` and
`/api/workspace` returned 200, as did `/healthz`. The saved Warfarin case and
dataset `sg-6f0205ada0c919ca62c86bc7` were present. The source of the intermittent
SQL connection resets is not resolved.

Azure denied the separately approved metadata-only Key Vault expiry change
with `ForbiddenByConnection`. Resource Manager confirmed the existing secret's
expiry is still unset. The change needs to run from an approved path to the
vault's private endpoint. On 19 November at 11:52 UTC the owner approved
temporarily enabling public access for the session IP. The management API
accepted the request but Azure Policy `KeyVault_PublicNetwork_Modify` rewrote
`publicNetworkAccess`; it remained `Disabled`, and the secret update was not
performed. The temporary IP rule was removed and private-only access verified.
The previously absent network ACL is now explicitly `Deny` with bypass `None`
and no IP or virtual-network rules; the API did not restore it to null.
No package upload or policy modification was performed.

At 12:34:21 UTC the approved expiry was set on the existing enabled secret
version to 18 November 2027 at 00:00 UTC. The value was neither read nor
changed. This used the existing App Service's private endpoint path and a
user-approved, secret-scoped temporary Key Vault Secrets Officer assignment;
the assignment was removed and its absence verified. A resource-group policy
reevaluation was requested. The vault-level secret-expiry result is still
`NonCompliant` at 12:54:28 UTC. Policy Insights identifies its only affected
component as `authentication-client-secret`, last evaluated at 10:11:17 UTC,
before either the expiry update or the waiver. Management-plane secret listing
and a private, metadata-only version listing confirm there is one secret with
one enabled version and the requested expiry. The policy rule audits secrets
whose expiry is absent, so the current secret does not meet its violation
condition. The resource-group waiver matches the exact assignment and is
returned by the vault's `atScope()` lookup, with no expiry, member restrictions
or resource selectors. Azure Policy has not yet reported this component as
compliant or exempt; its reevaluation remains pending.
The app registration separately lists a credential expiring on 16 January 2027;
the Key Vault metadata change does not renew that credential.

Subsequent read-only checks found the vault still has public network access
disabled, while its ACL now has default `Allow`, bypass `AzureServices` and
one IP rule. These later settings were not changed by the secret update.
The SQL server's public network access was also observed as `Enabled`, with
one client-IP firewall rule, differing from the repository's private-only
configuration. The latest SQL public-network `modify` policy result was
`NonCompliant` at 12:17:58 UTC. The app resolves the SQL hostname to
`10.42.3.4` and its private endpoint is approved; this does not prove that
disabling public access cannot affect another client. No SQL networking
change was made during that inspection. The owner subsequently approved
restoring private-only SQL access. Public access is now `Disabled` and the
client-IP firewall rule remains saved but inactive. The SQL update succeeded
at 12:55 UTC. `/healthz`, `/readyz` and
authenticated `/api/workspace` returned 200 afterwards; this does not establish
the cause of the earlier intermittent SQL failures. The SQL public-network
policy reports `Compliant` at 12:56:44 UTC.

At 13:04 UTC the existing Fabric-template Azure CLI validation passed after a
transient authentication disconnect; no template was applied. Node 24.22.3
passed `npm test` (37 tests) and `npm run build`, rebuilding four assets that
match the staged ZIP byte-for-byte. The authenticated workspace has six cases, 50 medicines and
the unchanged release `sg-6f0205ada0c919ca62c86bc7`. The staged ZIP and
rollback ZIP retain their recorded SHA-256 hashes.
At 13:10 UTC `/healthz`, `/readyz` and authenticated `/api/workspace` all
returned 200; Warfarin remained `awaitingApproval`, version 3.

### Role Assignment Verification

Static review covered `infra\modules\role-assignments.bicep`,
`infra\modules\durable-scheduler-private.bicep` and `infra\fabric.bicep`.
The app and Functions identities have resource-scoped Key Vault Secrets User
and Azure OpenAI user assignments; their storage roles cover the respective
blob, queue and table operations. The Scheduler identity is scoped to its
task hub, and Fabric publication uses a container-scoped blob contributor.
All 90 non-frontend files in the staged ZIP match the existing rollback
package byte-for-byte; this release does not deploy role assignments.

## Hosted result

App Service OneDeploy `1cdabca7-9967-44d0-b4c0-4327712f8429` completed
successfully at 13:14:00 UTC on 19 November 2026. The live app serves
`index-cCFdyNHA.js`. The Warfarin case shows all five numbered placeholder
names and the disclosure, and the medicine outlook shows the same Supplier 01
label. The saved investigation still displays the NOK 0.16 estimate; its
original model output remains unchanged.

Authenticated `/readyz` and `/api/workspace` and public `/healthz` returned
200. All six case IDs, statuses and versions matched the pre-deployment
snapshot; Warfarin remained `awaitingApproval`, version 3. The 50 medicines
and dataset release `sg-6f0205ada0c919ca62c86bc7` and its SHA-256 were
unchanged. Key Vault and SQL public network access both remain disabled.
The package deployment itself made no infrastructure, Functions, Fabric,
role or application-setting changes, and ran no new investigation.

### Live Role Verification

`az role assignment list --assignee-object-id <identity> --all` confirmed
the app identity retains resource-scoped Key Vault Secrets User, Storage Blob
Data Contributor for the lake and evidence accounts, and Cognitive Services
OpenAI User roles. The existing Functions identity retains its Key Vault,
Azure OpenAI and workflow-storage blob, queue and table roles. Both apps are
running. The rollback ZIP remains available at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\ai-cost-package\api.zip`.

---

# Norwegian-krone AI cost estimate - 19 November 2026

Status: Deployed and verified

Scope: add a clearly labelled, per-investigation Norwegian-krone estimate to
the recorded AI trace and publish the UI to the existing Sweden Central
SupplyGuard Web App in `rg-supplyguard-dev-def4`. Use the recorded input and
output token counts for the existing `gpt-5.4-mini` EU Data Zone deployment.
The estimated cost is not an invoice: it assumes uncached input and excludes
tax, Fabric, hosting and other Azure services.

Use the Azure Retail Prices API reference snapshot retrieved on 19 November
2026: NOK 7.6483 per million input tokens and NOK 45.89 per million output
tokens. Label the date and source. Do not estimate an unrecognised or mixed
model deployment, an incomplete trace, or invalid/inconsistent usage.
The saved Warfarin run has 11,202 input and 1,642 output tokens, an estimated
NOK 0.16 on this basis.

Release a frontend-only package using the existing deployed backend binaries.
Preserve the current package, cases and Fabric data. Do not run another model
investigation, republish Functions or Fabric, or change resources, roles,
schedules or configuration. Build without a local preview; verify the saved
case and pricing disclosure in the authenticated hosted app.

Recipe: Azure CLI, existing App Service application deployment only.

## All validation checks pass

- [x] Core validation: Azure CLI, authentication, template build, validation
  and what-if. No infrastructure changes are authorised.
- [x] Docker build: not applicable to the existing .NET App Service package.
- [x] Azure Policy validation: confirmed applicable exemptions for all findings.
- [x] Confirm the existing deployment tier and the dated retail price meters.
- [x] Build frontend assets and run focused trace and cost calculation tests.
- [x] Verify the existing App Service target and deployment permissions.
- [x] Confirm recovery artefacts and preserve existing backend binaries.

## Functional verification

The user approved this UI-only live release and previously requested no local
preview. The Node 24 build and all 35 frontend tests passed, including the
recorded 11,202/1,642-token calculation, unpriced unknown and inconsistent
traces, and Replay. Pre-release authenticated readiness returned 200, and
the App Service served the prior JavaScript bundle.

## 7. Validation Proof

On 19 November 2026, Azure Policy reported nine non-compliant findings
on the existing App Service, SQL server, Key Vault and virtual network: two
with the `audit` effect and seven with the `auditIfNotExists` effect.
These include missing App Service resource logs, SQL auditing and threat
detection, Key Vault logging, secret expiry and deletion protection, and
network routing through Azure Firewall. Azure Resource Manager confirmed
inherited waiver `54701118ab8f5ff29d0b1632`, created at 11:21:53 UTC for
`MCAPSGovAuditPolicies`. Its scope and assignment cover two SQL findings.
Azure Resource Manager also confirmed resource-group exemption
`e360acef6d30576aa24c8066`, created at 11:25:21 UTC for
`Azure_Security_Baseline`. Neither exemption restricts initiative members
or has an expiry; together their scopes and assignments cover all nine
findings. At 11:28:44 UTC, an ARM `atScope()` exemption lookup matched
every Policy Insights finding by assignment, scope and effective date.
The reported audit evaluations predate the exemptions; a resource-group
reevaluation was requested.

On 19 November 2026 the Azure CLI recipe's `validate-deployment.ps1` helper
passed CLI, authentication, Bicep build, ARM validation and informational
what-if against the existing Fabric footprint. No ARM template will be
applied. `az webapp show` confirmed the existing Sweden Central Linux
App Service on `DOTNETCORE|8.0`. With Node 24.22.3, `npm test` passed all
35 tests and `npm run build` reproduced the staged frontend byte-for-byte.
The UI package does not change identities, data access, or
resource-scoped RBAC in `infra\modules\role-assignments.bicep`; an ARM
permissions lookup confirmed the operator can deploy to this web app.
Authenticated readiness and workspace returned 200; the six case IDs,
statuses and versions and the 50-medicine release
`sg-6f0205ada0c919ca62c86bc7` were recorded for post-release comparison.

The existing model deployment is `gpt-5.4-mini` version `2026-03-17` on the
`DataZoneStandard` SKU. A release package was staged at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\ai-cost-package\api.zip`
with SHA-256
`AFB86B7F300FF730D7A5F8A785F0248CCCB15A6C6C5027058EC563F993194F86`.
All 90 backend files match the prior package. The package has not been
changed since verification.

## Hosted result

App Service OneDeploy `1cc03570-c1b6-47d4-9a4e-0998fc7f64e3` completed
successfully at 11:30:26 UTC. The live site served `index-BUUMBNzU.js` and
the saved Warfarin investigation showed **NOK 0.16**, dated retail rates,
the uncached-input assumption and the recorded token breakdown.
Authenticated readiness and workspace returned 200. All six case IDs,
statuses and versions and the 50-medicine dataset release matched the
pre-release checks. The web app identity retained its Key Vault,
storage and Azure OpenAI roles. No infrastructure, app settings, roles,
Functions, Fabric data or schedules were changed by the deployment. No
new model investigation was run. The prior web package remains available
for rollback.

---

# SupplyGuard leadership demo revision - 19 November 2026

Status: Published and verified in the live app

Publication source hash: 38004d79ac44f3e8717e4fc671624adce9014c1aec59391becab5ea4746fbaef

The release owner approved the existing Sweden Central target and the
deterministic forecast with AI explanation and read-only supplier research.

Scope: update the existing Sweden Central SupplyGuard Web App and Fabric
workspace in `rg-supplyguard-dev-def4`; reuse the existing Function App and
Azure OpenAI deployment. No new resource, local preview, refresh schedule,
provider migration or governance change. Preserve prior releases and saved
cases. Build release artefacts and verify the experience in the hosted app.

1. Publish a new immutable synthetic baseline with high opening stock, visible
   consumption between discrete deliveries, and exactly four medicines with a
   first projected shortfall after week five and by week 26. Spread the four
   gaps across the outlook. Reconcile scheduled receipts and forecast balances
   in the serving data and Fabric tables before promotion.
2. Label planned-delivery jumps and the first shortfall and link the four
   review items directly to their outlook and investigation. Make the five
   AI Agents cards read as concise actions and outcomes, with recorded tool
   and model evidence available on demand. Do not mark a step as completed
   unless that run actually records it.
3. Use a single live synthetic lead case. The existing model can explain the
   numerical forecast and independently use read-only tools to find supplier
   evidence; eligibility, quantities and premium approval stay in code. If
   the owner requires the AI to influence the numerical forecast, first agree
   a bounded model decision over validated demand scenarios, with its choice
   recorded separately from the baseline. Do not equate explanation with
   forecast generation.
4. Show the eligible quote, delivery lead time and GBP premium before the
   case decision. Leave the lead case at human approval for the presenter;
   no real purchase or external message. Use one metered hosted investigation
   to verify genuine per-role outputs and supplier-tool evidence.
5. Verify the four review rows, 26-week chart, lead case and Web App
   readiness in the hosted environment. Use the existing Fabric publication
   and rollback artefacts; confirm both billing switches before running
   Fabric. Keep the existing backend unless an explicitly approved change
   requires republishing its code.

## All validation checks pass

- [x] Core Azure CLI validation: CLI, authentication, template build,
  validation and what-if for the existing Fabric footprint. No template apply.
- [x] Docker build: not applicable (App Service hosts the .NET package).
- [x] Azure Policy validation against the existing target.
- [x] Build verification: Node 24 browser assets, existing .NET runtime,
  and synthetic forecast and receipt invariants.
- [x] Verify existing role assignments; no new roles.

## 7. Validation Proof

The approved subscription and tenant were confirmed. App Service was running
on the existing Linux .NET 8 stack, and the Fabric F2 was active.
Node is a build-time dependency only; no Node process is deployed.
Node 24.22.3 built the browser assets successfully; 33 frontend tests and
16 Fabric generator tests passed. Full generation for 19 November matched
the four expected first gaps (weeks 8, 13, 18 and 23).
The Web App package reused the deployed backend binaries.

The shared ARM validation helper passed with the existing parameter file.
What-if showed 0 create, 2 modify and 3 delete; it was informational only.
No ARM template will be applied. Applicable Azure Policy assignments were
reviewed; there is no resource creation or policy/configuration change.
The existing publisher role is Blob Data Contributor at container scope.
Both notebooks were idle and the baseline had no enabled schedule. The
current notebook definition was backed up (SHA-256
`d2d8c73e7b9ede8193d4a4efb116a0de2ad4e1ae3ad1deea699c66e7bf4bf2c2`).
The Fabric portal showed both Capacity Overage and Spark on-demand billing Off.

## Hosted result

App Service deployment `49b55dae-85ed-4bc3-90c7-3a2d29b7551d` served the
verified leadership bundle. Fabric pilot `fa0718d6-b9d2-4e8f-ad78-8d820b72d6e6`
and full run `74431808-9935-451c-9887-ae94afef6ff4` completed. The
authenticated workspace served `sg-6f0205ada0c919ca62c86bc7` (SHA-256
`1b1104c3f51ed8630d9614fe71bcadcd5079770683c3bf0334263239c1187b68`),
with 50 medicines in stock and the four expected first gaps. The five
prior cases were unchanged. Fabric remained active and Functions was not redeployed.

Warfarin case `8b7892a936de417dac695b1e0e43d972` recorded all five Azure
OpenAI specialist outputs, seven model calls and six read-only supplier-tool
calls. The hosted outlook showed Fictional supplier 01, 7,080 units,
five-day lead time, £13 versus £10 per unit (£21,240 extra). The proposal
was left pending human approval, without a receipt. The saved trace does
not expire with the decision window, which ends at 14:49 UTC on 19 November.

---

# SupplyGuard six-month dataset publication - 19 November 2026

Status: Published and verified in the live app

Publication source hash: 4cc963f693c44448a13b68470213e56d14e475d08504d18084c6ead370038f86

## Publication result

The full Fabric job `7a5c62fe-afef-4d8e-b6c2-5c6ed586614d` completed on
19 November 2026 at 10:06:58 UTC. It verified all 16 SQL tables, the stock
and demand aggregates, and the private serving payload before promoting
release `sg-3e986be86919e1ab75daae46`. Its SHA-256
`6abcb192311c64d341ade281174ef4bdfca42a7fd38e43929244299358d6d0e7`
matched the authenticated workspace response. The reconciled manifest is in
the session's `files\outlook-publication-20261119` directory.

The live dashboard showed 50 medicines in stock and eight first gaps across
the three windows (1/4/3), with none in the first five weeks. The five
existing case versions and statuses were unchanged. Readiness and chat
discovery returned 200; no model inference or workflow run was started.
Fabric remained Active. The web and Functions packages were unchanged and
no schedule was created.

The owner requested the pending synthetic data update on the live app. Publish
one pilot and one full run of the existing baseline notebook using the
existing-only Azure CLI/Fabric recipe, preserving the already active F2.
Do not apply infrastructure, redeploy either app, change identities or
networks, run inference, or create a recurring refresh schedule.

Subscription `837e8181-490b-4b26-88de-1e3a895924e0`, resource group
`rg-supplyguard-dev-def4`, Sweden Central; existing capacity `fabsgdevdef4`,
workspace `20eee20c-3de0-4ff4-9e49-fa97788979cf`, Lakehouse
`f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2` and baseline notebook
`104326f7-54e8-4bd5-8e79-f8cc78375884`. Keep the prior immutable
release `sg-a7f878db29368ed6475f3907` and notebook definition. The full run
must pass the outlook gate and reconcile SQL counts and stock/demand before
the notebook conditionally promotes the private serving pointer. Stop on
failed or uncertain jobs; reconcile them by ID rather than resubmitting.

## All validation checks pass

- [x] Core Azure CLI validation: installed, authenticated, Fabric Bicep
  compiles, ARM validation and what-if completed. No template will be applied.
- [x] Docker and deployed Node.js runtime checks: not applicable. Only
  the Python notebook definition and synthetic dataset change.
- [x] Azure Policy: nine existing audit findings; none applies to a
  changed ARM resource. This publication makes no ARM infrastructure changes.
- [x] Offline publisher checks and full current-date generation passed:
  16 tables, 50 in-stock medicines, eight first gaps (1/4/3), none in the
  first five weeks, and viable premium alternatives.
- [x] Existing F2 Active; correct workspace and bounded Small Spark pool;
  both notebooks idle. Private endpoint approved; no enabled baseline schedule.
- [x] Publication operator's existing Blob Data Contributor role is scoped to
  the private, keyless serving container. No new role. Both optional billing
  switches are Off.
- [x] Backed up the existing production baseline notebook definition.

## Section 7: Validation Proof

19 November 2026 UTC: the shared `validate-deployment.ps1` helper returned
`OVERALL: PASS` for `infra\fabric.bicep`; its what-if was informational only.
`Test-FabricOrchestration.ps1`, the focused `outlook_demo` test and full
`generate`/`validate_outlook_demo` passed. The Fabric admin portal showed
capacity overage Off and Apache Spark on-demand billing Off at 09:39 UTC.
`baseline-definition-before.json` SHA-256:
`503730b5eaa5dcb943e77e587a38ab938aa097bf1dd297d2ba641422dfe3e147`.
Evidence is in the session's `files\outlook-publication-20261119` directory.
The Web App liveness check returned 200; the active web and Functions
deployments remain unchanged. Authenticated post-publication verification
is separate from validation.

---

# SupplyGuard existing-backend release - 18 November 2026

Status: Application packages deployed; live workspace recovered

The owner authorised a direct package update on the existing apps. The
formal release workflow did not reach `Validated`. No infrastructure, policy,
identity, network or Durable provider changes were made. The Fabric notebook
and serving pointer are a separate publication, not part of these packages.

## Live deployment and verification

- Web deployment `3d8aafac-d097-408b-9a46-9af48856d442` became active at
  20:20:58 UTC. The live JavaScript bundle matched the deployed ZIP by SHA-256.
- Functions deployment `66fc0fca-cd03-4724-aa4f-58c41b059194` became active at
  20:21:59 UTC. Azure listed all six expected functions. The existing app
  retained its Azure Storage task hub. No end-to-end workflow was run.
- App Service returned 502s after deployment. Its worker logs show an
  unhandled Azure SQL login-phase connection error during startup at
  20:23 UTC; the prior web package showed the same symptom earlier that day.
  The worker successfully restarted at 20:26 UTC without intervention.
  The underlying reason for the intermittent SQL login failure is not known.
- After recovery, `/healthz`, authenticated `/readyz` and authenticated
  `/api/workspace` returned 200. The workspace listed 50 medicines and five
  cases; Medicine outlook and AI agents opened. Readiness does not call the
  model or exercise the Durable workflow. No rollback or metered investigation
  was performed.
- The workspace still serves `sg-a7f878db29368ed6475f3907`, not the locally
  generated all-in-stock scenario. The existing F2 capacity was Active when
  checked; the current publication validation and billing checks still need
  to be completed. No Fabric execution, pointer change or schedule change
  was performed.

After the Scheduler planning findings below, the owner chose to try validating the release on the existing
Azure Storage backend. Preserve the existing Function App, task hub and
workflow histories; do not provision or switch to Scheduler under this
decision. A successful validation exception is not assumed.

Publication source hash: 4cc963f693c44448a13b68470213e56d14e475d08504d18084c6ead370038f86

**Release gate distinction:** the Azure Validate AZCLI recipe does not itself
state a Scheduler requirement, but the separate Azure Deploy service-specific
checklist mandates it when the release includes Durable Functions. Azure
supports the existing Storage backend and no Azure deployment denial has
been observed. The existing Audit and AuditIfNotExists findings are a
validation concern, not Deny effects. The owner's request is to publish the
local changes to existing resources, not to remediate the environment or
migrate the workflow. Do not treat either finding as permission to change
production infrastructure, policy, or the backend.

The requested outcome includes both the redesigned application and the
six-month synthetic Fabric outlook. The owner approved the existing-app
deployment and accepted the unverified Functions package recovery risk.
Full workflow compatibility and rollback remain unverified. Local Fabric
preparation is complete; publication and immutable release verification
remain open.

## Local preparation and evidence

- The notebook now selects the future-risk variant and checks full-release
  acceptance before writing its Delta tables. Publisher and schedule scripts
  include the variant marker in their source hash, so an otherwise identical
  baseline has a different release identity. The existing conditional pointer,
  SQL and manifest verification have not been weakened.
- The full 18 November synthetic generation produced 50 medicines and eight
  first gaps distributed 2/3/3 across the three outlook windows; the validator
  accepted it and rejected missing stock or a missing premium supplier.
  Publisher and scheduling scripts parsed successfully. These are local
  checks, not a Fabric execution or proof of a production release.
- The existing-backend API and Functions Release builds succeeded using the
  already restored dependencies. Scheduler routing flags are not configured in
  the current production API. Optional local suites and another browser
  walkthrough were skipped at the owner's request; earlier UI evidence is
  recorded below. An actual cloud compatibility and data-preservation check
  remains necessary.
- Readiness here means the prepared changes may be assessed, not that any
  validation gate, live permission, rollback, private data inventory, data
  publication or deployment has been completed.

## Proposed release scope

Use the existing-resource Azure CLI release path in subscription
`ME-MngEnvMCAP246494-sagoudie-1` (`837e8181-490b-4b26-88de-1e3a895924e0`),
resource group `rg-supplyguard-dev-def4`, Sweden Central. Deploy the React
frontend and .NET API to `app-supplyguard-dev-def4`, and the compatible
.NET isolated Functions code to `func-supplyguard-dev-def4`, retaining its
`SupplyGuardHub` Azure Storage backend. Existing identities, roles, private
network boundaries, workflow history and business records remain in place.

No Azure resources are proposed: Scheduler, new Function App, quota changes,
network changes and additional role assignments are out of scope. Existing B1,
Flex and Fabric F2 consumption continues. Fabric publication runs on the
existing bounded F2 Spark pool and can incur compute charges; genuine model
investigations incur Azure OpenAI charges. The previous observed F2 base
estimate was approximately £0.29/hour, not a quoted total for publication.
Confirm the live capacity state, billing controls and cost policy before
publication. Preserve any pre-existing schedule; do not create or enable a
new one.

Preparation, subject to approval of this plan:

1. Make the full Fabric notebook generate the same future-risk variant as the
   local demo. Bind the variant to the hashed publication source and release
   identity, keep prior releases immutable, preserve SQL and manifest checks,
   and retain conditional pointer promotion. Ensure any future refresh uses
   the same selected variant without enabling a new schedule.
2. Verify release builds and required compatibility checks without running
   optional local tests. Check that the existing Function provider and hub
   remain unchanged, old in-flight completions/decisions can be handled,
   SQL schema changes are backwards-compatible, and the published variant
   meets the actual 50-medicine, eight-gap, no-first-month and premium quote
   requirements. Resolve failures rather than marking them passed.
3. Inventory and protect the existing dataset, cases, approval and outbox
   state and deployment configuration. Retain the captured web snapshot and
   acknowledge that the current Functions package is not independently
   backed up; the owner accepted that specific risk. No Storage history or
   business record is discarded or reset.
4. Finalise the exact release and publication source hashes, obtain current
   required validation evidence, and resolve the Durable Scheduler checklist
   for this existing backend. Do not mark the release validated if the
   workflow requires Scheduler or any other check fails. The Azure platform
   supports Azure Storage; that does not by itself prove this workflow will
   accept the release.
5. Before any live action, present the exact package/data scope, expected
   restart, costs and recovery limitations for explicit approval. Deploy via
   the validated release procedure, publish the verified synthetic Fabric
   release using its existing conditional controls, and check live health,
   release identity, all forecast criteria and preserved records. Retain
   prior releases for a guarded, separately reviewed pointer rollback.
6. Only run a bounded hosted investigation after explicit approval of the
   persisted case and metered model calls. Report actual recorded specialist
   outputs and sourcing-tool use; Replay alone is not model evidence.

## Read-only infrastructure evidence

On 18 November 2026 the required application client IDs and audiences were
read from the current applications' non-secret authentication configuration.
Subscription-scope ARM validation of `infra\main.bicep` then returned
`Succeeded`. A `ResourceIdOnly` what-if returned 63 `Deploy`, 19 `Ignore` and
9 `Unsupported`; `Deploy` at that detail level is not proof of actual change
and unsupported results remain unresolved. No infrastructure deployment is
proposed or authorised. These results validate neither the application nor the
Fabric publication and are not a successful `azure-validate` release.

## All validation checks pass

- [x] 1. Core Validation (CLI, auth, build, validate, what-if) — ran the
  AZCLI `validate-deployment` script at subscription scope. See the important
  correction to its change counts below; infrastructure is not being applied.
- [x] 2. Docker Build (if containerized) — not applicable to these existing
  App Service and Functions packages.
- [ ] 3. Azure Policy Validation — nine current non-compliance findings across
  four resources must be resolved or an applicable formal exemption verified.
- [ ] Build verification for the complete current application release.
- [ ] Static role verification and Node.js runtime applicability.
- [ ] Record the exact current validation proof and resolve all failures.
- [ ] Verify backward compatibility and deployment/data recovery gates;
  validate the publication source and obtain separate live-action approval.

## Section 7: Validation Proof

- The AZCLI core helper returned `OVERALL: PASS` with the full verified
  non-secret parameter set. Its text parser reported 14 creations, 70
  modifications and 84 deletions, but an independent machine-readable
  `FullResourcePayloads` what-if returned 42 resource `Modify`, 21 `NoChange`,
  19 `Ignore`, nine `Unsupported`, and **zero resource Delete or Create**.
  The helper appears to count property-diff lines as resources. The nine
  unsupported results and modification details have not been assessed for
  an infrastructure deployment; none is proposed or authorised.
- Policy Insights reports nine non-compliant evaluation rows for four
  existing resources, all Audit or AuditIfNotExists rather than Deny:
  Key Vault (secret expiry, diagnostic logs, deletion protection), App
  Service (resource logs), SQL server (auditing, threat detection and
  vulnerability findings), and virtual network (the preview firewall route
  policy). These are current findings, not evidence that the planned
  code-only deployment would be denied. The validation recipe nevertheless
  requires policy issues to be resolved before release. Do not silently
  alter shared security, routing, diagnostics or create policy exemptions.
- The inherited policy named `Block Azure RM Resource Creation` was read:
  its deny rule applies to listed Classic resource types under the specified
  tag condition. No new resource creation is planned.
- Frontend assets are built into the .NET website; neither deployed app uses
  a Node.js server runtime. Both targets are .NET 8; the owner accepted its
  out-of-support risk temporarily, but that is not runtime support.
- Static Bicep review shows resource-scoped Key Vault, Blob, Queue, Table and
  Azure OpenAI roles for the API and Function identities. This does not prove
  live assignments or effective access.
- The validation workflow remains at its recipe-validation step. The policy,
  compatibility and data recovery gates are unresolved. No successful
  release validation, Fabric publication or deployment has been claimed.

---

# Historical planning: single-app Scheduler migration - 18 November 2026

Historical status: Draft — planning only. The owner selected preparation of a migration
using the existing Function App, a new Durable Task Scheduler and private
networking, with new investigations paused until existing workflows finish.
This is not approval of a completed plan or authorisation to provision or
interrupt service.

**Planning finding:** Microsoft states that histories cannot be migrated
between Durable providers and advises creating a new app when changing
provider. The published guidance does not establish that switching this same
host after draining is a supported alternative. Do not characterise the
single-host cutover as supported or execute it without resolving that question.
The owner previously declined a second Function App. See
[storage providers](https://learn.microsoft.com/azure/durable-task/common/durable-task-storage-providers).

Target: subscription `837e8181-490b-4b26-88de-1e3a895924e0`, resource group
`rg-supplyguard-dev-def4`, Sweden Central. Reuse
`func-supplyguard-dev-def4`; do not create a second Function App. Preserve
the current Azure Storage task hub and historical data. Existing orchestration
histories cannot be migrated to Scheduler.

Planning must establish a reliable drain and inventory of active workflows,
an enforceable start pause, exact private Scheduler networking and roles,
cost and quota, same-host package/configuration cutover and rollback,
validation, and a production Fabric publication for the synthetic outlook.
The local scenario is not a production release. The owner accepted the risk
of lacking an independently verified current Function package, but safe
workflow draining and recovery still require proof.

## Single-host preparation findings and release gates

- The provider is registered and lists Sweden Central. A read-only
  subscription-wide Scheduler resource listing returned no schedulers.
  Published Consumption limits are ten schedulers per region per subscription
  and five hubs per scheduler, but that is not proof of provisioning
  availability, sufficient networking capacity or permission to create roles.
  The existing Function App is running. No Scheduler was provisioned.
- The standalone private Scheduler module was drafted for a different
  side-by-side design; it is not an approved or validated deployment entry
  point. The current Function App has a system-assigned identity. Confirm the
  selected endpoint subnet, private DNS zone and link, name availability,
  permissions and role scope, plus private connectivity from that host.
- The local API has no general investigation-start maintenance switch.
  `ScenarioRunner:Enabled` gates new scenarios, but does not stop case
  investigations or prove all queued dispatches have drained. A safe pause
  must block every new start and retry atomically while allowing existing
  callbacks, decisions and cleanup. It requires a separately validated,
  backwards-compatible release or another proven mechanism.
- Establish an authoritative complete inventory of the Storage task hub's
  running, pending, suspended and other non-terminal instances; correlate
  pending outbox messages, investigation decisions, scenarios and Fabric
  capacity cleanup. The present operator environment cannot read the private
  workflow storage directly, and no complete read-only inventory has been
  demonstrated. Do not infer completion from an empty UI, elapsed time or
  application logs. Do not terminate workflows to manufacture a drain.
- Existing investigations can await approval for four hours; a scenario
  workflow can poll for up to 24 hours and may need manual cleanup. The drain
  has no guaranteed duration. Do not switch provider until every old workflow,
  outstanding signal and owned cleanup is resolved and verified.
- Rollback must preserve both backends: after any Scheduler-owned work starts,
  restoring the Storage host alone cannot process that new history. Pause and
  drain/reconcile Scheduler work before reverting, keep both histories, and
  restore verified application configuration and code. Neither the Scheduler
  package nor these steps have been validated as a safe single-host rollback.
- The current source's Fabric notebook still invokes the baseline generator.
  Implement and validate an immutable, variant-bound production publication
  and scheduled refresh before claiming the 50-medicine mixed outlook is live.
  Preserve the previous release, SQL/manifest checks and conditional pointer.
- On 18 November 2026 the Azure retail pricing API returned £0.0029 per
  Consumption action and £0.6695 per Dedicated capacity-unit hour for Sweden
  Central. Retail estimates exclude tax, discounts, compute, networking,
  Fabric and model calls. The current scenario workflow polls every 20 seconds
  for up to 24 hours; three illustrative actions per poll would be roughly
  12,960 actions, or £37.58 per full-day run on Consumption, before retries.
  This is an estimate, not a measured bill. Confirm workload counts and the
  subscription's actual pricing before a spending decision. See
  [Scheduler billing](https://learn.microsoft.com/azure/durable-task/scheduler/durable-task-scheduler-billing).
- ARM validation and what-if remain incomplete; the required application
  registration values must be resolved from authorised configuration without
  exposing credentials. The earlier web snapshot is not the original package
  and the exact existing Function package remains unverified.

Do not mark this plan approved or Ready for Validation, change production, or
claim a working migration while these gates are unresolved. Reassess the
deployment approach with the owner in light of the documented provider
guidance. The Azure Storage provider remains supported by Azure, although
whether the deployment workflow accepts a release without Scheduler has not
been established.

The following sections are the earlier side-by-side/code-only proposals and
evidence. They are historical and do not authorise the new single-app plan.

---

# SupplyGuard Durable backend migration and recovery - 18 November 2026

Status: Blocked — existing Function App only; required Durable Task Scheduler
validation is unresolved. The owner
approved deploying the redesigned web/API and compatible Functions code to the
existing apps, keeping the legacy Function App and its Azure Storage Durable
backend in place. No new Function App or workflow backend migration is in this
scope. The owner accepts the residual risk that the exact original Functions
package has no independently verified backup. This is not deployment approval in place of the required validation.

The deployment checklist's Durable Task Scheduler requirement remains
unresolved for this existing Azure Storage-backed app; validation must decide
whether this release can proceed without changing the existing backend. Do not
bypass a failed mandatory gate. No infrastructure, app settings, roles,
workflow history, Fabric release or paid inference may be changed under this
code-only approval. The mixed-horizon outlook fixture is local-only; the Fabric
notebook still uses the baseline generator.

On 18 November 2026 the owner requested rapid production deployment and
explicitly confirmed the existing Function App route after being told its
current package has no independently verified backup. The live web files have
since been captured as recorded in Recovery and rollback below. This approval
does not convert the local synthetic fixture into a Fabric publication or
approve a paid live investigation.
On 18 November 2026 the owner declined the prepared side-by-side Scheduler and
new-Function-App design and confirmed that only the existing Function App is
in scope. Keep its Azure Storage backend; do not provision new Azure resources
or switch backend. The mandatory Scheduler validation therefore remains a
release blocker, not a risk the code deployment can waive.

## Synthetic outlook publication scope

The production Fabric notebook calls `generate(config)` without the local
`outlook_demo` option. Publishing the local fixture directly would bypass the
Fabric SQL, manifest, hash and release-pointer checks and would not make
scheduled refreshes reproduce the desired outlook.

The release plan must therefore include a Fabric-generated full outlook
scenario, not just a website deployment. Its variant must be included in the
source identity (the local fixture salts the source hash for this reason),
with immutable release IDs and the existing SQL/manifest verification and
conditional pointer update preserved. Existing releases and evidence remain
available. Scheduled refresh behaviour and a guarded rollback to the previous
pointer must be specified before publication. Verify all 50 medicines are in
stock, eight have a first projected gap after week five and within 26 weeks,
and those gaps are spread across the three displayed windows; each gap needs
a viable higher-price quote and explicit human approval. These are release
acceptance criteria, not evidence that production currently meets them.

The owner requested a separate plan to unblock the AI demonstration release.
Preserve the existing Azure Storage workflow and business data while assessing a
side-by-side Durable Task Scheduler deployment and recovery. The earlier
approval covered local preparation only; the later production request is
recorded above. This draft does not approve specific resource, settings, role
or paid inference changes.

Local preparation: the API can accept an old Function result with no
specialist trace without inventing one, while retaining deterministic
validation. Case workflow starts and decision outbox messages route by
persisted backend ownership; callbacks require the matching tenant and
Function managed identity, then check the recorded case, start version and
instance ID. New Scheduler starts default off and require both
`Workflow:SchedulerEnabled` and `Workflow:SchedulerOwnershipReconciled`, plus
the configured Scheduler identity and HTTPS endpoint/audience. While Scheduler
is enabled, unmapped historical case callbacks, decision events, outbox
messages and scenario state fail closed instead of being assigned to a host.
The .NET suite passed 103 tests in Release configuration.
An isolated Scheduler Function project builds with a short output path. The
normal build can include it using `-SchedulerArtifactsPath`, and CI is
configured to do so. A session-local .NET 10 SDK compiled the project without
the previous analyzer warning; it still targets the unsupported .NET 8 runtime,
so this is not a runtime upgrade. The owner chose to retain .NET 8 temporarily
and explicitly accepted the unsupported-runtime risk; this decision does not
authorise provisioning or deployment. A supported-runtime upgrade remains
necessary. Functions Core Tools 4.16.1 is
installed in session-local storage. In an isolated local test, the Function
host connected to the Scheduler emulator and Azurite, rejected an
unauthenticated request and accepted a synthetic scenario start twice without
creating a second instance. The scenario orchestrator reached its activity;
the activity deliberately failed on a non-HTTPS placeholder callback, so this
is not an end-to-end success or evidence of live AI. A separate synthetic
investigation also reached `BeginAnalysis`, with its identity and API
endpoints deliberately pointed at an unreachable local address; it did not
call the model. The emulator's `default` task hub required a local override
of the `host.json` hub name: the hub name and connection string must match.
The test host and both test containers were stopped afterwards.
New SQL-backed case starts now persist a legacy owner alongside the case and
outbox event in one transaction. Dispatch and versioned callbacks reject recorded ownership for another case or
a non-legacy backend; dispatch also verifies the recorded start version and
instance ID before sending a mapped event. Pre-existing unmapped messages and
callbacks retain the legacy path only while Scheduler routing is disabled.
New scenarios record backend ownership in their state; dispatch, recovery,
cancellation and advancement route by that owner and reject callbacks from the
other host. Historical scenario states without that field use legacy only
while Scheduler is disabled. Local results: SQL ownership 5/5, Azurite scenario
ownership 18/18, and .NET 103 passed with 2 service-dependent integration tests
skipped. The legacy Functions and Scheduler Functions both build; the Scheduler
build has zero warnings and errors. No historical owners have been backfilled
and this does not enable Scheduler routing. Historical ownership
reconciliation, the full side-by-side infrastructure and end-to-end Scheduler
validation remain incomplete.
Decision writes now verify the proposal's investigation ID and, when an
owner exists, lock and check that owner in the same SQL transaction as the
case and outbox write. A scheduler-owned or mismatched instance fails without
recording the decision. Unmapped historical decisions use the legacy path only
while Scheduler routing is disabled; dual-backend operation requires the
recorded owner and matching Function identity.
`infra\modules\durable-scheduler-private.bicep` is a standalone draft for a
private-only Consumption scheduler, its task hub, private endpoint and
task-hub-scoped identity role. It compiles locally but is not connected to a
deployment entry point and has not been validated or provisioned in Azure.
The DNS zone name and existing zone link still need authoritative
verification; the draft requires an explicitly supplied verified zone ID.
It does not create the Function App, host storage or deployment container.
The [scheduler resource schema](https://learn.microsoft.com/azure/templates/microsoft.durabletask/2026-02-01/schedulers)
defines disabled public access, and the [managed identity guidance](https://learn.microsoft.com/azure/durable-task/scheduler/durable-task-scheduler-identity)
recommends task-hub scope. Local compilation does not establish regional API
availability, actual networking or role effectiveness.
Scenario advancement now reads the state blob's entity tag (ETag) after taking
the capacity lease, requires the run ID and recorded backend to remain
unchanged, and uses conditional writes. A concurrent change fails closed
instead of allowing a stale worker to overwrite it. An Azurite test verifies
the conditional write and ownership conflict locally. This is not a
cross-host ownership protocol: every host must use the same lease and
conditional-write rules before a second backend is enabled.
The repeatable local blob check is
`scripts\Test-ScenarioOwnershipAzurite.ps1`; it runs only against a disposable
loopback-bound Azurite container and requires a restored .NET test project.
The repeatable local database check is `scripts\Test-WorkflowOwnershipSql.ps1`;
it requires explicit SQL Server Developer licence acceptance, a restored
.NET test project and Docker. It binds only to loopback and removes its
disposable container and synthetic database after the test.
The expiry callback now checks an explicitly supplied workflow version against
the current proposal. For a versionless callback it derives the current
proposal's start version and checks any recorded legacy owner, but cannot
prove which historical workflow sent it. Versionless legacy callbacks remain
accepted only while Scheduler routing is disabled; dual-backend operation
requires ownership reconciliation and a versioned callback.

## Objective and decision

Make the locally implemented five-specialist AI demonstration releasable
without losing cases, approvals, scenario runs or their workflow histories.
This is an existing-app modernisation in subscription
`ME-MngEnvMCAP246494-sagoudie-1` (`837e8181-490b-4b26-88de-1e3a895924e0`),
tenant `b1687307-eff6-4c06-98a5-b11dd5b1c503`, resource group
`rg-supplyguard-dev-def4`, Sweden Central. The target was established for
the earlier application release; no new target or work has been approved.

**Selected approach:** use a second Function App with Durable Task Scheduler
(DTS), while the existing Storage-backed Function App remains responsible for
its own in-flight instances. Add explicit, durable per-instance routing before
starting anything on the new backend. This is more work than a global endpoint
switch, but avoids deliberately stopping new investigations for the duration
of outstanding workflows. Consumption is the cost-oriented demo option for
low activity; Dedicated with three capacity units is the high-availability
alternative. The owner selected Consumption for planning, not provisioning.
Measure scenario polling costs before approving production use.

The owner selected retaining the unchanged legacy host as the fallback rather
than opening its storage for package recovery. This is a rollback route, not
an independent backup: if the legacy host or its package is lost or corrupted,
the exact package cannot currently be restored. The owner has explicitly
accepted that residual risk for the unchanged legacy host.

Azure Storage remains a supported Durable Functions provider; it is not an
Azure platform error. The present deployment checklist requires DTS for this
release. Microsoft states that orchestration data cannot be migrated between
providers: existing instances must finish on their original backend, and their
history must remain there. SQL business records and Durable history are
different stores and must both be retained.

## Architecture and proposed resources

Keep the existing B1 website/API, SQL database, evidence and source data,
Azure OpenAI deployment, Fabric capacity and legacy Function App. A new
system-assigned identity and existing private virtual network are proposed
for the new Functions host. The new host would use its own task hub and a
separate private StorageV2 account for Functions host/deployment needs.
The account is still required even though DTS, not Azure Storage, stores the
new Durable orchestration history.

| Resource or change | Proposed quantity | Purpose and constraint |
| --- | ---: | --- |
| DTS scheduler | 1 | Consumption for planning; provisioning requires separate approval. |
| DTS task hub | 1 | Separate history for the new host; never reuse it as a migration target for old instances. |
| Flex Consumption Function App and FC1 plan | 1 of each | New host alongside the old one; Flex permits only one app per plan. |
| StorageV2 account and deployment container | 1 of each | Private host storage and an independent package container. Do not share the legacy app's deployment container: publishing would overwrite its package. |
| Private endpoints | Up to 4 | One for DTS and provisionally Blob, Queue and Table for the new storage account; verify the exact host/network requirements. |
| Private DNS | Up to 1 new DTS zone and virtual-network link | Reuse existing storage zones/links where appropriate; verify DNS names, subnet space and policy. |
| System-assigned identity and scoped roles | 1 identity; exact assignments to be designed | DTS task-hub data access, Functions host/deployment storage, API callback and existing model access; grant only necessary permissions. |
| SQL change | Additive, backwards-compatible ownership mapping | Persist backend ownership with workflow instance and outbox records atomically; rehearse and approve separately. |

No separate Foundry agents are proposed: the five role-specific model steps
run inside the same Durable investigation. Reuse existing monitoring and
authentication where compatible. A smaller alternative may reuse the existing
host storage account with a **separate** deployment container, but only after
reviewing least-privilege access and isolation of the old task hub. Do not
silently widen storage roles or networking to make this work.

Private Link is supported for both scheduler SKUs. Provision and verify
private DNS, virtual-network routing, HTTPS/gRPC connectivity and managed
identity access; retain or strengthen existing public-access restrictions.
Do not use a public allow-all firewall rule, storage keys, publishing
passwords or an authentication bypass as a shortcut.

## Availability, limits and cost

- A read-only quota tool returned "No Limit" for the generic
  `Microsoft.Web/sites` and `Microsoft.DurableTask/schedulers` resource types.
  It did not report Flex Consumption regional capacity or scheduler SKU
  availability, so those checks remain unresolved.
- An isolated Azure CLI session for the target tenant lists Sweden Central
  for Flex Consumption. This establishes regional listing, not available
  subscription memory quota or capacity.
- The owner cannot obtain the actual quota figures and declined submitting
  an Azure Support request. The quota verification gate remains open.
- On 18 November 2026 the read-only Azure provider catalogue listed Sweden
  Central for schedulers. This does **not** establish that the chosen SKU,
  subscription, network policy or capacity can be provisioned.
- Microsoft documents a fixed Consumption limit of 10 schedulers per region
  per subscription and 5 task hubs per scheduler; Dedicated permits 25 hubs
  per scheduler. A new one-hub scheduler fits its documented hub limit.
  A target-subscription resource inventory returned no visible DTS schedulers
  in Sweden Central and did find the known Function App as a positive control.
  Access may limit visibility, so this is not proof of remaining quota.
  A separate Resource Graph count was discarded because its positive control
  did not find that Function App.
- On 18 November 2026 an authorised, isolated CLI sign-in confirmed the target
  subscription and tenant without changing the shared CLI default.
  `Microsoft.DurableTask` and `Microsoft.Quota` were `NotRegistered`;
  `Microsoft.Web`, `Microsoft.Storage` and `Microsoft.Network` were registered.
  The owner later approved registering `Microsoft.DurableTask` only. It
  reached `Registered` on 18 November 2026; the provider still listed
  Sweden Central. `Microsoft.Quota` remained `NotRegistered`. No scheduler,
  role assignment or deployment was created.
  DTS quota queries returned `BadRequest`; Web and Network quota queries
  returned `MissingRegistrationForResourceProvider` for `Microsoft.Quota`.
  These responses do not establish available quota.
- The service-specific Sweden Central read-only usage queries reported
  3/250 storage accounts, 9/65,536 private endpoints and 9/65,536 network
  interfaces. The proposed extra storage account and up to four endpoints
  would imply approximately 4/250 accounts and 13/65,536 of each network
  resource, subject to the final design and current usage. The existing
  endpoint subnet is `10.42.3.0/24` with nine reported private endpoints;
  the workflow account has Blob, Queue and Table private endpoints.
  Its read-only ARM properties reported public network access disabled,
  default network action Deny, no bypass, three private endpoint connections
  and one virtual-network rule. Verify subnet free addresses, reservations
  and policies separately.
- Actual Flex regional compute quota and usage, plus Web plan/site
  provisioning limits, remain unverified. The App Service regional usage API
  returned only `Total Regional VMs` at 0/11; it does not establish Flex quota.
  The existing Function App's read-only Flex Consumption Quota detector
  is available, but its API response only presents a Sweden Central region
  selection; the read-only diagnostic returned no quota values. AppLens
  could not access the tenant. Before execution, use the Azure portal's
  **Diagnose and solve problems > Flex Consumption Quota** tool and select
  Sweden Central, then verify the relevant Web limits and capacity.
  The owner reported being unable to access that quota tool. Microsoft
  Quota's documented supported providers do not establish Flex quota support,
  so registering it is not assumed to resolve this; an authorised operator
  or Microsoft support must provide the actual values.
  An additional read-only Azure quota tool query returned `0/0` labelled
  `No Limit` for generic `Microsoft.Web/sites` and `serverFarms`; it exposed
  no Flex regional compute value and is not evidence that quota is available.
  Microsoft's published defaults are not evidence of this subscription's
  actual limits. No quota increase or `Microsoft.Quota` registration is
  authorised.
- DTS currently limits each serialised orchestration input/output, activity
  input/output, external event and custom status to 1 MB, and a work-item
  completion request to 3.9 MB. Validate real bounded payload sizes and
  the 100-character instance ID limit before deployment.
- Consumption charges per dispatched action and retains scheduler history for
  at most 30 days; Dedicated charges per capacity unit and retains it for up
  to 90 days. Dedicated requires three units for high availability.
  Consumption is not the high-availability option; neither SKU guarantees
  end-to-end availability of the website, Fabric or external services.
  Keep the application evidence and approval ledger under their own retention
  policy rather than relying on scheduler history.
- On 18 November 2026 the Azure retail pricing API returned the following
  Sweden Central **GBP scheduler-only** rates. They are estimates, not the
  subscription's negotiated bill, and exclude tax and the other resources:

  | SKU | Retail rate | Illustrative scheduler cost |
  | --- | --- | --- |
  | Consumption | £0.0029 per dispatched action | £2.90 per 1,000 actions, or £2,900 per million. |
  | Dedicated | £0.6695 per capacity unit per hour | Three units for 730 hours: approximately £1,466/month. |

  At these rates, scheduler-only costs are approximately equal at 505,588
  Consumption actions per 730-hour month. This comparison does not account
  for Dedicated's high availability, workload variation, networking,
  compute or discounts. Confirm the final regional meter and negotiated
  price in the owner's Azure pricing calculator before a spending decision.
- Include extra Flex execution/GB-seconds, any always-ready baseline, four
  possible private endpoints and data processing, Storage, DNS/logging,
  temporary overlap with the old host and any Azure OpenAI calls. Existing
  SQL, B1 and Fabric charges continue. The scenario workflow polls every
  20 seconds for up to 24 hours: up to about 4,320 polls per run before
  retries. Illustratively, three billable actions per poll would be about
  12,960 actions, or £37.58 on Consumption for one full-day run, before
  start/termination overhead, retries, compute and other charges. Measure
  actual action counts; this is not a guaranteed per-run price. Free grants,
  actual rates and subscription discounts must not be assumed.
- Expect a brief website/API restart or transient failed requests when the
  compatible API is deployed; an exact interruption has not been measured.
  Old and new workflows can coexist rather than requiring a 24-hour blackout.
  Active scenario cleanup can take up to 24 hours, or longer if manual
  reconciliation is required; approvals can wait four hours. Agree a
  maintenance window and recovery criteria before release.
- **Runtime risk:** both current applications target .NET 8, whose support
  ended on 10 November 2026. A .NET 10 LTS upgrade is recommended but is
  not part of this approval. The owner accepted the unsupported-runtime risk
  temporarily; verify Functions package/runtime compatibility and applicable
  policy before any release, and plan a supported-runtime upgrade separately.
- The separate Fabric F2 availability problem remains: external governance
  can pause the capacity. DTS, an always-ready Function and App Service
  Always On do not override it. Do not add a restart loop or bypass governance.

## Safe cutover design

1. Recheck current app versions, active/failed/awaiting-approval cases,
   pending outbox entries, active scenario state and Fabric ownership,
   schema, identities and non-secret settings fingerprints. Capture the
   recovery artefacts described below. Take no action if ownership or data
   preservation cannot be demonstrated.
2. Implement and test a backwards-compatible API locally:
   transition: bind each workflow **instance**, not merely each case, to its
   backend. Atomically persist new case version, owner and outbox event in
   the same SQL transaction. Route retries and approval/rejection events
   using that immutable owner. Implemented and locally tested. Existing
   instances and pending messages remain on the legacy host; ambiguous,
   malformed or unmapped historical messages block cutover until reconciled
   rather than being guessed or discarded.
   The existing schema migration assigns `InstanceId = 'legacy'` to older
   outbox rows; those rows do not by themselves establish a unique instance
   and need reconciliation. Do not treat that literal as an ownership map.
3. Keep the start-selection feature on the legacy backend until all API
   workers and dispatchers run the compatible router. An old dispatcher cannot
   safely coexist with newly created DTS-bound outbox messages. Support both
   explicitly authorised Function identities, and verify that each callback
   matches its persisted instance owner, version and source fingerprint.
   Implemented and locally tested. Never broadly accept any identity from the
   tenant. Expiry callbacks with an explicit version reject a different
   proposal version. Versionless callbacks are legacy-only and blocked once
   Scheduler routing is enabled; reconcile them first.
4. Handle legacy completions deliberately: the new validation currently
   requires five recorded specialist outputs, whereas old in-flight Functions
   may return none. A narrowly authenticated legacy compatibility path must
   retain deterministic safety checks and label specialist activity
   unrecorded; it must not fabricate five outputs. New DTS runs remain subject
   to the full five-specialist validation.
5. Give scenarios equally durable backend ownership, including their
   `state.json`, recovery dispatch and callback/cleanup path. The current
   `ScenarioRunner` now persists and routes each run by backend, and verifies
   the callback identity against that owner. Implemented and locally tested.
   Historical states without an owner remain legacy-only while Scheduler
   routing is disabled; block dual-backend operation until those runs are
   reconciled.
6. Only after local tests, infrastructure validation, private connectivity,
   identity checks, API recovery and quota gates pass, deploy the new
   host and compatible API with new starts still disabled. Verify old
   callbacks and routing first; then explicitly switch **new** starts to DTS.
   Do not assume changing `Workflow:FunctionUrl` migrates existing instances.
7. Leave the old host and Storage task hub available until all legacy
   instances, timers, scenario cleanup and outbox events are terminal and
   reconciled. Preserve history and take a separate decision on retirement;
   never delete the old account or its data as part of this plan.
8. The deployment checklist's DTS requirement must be satisfied for the new
   deployment **and** safe temporary coexistence with the old Storage host
   must be accepted by the validation process. Do not assume the checklist
   permits coexistence or bypass a failed gate.

**Simpler alternative:** stop new investigations and scenario starts, allow
existing decisions and cleanup, then switch only once every legacy instance
and pending outbox message is terminal. This avoids a long-lived dual router,
but freezes those features for up to 24 hours or longer if cleanup is stuck;
it conflicts with the user's availability goal and needs explicit approval.

## Recovery and rollback

Before any release, obtain and verify the exact current web package; record
deployment IDs, SHA-256 hashes, contents and matching non-secret runtime
fingerprints. Capture settings/identity/network configuration securely,
including slot flags, without displaying secrets. Verify SQL backup/restore
capability and retain a consistent inventory of cases, approvals, pending
outbox and scenario ownership. A restore rehearsal must use an isolated
target and needs separate approval; never blindly restore live SQL over
subsequent user decisions.

Two local web package candidates exist in the session's
`files\non-expiring-snapshots-20261117` directory. `api-before.zip` hashes to
`bcddfe3e27b2a99187a0ab025da77e4c6dd8cad8d2055ae062c8e74218ec86c9`,
matching the recorded pre-release backup; `api-after.zip` hashes to
`28756176956fd00f9099b9838815e61e432684ff2ad78fcbec7c85826a5b6efd`.
Neither has been verified against the current live site after the subsequent
static wording release. Treat them as candidates, not an exact current
rollback package; capture or verify the actual current site before release.

On 18 November 2026, authenticated read-only Kudu export captured the live
web app's `site/wwwroot` as
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\production-web-current-wwwroot-20261118.zip`.
Its SHA-256 is
`51f6e8e63c8ec87bef425a9612c29e4fe45f01235d84a1f4226e16f92a563642`.
The archive opens and contains 111 entries including the API assembly and
frontend index; deployment `3b804698-ae34-4a16-97e8-483af98609f8` was active
before and after capture. This is a snapshot of deployed files, not proof of
the original deployment package or a rehearsed restore. Validate its
completeness and restoration procedure before treating it as a rollback.

For this side-by-side release, preserve the current Flex Function App, its
configuration, deployed package, storage and task hub untouched. Use a
separate new host and deployment container; verify that its deployment cannot
overwrite or alter the legacy host. Record the legacy host's non-secret
configuration and deployment identifiers, and demonstrate that compatible
API routing can return new work to that host without misrouting any DTS-owned
instances. Retaining a live host is not an independent backup and does not
recover its package after deletion or corruption. The current package remains
unverified; do not represent this as disaster recovery. The owner accepted
this residual risk while the legacy host remains untouched. If the legacy
host must be changed, redeployed or
removed, obtain and verify that package first and seek separate approval.

For Functions, use the app's configured `deploymentpackage` Blob container.
Microsoft documents that each Flex deployment overwrites the current package
and that this container is not deployment history. The previous read returned
403, so the current package is not verified. A subsequent read-only storage
metadata query also returned 403 (`AuthorizationFailure`); the response lists
missing data-plane RBAC, storage network/firewall restrictions, or
invalid/expired credentials as possible causes, and does not distinguish them.
The target-tenant CLI read then confirmed that public network access is
disabled, the default network action is Deny, and bypass is None. A Blob
listing was explicitly blocked by the storage network rules. Although the
account has private Blob, Queue and Table endpoints and a virtual-network
rule, this machine resolved the Blob hostname to public IP `57.150.59.97`,
not the private DNS address `10.42.3.11`. The Function App is VNet-integrated
to the `functions` subnet, so its private storage path is consistent with the
configured design; this external agent host is not on that network and has no
route to the private address. TCP 443 to the public address succeeds, but the
storage firewall denies the request. The read-only subscription VM inventory
found no existing VM that could provide an approved private-network recovery
path. The package remains inaccessible until such a path is available. The
Function App is Running, but that control-plane status does not recover its
package. From that network, use an
authorised target-tenant identity
with Blob data-plane read/list permissions, and an existing approved private
network path or authenticated private tunnel. Control-plane Reader alone
does not grant Blob data access. If a temporary, container-scoped Storage Blob
Data Reader assignment is necessary, obtain explicit approval before adding
or removing it. Do not turn on public storage access or use account keys.
The earlier archived package is not accepted as this release's rollback
without a new, explicit release-specific decision.

The current worktree has no `functions.zip`; its GitHub Actions workflow runs
builds and tests but does not publish or retain a deployment package. Older
deployment notes describe a direct `config-zip` upload from a different
workspace and cannot establish the bytes now mounted in Azure. Neither is an
acceptable substitute for recovering and hashing the exact current package.

Use the supported Flex package deployment mechanism for a future restore;
copying a ZIP directly into the container does not deploy it. Retain the
independently verified packages and settings snapshots securely.

- **Before any DTS start:** stop the release and restore the verified
  compatible web package if necessary; leave the legacy Function App and
  its storage untouched.
- **After DTS starts exist:** do not restore an API version that cannot route
  them. Disable new DTS starts, keep a known-good dual router, both Function
  identities and both backends available, and let existing DTS instances
  and messages drain. Route new work back to the legacy host only if the
  compatibility path is verified. If routing is broken, temporarily block
  affected writes and repair/reconcile; do not silently redirect decisions.
- Reconcile pending deliveries and callbacks, versions, approvals, scenario
  cleanup and hashes after either rollback. Preserve new SQL business state
  and both workflow histories; a backend rollback does not undo decisions.

## Verification and release gates

- Add focused tests for owner persistence and atomicity, old and new starts,
  retries/duplicates, mixed approvals, expiry, stale versions, restart and
  partial failures, cross-backend/identity rejection, scenario recovery
  and cleanup, and legacy output without invented specialist traces.
- Validate the .NET isolated DTS extension and `host.json` in an emulator
  before Azure deployment. The existing DurableTask extension is `1.2.2`,
  meeting Microsoft's documented minimum, but the additional Azure-managed
  package and exact compatible versions still need to be selected and tested.
  Validate private DNS, role propagation, managed-identity authentication,
  task-hub binding and payload sizes in the deployed environment.
- Confirm healthy website/API, old and new callbacks, unchanged historical
  case/approval/source fingerprints, no lost outbox events, scenario cleanup,
  and preserved access controls. Run `azure-validate` and resolve every gate
  before `azure-deploy`; this draft is not Ready for Validation.
- A new hosted synthetic investigation creates a persisted case and invokes
  metered Azure OpenAI. Obtain separate explicit approval for one bounded run.
  Only after it succeeds show the five actual recorded outputs and sourcing
  tool evidence; local Replay and older hosted runs do not prove this release.
- Beyond the completed `Microsoft.DurableTask` provider registration, no
  migration, provisioning, role changes, deployment, paid test, commit or
  push is authorised. Confirm separately whether the owner wants the
  existing work committed and pushed.

## Official references

- [Durable storage providers and migration limitation](https://learn.microsoft.com/azure/durable-task/common/durable-task-storage-providers)
- [Scheduler regions, limits and payload sizes](https://learn.microsoft.com/azure/durable-task/scheduler/durable-task-scheduler)
- [Scheduler billing](https://learn.microsoft.com/azure/durable-task/scheduler/durable-task-scheduler-billing) and [Azure Functions GBP pricing](https://azure.microsoft.com/en-gb/pricing/details/functions/)
- [Sweden Central Scheduler GBP retail meters](https://prices.azure.com/api/retail/prices?currencyCode=%27GBP%27&%24filter=armRegionName%20eq%20%27swedencentral%27%20and%20serviceName%20eq%20%27Durable%20Task%20Scheduler%27)
- [Scheduler private endpoints](https://learn.microsoft.com/azure/durable-task/scheduler/durable-task-scheduler-private-endpoints)
- [.NET isolated Scheduler quickstart](https://learn.microsoft.com/azure/durable-task/scheduler/quickstart-durable-task-scheduler)
- [Flex hosting limits and quota](https://learn.microsoft.com/azure/azure-functions/flex-consumption-plan) and [Flex deployment containers](https://learn.microsoft.com/azure/azure-functions/flex-consumption-how-to#configure-deployment-settings)
- [App Service regional usage API](https://learn.microsoft.com/rest/api/appservice/get-usages-in-location/list?view=rest-appservice-2024-11-01) and [resource provider registration](https://learn.microsoft.com/azure/azure-resource-manager/management/resource-providers-and-types)
- [Recover the current Flex package](https://learn.microsoft.com/azure/azure-functions/deployment-zip-push#download-your-function-app-files) and [Flex rollback](https://learn.microsoft.com/azure/azure-functions/functions-rollback-deployments)
- [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)

---

# SupplyGuard AI investigation demonstration - 18 November 2026

Status: Blocked before production deployment (existing-app plan approved)

## Project and requirements

Modify the existing demonstration application: publish the locally prepared UI and
specialist-investigation changes and make the recorded AI activity easy to show on
the website. Keep the existing Nordic design and colourful home cards. Explain that
the five specialist roles share one workflow, that deterministic rules retain
decision authority, and that Replay is not AI. Show only actually recorded model
and tool activity; do not fabricate results or per-step progress.

The target is the existing app in subscription
`ME-MngEnvMCAP246494-sagoudie-1` (`837e8181-490b-4b26-88de-1e3a895924e0`),
resource group `rg-supplyguard-dev-def4`, Sweden Central. The CLI default is a
different directory; target this subscription explicitly without changing the
shared default. The owner approved this existing target and code-only plan.

## Components and recipe

Use the existing-resource AZCLI application-release recipe: React frontend and
.NET 8 API on `app-supplyguard-dev-def4` (B1), and .NET 8 isolated Functions on
`func-supplyguard-dev-def4` (Flex Consumption). Retain the existing managed
identities, private networking, Azure OpenAI deployment, Fabric data, Azure Storage
workflow state, authentication, logging and Key Vault configuration. Do not apply
infrastructure templates, change resource settings, create resources or migrate
the Durable backend under this code-only plan.

Provisioning inventory: **zero new resources**; regional provisioning quotas are
not applicable to this application-only release. Existing service charges continue.
Live model inference is metered and is not included in this approval.

## Execution and release gates

1. Add a prominent, accessible AI demonstration route with a clear distinction
   between genuine persisted specialist traces, Replay and older unrecorded cases.
   Let the user explicitly initiate a synthetic case/run; disclose that it persists
   a case and may incur model charges. No inference starts merely by opening a page.
2. Review the model/tool and failure paths, preserving all deterministic safety
   controls; run focused .NET/frontend tests, builds and a local browser check.
3. Before release, inspect the exact live hosts, active work and existing data;
   verify backwards compatibility and capture current recovery packages and
   non-secret fingerprints. The owner accepts deploying to the existing
   Function App without an independently verified copy of its current package.
   The exact deployed web files were captured on 18 November, but restoration
   has not been rehearsed.
4. The current Functions project uses Azure Storage for Durable state. The
   deployment checklist requires a Durable Task Scheduler check; resolve that
   requirement before deployment. Do not create a scheduler or change backend,
   networking, roles or running orchestration state without separate approval.
5. Complete `azure-validate` with current-release proof, then use the approved
   deployment workflow for compatible staged packages only when all gates pass.
   Preserve existing cases, approvals, datasets, settings and integrations;
   report any required interruption and verify hosted health afterwards.
6. A real synthetic investigation creates a persisted case and incurs model
   charges. Seek separate explicit approval before running one; until it succeeds,
   do not claim new live specialist evidence or assessment completion.

## All validation checks pass

- [ ] AZCLI core validation using `scripts\validate-deployment.ps1` at
  subscription scope (the Bicep template target scope); review what-if and
  apply no infrastructure changes under this code-only plan.
- [x] Bicep compilation and static review of existing scoped role assignments;
  no role changes proposed.
- [ ] ARM validate/what-if with the full, release-authorised parameter set.
- [ ] Confirm runtime support. The frontend is built into .NET; no Node.js
  runtime is deployed. The existing .NET 8 runtimes are now out of support.
- [ ] Resolve the mandatory Durable Task Scheduler checklist for this
  Azure-Storage-backed Durable Functions release. Do not deploy if unresolved.
- [ ] Build verification using the already completed release builds below;
  no additional optional local test run is requested.

## Section 7: Validation proof

Incomplete; this release has **not** passed `azure-validate` and must not be
deployed until all mandatory gates pass. Earlier release proofs below do not
validate it.

- On 18 November 2026, the frontend build and 31 frontend tests passed. The API
  and Functions builds and 95 .NET tests passed. An isolated Replay API verified
  case creation, investigation, approval guards and invalidation; a second
  isolated run used the exact local synthetic fixture. Browser checks verified
  the demo, case trace and 375/768/1024 px layouts. Replay is not AI.
- The updated local preview uses the existing synthetic fixture and all three
  saved cases; the local ledger hash was unchanged across its restart.
- The Azure MCP read confirmed the target Function App is running and the active
  web deployment remains `3b804698-ae34-4a16-97e8-483af98609f8`. No production
  mutation, release or paid inference was performed.
- On 18 November 2026, the isolated target-tenant Azure CLI passed installation,
  authentication and `az bicep build --file .\infra\main.bicep`. The first
  resource-group validation attempt correctly failed because `main.bicep` is
  subscription-scoped. The corrected `scripts\validate-deployment.ps1`
  subscription-scope run then failed both ARM validate and what-if: the
  parameters file intentionally omits `appClientId`, `functionClientId`,
  `apiAudience` and `functionAudience`; non-interactive CLI returned EOF when
  prompted for `appClientId`. No infrastructure deployment was attempted.
- Static review of `infra\modules\role-assignments.bicep` confirmed existing
  resource-scoped Key Vault, Storage and Azure OpenAI assignments for the API
  and Functions identities. No assignment was created or changed; this review
  does not establish live role effectiveness.
- The deployment targets are .NET 8 (`DOTNETCORE|8.0` and
  `dotnet-isolated|8.0`); .NET 8 support ended on 10 November 2026. A prior
  risk acceptance does not establish that the current release is supported.
  See <https://dotnet.microsoft.com/platform/support/policy/dotnet-core>.
- **Durable gate unresolved:** the deployment checklist requires Durable Task
  Scheduler for a plan involving Durable Functions. This code-only release
  targets the existing app and leaves its supported Azure Storage provider and
  existing workflow histories unchanged. Microsoft documents that orchestration
  data cannot be migrated between providers. Do not silently add a Scheduler,
  change providers or bypass a failed checklist.
- **Functions recovery risk accepted by the owner:** a read of the existing
  private `deploymentpackage` container returned HTTP 403, so the current
  Functions package has not been captured or verified. The owner explicitly
  chose to proceed with the existing Function App after this risk was explained.
  The web `wwwroot` snapshot is recorded in Recovery and rollback; it has not
  been restore-rehearsed.

# SupplyGuard daytime availability recovery - 18 November 2026

Status: Deployed / Verified (approved daytime recovery only)

## Diagnosis and approved scope

The normal workspace is healthy with non-expiring release
sg-a7f878db29368ed6475f3907; the reported warning is Fabric chat discovery.
Azure audit records an explicit successful capacities/suspend/action at
2026-11-18T00:38:27.3214516Z, correlation
d03a9e3c-3f87-4d70-bac4-213d10887ed6. The application ID resolves to
MCAPSGovernance-AutomationApp, not either SupplyGuard managed identity.
No governance exemption, policy modification or restart loop is authorised.
An approved governance exemption is still required for overnight availability.

The owner explicitly approved restoring chat now by normally resuming existing
F2 and enabling Always On on the existing Basic B1 app, after reviewing ongoing
approximately GBP 0.29/hour base capacity cost. Always On is currently false;
the existing Bicep already declares true. This narrow configuration correction
does not upgrade the plan or guarantee availability against a future governance
shutdown, platform outage or required user reauthentication.

## Execution and recovery

Existing-target AZCLI/configuration-only operation in the established subscription
837e8181-490b-4b26-88de-1e3a895924e0, tenant
b1687307-eff6-4c06-98a5-b11dd5b1c503, rg-supplyguard-dev-def4, Sweden Central:

1. Capture current configuration/settings fingerprints, deployment ID, source and
   case/scenario fingerprints. Confirm exact F2/B1 and current identities.
2. Set only app-supplyguard-dev-def4 siteConfig.alwaysOn=true and normally resume
   fabsgdevdef4 once. Do not edit governance tags, roles or automation; never add
   automatic resume. No app/code/Functions/data deployment or new resource.
3. Verify Active F2 and true Always On, app health/workspace/readiness and delegated
   read-only MCP discovery. No model question, News query or notebook run.
4. Preserve data, cases/results, all app settings/slot flags, identities/network
   and runtime. On an unsuccessful setting write reconcile before retry; on
   failed verification report exact state and restore only owned Always On change
   if it caused the failure. Do not blindly pause shared F2 on a website issue.

## All validation checks pass

- [x] CLI/auth/current target and read-only configuration/role checks.
- [x] Supported Always On on existing B1 and exact documented F2 resume operation.
- [x] No build needed: no application source/package changes.
- [x] No Node runtime: existing DOTNETCORE|8.0 and static frontend remain.
- [x] Infrastructure validate/what-if and Docker build not applicable: no ARM
  template/provisioning/container is used; only two existing-resource operations.
- [x] Policy boundary: daytime restore only as approved, no governance bypass or
  claimed exemption, role expansion, scaling, recurring action or extra paid test.

## Section 7: Validation proof

Read-only Azure/app checks: F2 Paused; B1 capacity one; app Running/Normal;
Always On false; runtime DOTNETCORE|8.0. Latest deployment remains
3b804698-ae34-4a16-97e8-483af98609f8. Authenticated workspace is 200 with the
original non-expiring release, chat discovery unavailable with loginRequired=false.
No resource/network/authentication change has been made during diagnosis.
Before-state backups are DPAPI encrypted in the session's availability-20261118
artefacts: 42 app settings/slot flags and full web configuration. Five API roles
were captured. Case/user hashes still match the 17 November acceptance; all three
saved runs remain terminal/non-owning with identical result hashes. Configuration
only; no dependency restore, build/test suite or infrastructure preview is needed.
Microsoft documents paused Fabric content unavailability and resume billing,
and Always On preventing idle unload rather than overriding Fabric shutdown:
https://learn.microsoft.com/fabric/enterprise/pause-resume
https://learn.microsoft.com/azure/app-service/configure-common

## Recovery result and remaining limitation

F2 was normally resumed once and verified Active at 10:32:49 UTC. Existing B1
remains one worker with Always On enabled. App Service normalised three companion
fields when enabling Always On: minimumElasticInstanceCount 0 -> 1, the root
virtual application's preloadEnabled false -> true, and inactive
remoteDebuggingVersion null -> VS2022. A surgical documented configuration PATCH
did not remove those service defaults. Remote debugging remains false, elastic
scaling is not enabled and B1 worker count remains one; no SKU/scale upgrade.
All other configuration, all 42 app settings/slot flags and five API roles match
the before-state. The initial display-region guard and encrypted-backup parsing
were corrected before any mutation; existing mutation markers were never reset.

Health/workspace/readiness return 200. Delegated MCP discovery now reports
available=true/loginRequired=false without another sign-in or model question.
The original dataset ID/hash, case/user hashes and full three-run collection hash
are unchanged. No notebook, model/News query, deployment, schedule or new identity.
The existing page is refreshed only after confirming no unsaved text/conversation.
Detailed encrypted backups and content-free acceptance are in the session's
files\availability-20261118 artefacts.

This restores today's approved service; it does not fulfil unrestricted overnight
availability. MCAPSGovernance-AutomationApp remains unchanged and may pause F2
again. The governance owner must grant a supported always-on exemption, or the
owner must select an appropriately approved hosting subscription. No exemption,
auto-resume loop, identity/role removal or policy bypass was attempted.

---

# SupplyGuard non-expiring synthetic snapshots - 17 November 2026

Status: Deployed / Verified

Consumer package SHA-256: 7ac9bf7ddb090963c07c3f9a613f067313fb001a5459d9436d0623e87befd314

Frontend copy package SHA-256: 872e34752ad3696dffb110cabd01b1e55648eaae3e1d9435d42773a0f7315b36

Publication source hash: 4cc03e7d54c613d6ba2b398e2bfcca46448d81a939566f59772f1ee7d15186ae

The owner now explicitly requests that dataset age never block this synthetic
demonstration and selected manual refresh only. This supersedes the proposed
twice-daily schedule: do not create or enable it. No schedule exists yet.
Keep the actual snapshot dates, immutable identity/hash/dimension/chronology/
conservation checks and synthetic-data notices. Case/proposal/approval expiry
and paid-compute consent are separate and must not be disabled.

The one separately approved corrected pilot/full publication was running when
this scope change was approved:
full job eb59a383-48f9-4742-ab20-bc6612fc4e97, in shell
automatic-refresh-corrected-publication. It has now completed successfully; do not
repeat it. Its approved
source is 4cc03e7d54c613d6ba2b398e2bfcca46448d81a939566f59772f1ee7d15186ae.
The source-bound publication phase below remains its audit, not approval of the
new no-expiry consumer change.

Preparation: trace all dataset-age gates across workspace, case source loading,
chat and scenario admission, and relevant UI wording/tests. Implement a consistent
synthetic-only policy without fake timestamps or unlimited attestation dates.
Retain the already approved revocable F2-only scenario policy and one bounded
smoke test; no recurring compute, extra paid publication, permission, resource,
network or runtime upgrade is authorised. Reuse the established subscription,
resource group and Sweden Central hosts. Validate and obtain a new exact consumer
backup/package proof before deploying the directly changed API/Core/frontend.

## Implementation plan

The owner explicitly approved deploying this manual-refresh/non-expiring policy
to the existing production app after the current publication finishes.

1. Remove wall-clock expiry only for verified fabric-scenario snapshots. Keep
   future/backdated timestamps, hash/identity, completeness, chronology and stock
   conservation validation. Preserve explicit read-only history as an opt-in view.
2. Apply the same non-expiring synthetic policy to chat, scenario queue/submission
   and case stock gates. Evaluate synthetic supplier evidence relative to its
   original snapshot, not by pretending it was observed today. Incompatible
   suppliers and evidence already stale at that snapshot remain excluded.
   Keep real-time proposal/approval expiry, case version/source binding, human
   approval, idempotency, job deadlines and manual paid consent unchanged.
3. Keep the original snapshot/forecast dates visible and state that the selected
   synthetic snapshot has no age limit. Remove expiry instructions from the
   applicable demo UI; do not silently relabel old stock as live medicine data.
4. Validate old snapshots across normal workspace/chat/case/scenario paths and
   retained corrupt/future/source-change/approval-expiry rejection. Rebuild and
   deploy only the changed compatible API/Core/frontend to the existing host,
   using a fresh exact backup and preserving original settings/slot flags.
5. Finish live acceptance and the one already approved bounded scenario. Apply
   only the separately approved StandingF2Only setting, retaining its honest
   cost notice and original attestation date. Never enable the refresh schedule;
   verify none exists. Leave shared F2 running for chat as already requested.

Recipe: existing-target AZCLI; no infrastructure template is applied, no new
resource/role/network, no runtime upgrade or Functions deployment is planned.
The corrected in-flight publication consumes its existing retry approval, not
new paid authorisation. No further regeneration or model/News request is needed.

## All validation checks pass

- [x] Core validation: shared existing-target CLI/auth/Bicep/ARM validate/what-if;
  no infrastructure template is applied.
- [x] Docker: not applicable; existing .NET 8 hosts/static frontend retained.
- [x] Azure Policy: no Azure resource, permission or network change requested;
  retain the previously approved Sweden Central F2 and existing scoped identities.
- [x] Build/behaviour: 88 C# and 27 frontend tests; frontend type-check/build and
  API Release publish; current and old-snapshot HTTP/browser acceptance.
- [x] Static roles: existing resource-scoped Blob/OpenAI/Key Vault/capacity roles;
  no new operation or identity introduced. Functions callbacks/DTOs unchanged.

## Section 7: Validation proof

Final copy-only follow-up: remove "stock available today" wording in favour of
"stock at the snapshot" so non-expiring data never implies today's observation.
27 frontend tests/type-check/build pass again; CSS is unchanged. The two-file
asset/index ZIP above requests no restart and changes no API, setting or data.
The existing exact e0c6387b site export is its recovery reference. The same
unchanged-infrastructure preflight, static-role review and Node-runtime
determination below remain applicable; no provisioning or new compute occurs.

The no-expiry phase's shared validate-deployment.ps1 run passed all five checks
(CLI, auth, Bicep compilation, ARM validation and what-if); the log is retained in
non-expiring-snapshots-20261117\arm-validation.log. No template is applied.
All current validation checks are complete with the package/source bytes above.

The corrected publication completed at 18:40:48 UTC: release
sg-a7f878db29368ed6475f3907, SHA-256
7c3704647790bf9e4c1fce56ba1c3888455f4a054e01f3a06b4c868a66ca3547,
snapshot 18:31:17 UTC; sixteen exact-release SQL counts and all fifty stock/demand
aggregates verified before promotion. Authenticated workspace/readiness/history
accepted it, with the original 35/10/3/2 mix, all histories/forecasts and unchanged
case/user/two-scenario hashes. This one-shot publication is complete; no schedule.

No-expiry changes: dotnet test passes 88, npm test passes 27, npm run build and
dotnet publish Release succeed. The initial mistaken Node --run argument failed
without running tests; the repository-native command was rerun and passed.
Test-Prevention.ps1 passes against real current and old local snapshots, including
source-bound case investigation/chat, immutable old dates and corruption rejection.
check-no-expiry.cjs verifies old snapshots open normally without a history fallback,
case controls remain enabled, responsive layout and explicit read-only history.
Core tests include two-year-old data/cases, snapshot-relative supplier eligibility
and real-time approval expiry, old scenario submission and retained run deadlines.
No live model or paid simulation was used for these tests.

Fresh exact production API ZIP SHA-256:
bcddfe3e27b2a99187a0ab025da77e4c6dd8cad8d2055ae062c8e74218ec86c9.
Frozen six-file delta/package and ten critical source fingerprints are recorded in
files\non-expiring-snapshots-20261117\release-proof.json in the session artefacts.
Original 41 settings remain backed up with DPAPI; add only StandingF2Only under
the owner's existing authorisation while stopped, then verify all originals.
No Node runtime is deployed: existing .NET 8 hosts/static frontend, CI Node 24.
No runtime upgrade/compliance claim. Restore exact backup and remove only the
owned new policy key if deployment fails; never reset paid publication markers.

## Completed production acceptance

API deployment e0c6387b-1796-48b0-9a5d-72d745a55711 succeeded. Exact six-file
verification passed, with all 103 unrelated files preserved. Only the approved
StandingF2Only key was added; all 41 original values/slot flags, five scoped roles
and original attestation date remain unchanged. No Functions deployment occurred.
Static-only wording follow-up 3b804698-ae34-4a16-97e8-483af98609f8 succeeded;
both built files match public readback. No restart was requested for that follow-up.
The UI says stock at the snapshot, not stock observed today, and preserves Nordic CSS.

Authenticated workspace/readiness/configuration/history are healthy; actual no-expiry
detail and original snapshot date are present. Old two-year/local-HTTP snapshots
passed normal assessment/chat paths without restamping; corrupt/future data and
expired approvals still fail. Same-account sign-in restored delegated Fabric
discovery (available=true) without permission changes or another model question.

The one authorised smoke run 21f22529d41e42689c2e1d9d07ad369e completed at 19:05:18
UTC, job 32ed2047-d993-40bf-92f2-d81d18b7c051, result SHA-256
05d99ada25505666734bc5f16580bebd8bc05ab116d855fd40877b8ba2327410.
Every curve/metric matches independent execution against the actual authenticated
baseline export. Only MED-1042 is selected; 49 control curves are unchanged.
ownsCapacity=false; shared F2 remains Active. Original five-case/user hashes,
two-run hash and the original pandemic result-response hash still match exactly.

Native baseline schedule readback is empty: **manual refresh only**, superseding
the earlier cadence plan. No scheduled compute, new role/network/resource/runtime,
model/News request, commit or GitHub push/merge was introduced. The loopback-only
local preview is restored and responsive with LocalFixture+Replay and paid features
disabled. Final evidence is in the two session artefact folders referenced above.

---

# SupplyGuard automatic freshness and scenario readiness - 17 November 2026

Status: Validated

Publication source hash: 4cc03e7d54c613d6ba2b398e2bfcca46448d81a939566f59772f1ee7d15186ae

## Current request and boundaries

The owner asked to resolve the expired scenario billing-control gate and the
daily data-freshness cutoff, and said automatic refresh is acceptable. They also
asked where the data comes from. Stock/demand/supplier/history/forecast inputs are
generated synthetic demo data from fabric/scenario.py, executed in Fabric; they
are not real medicine availability feeds. Public News uses Web IQ separately.

Investigate the existing publisher, observation timestamps, SQL metadata refresh
and scenario billing controls before proposing a recurring design. Preserve
source integrity, atomic publication, source-pinned cases/results, the existing
eight-table delegated agent and current Nordic UI. Do not silently relax the
24-hour freshness rule, fabricate current observations, extend billing attestation
indefinitely or label regenerated demo records as live business data.

Existing F2 is Active by the owner's prior explicit choice. No new resource,
permission, recurring paid publication, app deployment or scenario test has yet
been approved under a detailed execution plan for this phase. Confirm cadence,
cost/operating boundaries and the supported verification approach before execution.
Earlier one-shot publication and chat-test approvals are consumed.

## Preparation

Source review confirms:

- The generator creates 50 named medicine examples, 10 fictional sites and five
  fictional suppliers, with generated stock, demand, receipt assumptions and
  disruption signals. Forecasts are calculated from generated history; News is
  a separate public Web IQ feed and does not mutate those forecasts.
- The publisher accepts date-only AsOf and the reader expires observations 24 hours
  from that midnight, not from publication. A naive daily schedule alone would
  leave a stale interval around midnight. Proper automation must use accurately
  generated snapshot times or safely staged publication, not just restamp old data.
- The current publisher always pauses capacity in finally, conflicting with the
  owner's newly approved leave-running chat mode. The automatic path must preserve
  initial/shared capacity ownership and serialize publication/scenario operations.
- SQL metadata sync and an independent exact-release check must be part of refresh
  acceptance before chat uses a new release. Preserve the existing pointer on
  partial/failed refresh and surface failure explicitly.
- ScenarioRunner currently requires a current operator attestation valid no more
  than 24 hours. Renew only after actual checks; do not turn it into a permanent
  boolean/date bypass. Determine supported machine-verifiable billing controls
  before promising unattended readiness.

Proposed starting cadence is every 12 hours, with an approved initial refresh before
today's expiry to provide margin under the unchanged 24-hour freshness limit.
Confirm recurring paid compute and cadence with the owner before implementation.
No recurring job, publication, billing-setting change or new scenario has run.

## Confirmed decisions and proposed execution

The owner selected every 12 hours and explicitly approved a standing, revocable
F2-only policy for scheduled refresh and owner-confirmed simulations. This replaces
the expiring operator-attestation gate only by explicit opt-in; the legacy
24-hour gate remains the default. Do not claim that billing switches are being
automatically reread. The actual switches stay Off and are not changed.
The standing policy is not a hard spending cap.

Proposed implementation, pending final execution approval:

1. Use one Fabric-native schedule on the existing baseline notebook, at 04:00
   and 16:00 UTC, not a desktop/Copilot-dependent job. Reuse the current operator's
   existing Fabric/Blob access; no new Azure resource or role. If existing access
   proves insufficient, stop rather than grant permissions. Document native
   scheduler reauthentication/auto-disable limits and a clear disable procedure.
2. Generate a complete new synthetic snapshot with an actual UTC generation
   timestamp, retaining the 24-hour observation-age rule. Never merely restamp
   the old payload. Preserve deterministic date-only/manual fixtures and old
   releases. Run SQL metadata sync and exact-release/stock verification before
   atomically promoting the private serving pointer. Failure leaves the previous
   pointer intact and records a visible failed/skipped refresh outcome.
3. Coordinate automatic refresh and manual scenarios through the existing
   capacity-owner lock/state. Refresh never resumes a user-paused F2 and never
   pauses the chat capacity; manual scenarios retain owned-capacity cleanup,
   source pinning, per-run paid consent, idempotency and the existing run deadline.
4. Add explicit standing-policy configuration for the existing F2 only, with
   honest UI status and revocation by disabling the named Fabric schedule and
   scenario execution setting. No automatic scaling, billing-switch change,
   permission expansion, provider fallback or unattended scenario submission.
5. Validate focused timestamp, ownership, failure and policy cases locally,
   then deploy only directly changed consumers and the baseline notebook.
   Do not overwrite the separate scenario notebook or deploy Functions unless
   a directly dependent contract actually requires it.
6. Paid acceptance: one initial pilot/full publication of the new source, and one
   bounded single-medicine seven-day/+10%-demand scenario smoke test. Verify SQL/
   serving release agreement, normal read-only chat availability (no extra model
   question required), unchanged pre-existing cases/results and active F2.
   Enable the recurring schedule only after successful publication acceptance.

Existing target: subscription `ME-MngEnvMCAP246494-sagoudie-1`
(`837e8181-490b-4b26-88de-1e3a895924e0`), tenant
`b1687307-eff6-4c06-98a5-b11dd5b1c503`, resource group
`rg-supplyguard-dev-def4`, Sweden Central. The previous paid approvals are not
reused. No actual recurring schedule, publication or scenario has been executed.

The owner explicitly approved implementing and deploying this plan, one initial
pilot/full publication and the bounded single-medicine scenario acceptance, then
enabling the native 12-hour schedule. Begin local implementation; live execution
still requires fresh validation and exact backup/source/package proof.

## Implemented and locally verified

Generator 2.1.0 retains serving schema 2 and supports an optional exact UTC
snapshot_at. Automatic runs derive it from their real generation time and regenerate
all data; date-only fixtures remain supported. Stock, supplier observations,
forecast origin and all weekly receipt/forecast endpoints align to that timestamp.
The existing exact seven-day case projection and 24-hour reader were not weakened.
The initial local intraday investigation exposed the forecast endpoint alignment
requirement; the generator was corrected and the complete HTTP investigation now
passes. No live dataset has changed.

The notebook checks its exact active F2/workspace and the existing fixed Small
pool before work. User-identity NotebookUtils pbi tokens are documented to support
Fabric REST; no new credential/permission is introduced. Automatic refresh claims
the existing private capacity-owner record atomically, distinguishes scenario and
baseline ownership, records skipped/failed/completed outcomes and has a one-hour
Spark job-group cancellation watchdog plus bounded HTTP operations. This is not
a hard spending cap or a guarantee against platform cancellation failure.
It refreshes SQL metadata without recreating tables and independently counts the
exact release in three SQL tables before immutable serving publication and the
conditional atomic pointer switch.

Scenario policy defaults to DailyOperatorCheck; only the explicitly configured
StandingF2Only policy permits standing execution and borrowing idle already-active
capacity without claiming it or pausing chat. Owned paused-capacity cleanup,
manual consent, source pinning, one-hour deadline, idempotency and uncertain-submit
recovery are retained. The API recognises a baseline owner and queues behind it.
Bounded canonical pagination prevents growing scheduled-job history from
permanently blocking idleness checks; repeated/malformed tokens and unknown job
states fail closed. Shared DTOs and the original lifecycle method overload remain,
so no Functions release is required.

The publisher has explicit ExistingOnly, AutomaticRefresh and PreserveActiveCapacity
switches, verifies exact existing item IDs, refuses enabled schedules during
notebook replacement, and preserves pre-existing active chat capacity. A timed-out
initial run cancels only its own notebook job and records uncertain cleanup rather
than resubmitting or stopping shared capacity.
Set-FabricRefreshSchedule.ps1 enables only the existing baseline notebook's native
04:00/16:00 UTC schedule after actual publication/scenario acceptance. It refuses
duplicates and disables a newly created schedule if readback cannot be confirmed.
No custom email/Teams destination is configured. Native scheduler owner sign-in
and repeated-failure auto-disable limits still apply and must be documented.

## Recovery and evidence

Directory:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\automatic-refresh-20261117`.

Fresh exact API ZIP SHA-256:
`ea9262bb9e2c5e25989e4106e37fc951cf6ea664113afc15f0c6aa4f94297d53`.
All 41 original settings are DPAPI-encrypted. Current deployment remains
`e53bc344-6616-4360-b812-d82e6dbf9957`.
Fresh baseline notebook definition backup SHA-256:
`9ca6621ed83605b14930092ae25c6f58296dcb08c50771c32f326b755156bed0`,
with the exact previous b0de7e5a source hash confirmed. Both notebooks are idle;
baseline schedules are empty. Existing Spark settings/pool match the bounded
Runtime 1.3, Small three-node/non-autoscaling configuration.

Fresh portal readback: Spark on-demand Off at 17:12:46.538 UTC;
capacity overage Off/0 CUhr at 17:12:59.449 UTC. No billing switch changed.
Standing mode will not claim automatic future verification of these switches.
F2 stays Active per the existing owner choice.

Six-file API delta (API/Core DLL/PDB, index.html, one hashed JS asset) SHA-256:
`578e527a82a5c3eac1383acd65365429901f7a109f9222cb7ed738d948882e7d`.
Dependency/runtime manifests and Nordic CSS remain identical to live.
Full source/package hashes are in release-proof.json; guarded deployment and
one-use initial-publication wrappers parse successfully. Stop/drain before
replacing loaded assemblies, then allow bounded cold-start recovery.
Restore the exact compatible API ZIP if rollout/health fails. The current schema-2
backup also understands precise timestamps; no schema-1 Functions rollback is used.
The old pointer is retained on pre-promotion refresh failure. Never auto-reset a
publication attempt marker or run a second paid pilot/full under this approval.

Pre-existing case/user/scenario fingerprints are unchanged:
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8`,
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`,
`baeba8d351db6a038790abd3c03d7efb7879485bef71132d5cebee65c9d281d1`.
The approved smoke scenario may add one new run; compare the two pre-existing
records separately and leave all five cases, receipts and old scenario results intact.

## Initial live attempt and separately approved correction

The compatible six-file API release d9b881e4-029d-419d-93ee-d4f01e28cd4f is
deployed and verified. All 41 original settings and slot flags are unchanged.
The initial source-105f publication approval has been consumed and its marker
will not be reset. Pilot 6840f6c2-8ebc-4ca0-a1d0-240b942bf0bb passed; full job
4be5a824-b2c3-4d97-86fb-9472a43dd9ec failed at 17:50:55 UTC at the SQL metadata
status guard, before private payload/pointer promotion. Live source remains 1a83,
workspace/readiness are 200, and all case/user/scenario fingerprints still match.
The shared F2 remains Active. Standing policy, smoke run and schedule are not enabled.

The owner separately approved diagnosis/correction without weaker safeguards and
one further pilot/full attempt. One metadata-only diagnostic returned sixteen
NotRun statuses without errors and successful sync times between 17:45:51 and
17:50:38 UTC. Do not equate NotRun itself with fresh data.
The corrected notebook requires recent successful sync evidence for NotRun,
rejects failed/unknown/malformed/duplicate/missing table responses, then checks
exact-release SQL row counts for every baseline table and per-medicine SQL stock/
demand against the generated serving data before any publication. It logs bounded
table/status/timestamp diagnostics. This strengthens the old three-table SQL check.
Generator/schema, consumer package, agent, permissions and billing controls are
unchanged. Focused Python 34 tests and offline orchestration checks pass.
The corrected source above must be revalidated before the separately guarded retry.

## All validation checks pass

- [x] 1. Core validation: shared CLI/auth/Bicep/ARM validate/what-if helper for the
  unchanged existing-target Fabric template; no template will be applied.
- [x] 2. Docker build: not applicable, no container/host image is changed.
- [x] 3. Azure Policy: no new/changed Azure resource, permission or network
  configuration is requested; the existing target remains Sweden Central F2.
  ARM validation must still succeed. This is not a production-compliance claim.

The earlier complete application validation remains valid for the unchanged
deployed six-file package. Corrected notebook checks are rerun below.

- [x] Shared existing-target CLI/auth/Bicep/ARM validate/what-if preflight; no
  infrastructure template will be applied.
- [x] C# 86, Python 31 and frontend 27 tests pass; API Release publish and frontend
  type-check/build pass. Native script/parser and owned-job cancellation checks pass.
- [x] Real local intraday/stale/corrupt HTTP journeys, source-bound investigation
  and responsive chat/News/history UI checks pass without Azure requests.
- [x] Exact source-bound notebook preparation, complete backups, no duplicate
  schedules, item IDs, pool bounds, fresh billing readback and code/rollback proof.
- [x] Existing .NET 8 hosts retained; no Node server or Functions package deployed.
- [x] Static roles and authenticated callbacks unchanged; no permission, network,
  SQL tier/schema, model/provider, billing-switch or resource-SKU change.

## Section 7: Validation proof

Corrected source, 17 November 2026 18:13 UTC: `python -m py_compile` succeeds;
`python -m unittest discover -s fabric -p 'test_*.py' -q` passes 34 tests.
`scripts\Test-FabricOrchestration.ps1` passes all offline preparation/polling/
scoped-cancellation checks for source 4cc03e7d...15186ae. The shared AZCLI
validate-deployment.ps1 helper again passes CLI/auth/build/ARM validate/what-if
using infra\fabric.bicep and the existing-target arm-parameters.json. No template
is applied; its summary word counters do not authorise resource modifications.
Independent user-token SQL reads identify unpromoted release
sg-6e865a79d07b916117ddb807, snapshot 17:44:10 UTC: all sixteen exact-release
counts and all fifty stock/demand aggregates match local regeneration of source
105f. This corroborates the recent NotRun response without guessing freshness.
It does not publish that release or consume another Spark run.
Static roles still match the unchanged resource-scoped operator/managed identities;
no role, identity, network or billing setting changed. No Node runtime is deployed:
hosts remain existing .NET 8, frontend is static, CI pins Node 24, and no new
frontend build/package is needed for this Python-only correction. Previously
verified consumer/package bytes are retained. Current retry is separately
authorised once; the initial marker and failed job remain in the audit.

Initial validation record:

17 November 2026, approximately 17:14 UTC: dotnet test 86 pass, Python unittest
31 pass, npm test 27 pass, frontend build and API Release publish succeed.
Test-FabricOrchestration.ps1 verifies exact-source/current-phase approval,
canonical LRO/job polling, full/pilot automatic-mode separation and scoped timeout
cancellation. Actual local generated intraday fixture passes Test-Prevention.ps1
and Edge current/history journeys on four viewports, without relaxing chronology.
Source hash is the exact current 105f65d6...6b943bc value above.
Live execution, the first publication, smoke scenario and schedule creation remain
pending; no paid acceptance has been consumed under this phase yet.
At 17:16 UTC the shared existing-target helper passed all five checks (CLI,
authentication, Bicep compilation, ARM validation and what-if). Its human-readable
property-word counters are not treated as actual resource creates/deletes; no
infrastructure template is applied. Static identities/callbacks/role scopes remain
the current approved ones, with existing operator rights for the native schedule.

References:
https://learn.microsoft.com/fabric/fundamentals/job-scheduler
https://learn.microsoft.com/rest/api/fabric/core/job-scheduler/create-item-schedule
https://learn.microsoft.com/fabric/data-engineering/sql-analytics-endpoint-metadata-sync
https://learn.microsoft.com/fabric/data-engineering/spark-data-warehouse-connector

---

# SupplyGuard chat-adapter correction - 17 November 2026

Status: Deployed / Verified

## Owner-approved scope

After the failed configuration-only acceptance and verified rollback, the owner
explicitly approved a narrowly scoped chat-adapter diagnostic/correction and
deployment, including up to two further live test questions. A small diagnostic
release may precede the correction. Preserve the published agent, delegated
identity/scopes, data-source pinning, response limits, no-fallback policy, current
UI, News, cases/receipts and all existing scenario results.

Use the established subscription/resource group/Sweden Central hosts only.
Initial F2 state is Paused, `Chat__Enabled=false`. No permissions, network rules,
new resources, model/provider swaps, dataset publication or scenario run.
Validate source and recovery packages before deployment. Resume only for bounded
acceptance. On success leave F2 active as previously requested; on failure restore
the original disabled flag and pause the capacity.

## Preparation and validation proof

The first release is diagnostics only: three fixed rejection categories with
block/character counts; no source text, questions, tokens or answers are logged.
It preserves every existing validation rule and does not guess the response shape.
The diagnostic source hash is
`947cc9d2c8cbd95aeed159e2b01e7bfe9c843d7d03de24a72d6715015e3f77fd`.

The API Release publish succeeds and all 82 existing C# tests pass. No dependency
or Core/frontend byte changes. The two-file API DLL/PDB diagnostic ZIP SHA-256 is
`f18548ab2e018620baa76f2e10a9afe8871abe3c01d21417661e25232ca2aae8`.
Fresh Entra-authenticated live ZIP backup matches all seven existing production
file hashes; original settings are DPAPI-encrypted. API dependency/runtime
manifests and Core DLL match the fresh live backup.
The local preview helper was stopped only to permit building the shared Windows
API output; production is a separate host. The restored Nordic frontend is unchanged.

Evidence and wrappers:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\chat-adapter-20261117`.
Keep the two-question limit across both diagnostic and final releases.

### Execution and recovery

Require the exact current deployment and source/package hashes. Stop the web app,
wait until the old worker stops serving, deploy only DLL/PDB no-clean, then start
and allow bounded cold-start recovery. Do not touch Functions or replace Core/
dependency/frontend files. Verify uploaded DLL/PDB hashes before enabling the
flag/resuming F2 for one diagnostic question. Reauthenticate with the existing
account/scopes if the in-memory delegated cache needs it; no consent/role grants.
On failed diagnostic acceptance pause F2 while correcting offline. Any activation
must preserve all unrelated settings/slot flags. On final success leave F2 active
as requested; on failure restore the original disabled flag and pause.

### All validation checks pass

- [x] Shared existing-target CLI/auth/build/ARM validate/what-if preflight; no
  infrastructure application, policy, identity, quota or network change.
- [x] API Release publish and 82 existing C# tests pass. Diagnostics do not change
  response behaviour; no tests restating log constants were added.
- [x] Fresh exact live backup, encrypted settings, unchanged dependency/Core/
  frontend hashes and two-file delta verified. No Functions deployment.
- [x] Existing .NET 8 runtime retained; no Node server or frontend build deployed.
- [x] Static role/permission boundary unchanged; delegated Read/Execute only.
- [x] Wrapper syntax and guarded recovery checked.

### Section 7: Validation proof

API `dotnet publish --no-restore -c Release` and `dotnet test` passed at approximately
15:20 UTC. Fresh backup SHA-256:
`f5da15533821302492ffe00946d9bdcb4234ca32338c7424e7455d27efa60ae6`.
Initial active-capacity test allowance under this new approval: 0/2 used.
The earlier failed one-question attempt belongs to the preceding closed phase.
At approximately 15:25 UTC the shared existing-target helper passed all five
CLI/auth/Bicep/ARM-validation/what-if checks. No template is applied, regardless of
its human-readable property-word counters. Policy/role boundary is unchanged from
the immediately preceding preflight; no new role or permission is generated.
The deployment wrapper passes the PowerShell parser. Exact original two-file
recovery ZIP SHA-256:
`79ac4a4ff391224cc7bf88413c26f4820bb9b7d07c2f6851ef60682b57c9f984`.
Use no-clean recovery with web stop/drain/start if rollout or health fails.

### Diagnostic outcome and newly identified source-path issue

The diagnostic two-file release is deployed and healthy; every other file in the
fresh 108-entry site backup is unchanged. The fixed diagnostic at 15:39:37 UTC
records `Reason=ToolError; TextBlocks=1; Characters=100`. This is an upstream
Fabric tool failure, not an empty/oversized answer. No question/answer/source text
was logged. One of the two additional approved questions is used; one remains.
F2 was paused after this diagnostic, then briefly resumed solely for read-only
agent-definition/SQL-source inspection; no extra model question was submitted.

The published agent attaches the expected Lakehouse and eight read-only tables,
but its source map has `type=schema_grouping`, absent from the enum in Microsoft's
declared dataSource/1.0.0 JSON schema. The Fabric authoring UI displays warnings
beside the saved selected-table nodes. Do not infer the tooltip wording.
The exact pre-repair agent definition is saved locally, SHA-256
`aab6267429dae86059a7462b522809deec35a0446fcf365d11ea48e31e0f8835`.

Independent encrypted SQL read using the same operator found the endpoint healthy
but stale: only 16 registered tables (including the two old simulation tables),
with neither new planning table; zero rows for release
`sg-1a83df71f67f7087f60d7462` / MED-1042. Older release stock rows exist.
The Lakehouse API lists 18 physical tables, including both new planning tables.
The private serving pointer and dashboard remain current and unchanged.
No SQL data, metadata, agent definition or permissions were modified by these reads.
The administrative tenant-settings API returned InsufficientScopes; no scope grant
or alternate identity was attempted. Local PowerShell SQL runtime loading failed,
so an isolated .NET console using the existing SQL client version performed the
read-only catalogue checks normally; no production dependency changed.

At 15:55:23.529 UTC F2 was again confirmed Paused while awaiting explicit approval
for supported SQL endpoint metadata refresh and, only if still necessary, repair
of the same eight-table agent source map. No extra table access, new dataset
publication, scenario, permission/role/network change or additional question beyond
the remaining one is implied.
Reference:
https://learn.microsoft.com/fabric/data-engineering/sql-analytics-endpoint-metadata-sync.

### Owner-approved SQL metadata and existing-map correction

The owner explicitly approved refreshing the existing SQL endpoint's metadata and,
if needed, repairing the published agent's mapping to the same eight tables.
Only one additional live question remains authorised. No data regeneration,
broader table access, permission, identity, network or fallback change.

Use the supported refreshMetadata API on endpoint
`0d08a5b6-eb16-4a87-838c-bba37a2aeeaa`, with `recreateTables=false` and a bounded
five-minute request. Inspect per-table status; a 200/operation success alone is
not sufficient. Independently requery the current release and 6,324-unit stock
comparison before spending the last question.

The minimal proposed agent definition removes only the unsupported
schema_grouping wrapper in draft/published datasource.json. It preserves the dbo
schema and all eight selected table/column objects, their IDs, instructions,
source IDs, publish info and every other definition part. Proposed definition
SHA-256 `2239a9ac93f0dbcd6616d68f3de7fe422bb5d71f9ae0f34a6d61d31fc849a0a2`.
Both modified datasource parts pass PowerShell Test-Json against Microsoft's
dataSource/1.0.0 JSON schema. The original complete definition is preserved.
Fresh export must confirm no concurrent definition edits before any repair.

This is an approved existing-resource metadata/configuration correction, not an
infrastructure/package rollout. The preceding passed core Azure validation remains
applicable to the unchanged resource/identity/region/SKU boundary. No further code
build is required: the diagnostic API and its deployed hash proof are unchanged.
If metadata/map repair fails, stop before another model question and pause F2;
do not use recreateTables=true or grant extra scopes. On final success leave F2
active as requested, otherwise restore disabled chat and pause.

### Final production acceptance - 16:17 UTC

The approved non-recreating SQL metadata refresh completed at 16:13:58 UTC.
All 16 baseline tables returned Success, including both new planning tables;
the two unchanged saved-simulation tables returned NotRun, with no failures.
Independent SQL read now finds all 18 tables and ten MED-1042 site rows for the
current release: 6,324 on hand and 402.4287 units/day.

The minimal eight-table map correction completed through updateDefinition operation
`28117caa-2882-451f-8736-6400b5bb2a08`. Independent fresh export matched every
expected definition part byte-for-byte; only the two approved source-map parts
changed, with identical eight selected table/column objects and instructions.
No new source, model, table permission, network rule or identity was added.

The final authorised question was submitted at 16:15:47.894 UTC through the real
production chat UI. HTTP 200 returned after approximately 35.4 seconds.
The answer cites current release `sg-1a83df71f67f7087f60d7462`, 17 November snapshot,
6,324 units, 402.4287 daily demand and approximately 15.7 days without receipts,
with explicit synthetic-data limitations. Independent division is 15.7145849687 days.
The display contains 865 characters including UI labels and has no visible error.
Both additional authorised questions are consumed; no further model tests implied.

At 16:17:19 UTC authenticated workspace, readiness and scenario history were 200.
Release/hash and complete case/user/scenario fingerprints still match the original
values. All five cases, original simulated receipt and saved pandemic result/source
are unchanged. The source generator/notebook bytes and serving pointer are unchanged.
Only Chat__Enabled=true differs from the original 41 settings; every slot flag is
preserved. The diagnostic API deployment is
`e53bc344-6616-4360-b812-d82e6dbf9957`; its only changed site files are API DLL/PDB.
No second code release was needed: the actual functional fixes were source metadata
sync and the malformed published source-map wrapper, not weakened answer validation.
Functions, Core, dependencies and Nordic frontend were not replaced.

F2 is independently Active at 16:17:36 UTC and intentionally left active until the
owner asks for pause. Ongoing base billing applies; no automatic pause/refresh
schedule was created. Current observations still expire at 18 November 00:00 UTC;
leaving capacity active does not extend that policy. Future baseline publications
must verify the SQL endpoint has the same release before accepting Fabric chat.
No automatic baseline publication was introduced.

Evidence: `final-operational-state.json`, `final-chat-acceptance.json`,
`sql-metadata-refresh.json`, `metadata-map-verified.json`, exported before/after
agent definitions and exact code/settings recovery artefacts in the directory above.
Live application: https://app-supplyguard-dev-def4.azurewebsites.net/.
The scoped approval is consumed; do not replay diagnostic/test operations.

---

# SupplyGuard production chat enablement - 17 November 2026

Status: Runtime acceptance failed; original configuration restored

## Scope and owner request

The owner approved turning on production chat after reviewing existing Sweden
Central F2 pay-as-you-go pricing. Use only the established subscription
`837e8181-490b-4b26-88de-1e3a895924e0`, resource group
`rg-supplyguard-dev-def4`, web app `app-supplyguard-dev-def4`, existing F2
`fabsgdevdef4`, workspace and published read-only data agent.

Recipe: existing-only Azure CLI configuration/operational change, not a package
release or infrastructure deployment. Back up encrypted web settings, check
current billing controls and notebook idleness, enable only `Chat__Enabled`,
resume the existing capacity and verify delegated chat with a bounded question.
Any required delegated user consent must be completed by the user; no automatic
permission grants, role expansion, identity substitution or fallback.
Preserve all code, News, case/scenario state, source freshness and network settings.
No new dataset publication, scenario, schedule, SKU or resource is implied.

The owner explicitly chose leaving F2 running until they ask for it to be paused,
at the reviewed approximately GBP 0.29/hour base rate. On failure, restore
the original chat flag and pause this capacity if this operation resumed it.
On success, follow the owner's chosen running period.

## Preparation and validation proof

The existing target/context is unchanged: subscription
`ME-MngEnvMCAP246494-sagoudie-1`, tenant
`b1687307-eff6-4c06-98a5-b11dd5b1c503`, operator
`sagoudie@MngEnvMCAP246494.onmicrosoft.com`, Sweden Central.
No new resources or quota changes are required.

At 14:32 UTC the existing F2 was Paused; both notebooks had zero active jobs with
no unread job pages. The existing published item is DataAgent
`bf7a9c84-6bf5-4be1-a966-fc0ecfb37bf5`, SupplyGuard Read-only Analyst.
All 41 API settings are encrypted with current-user DPAPI in
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\chat-enable-20261117\settings-before.dpapi`.
Original `Chat__Enabled=false`, slotSetting=false, with expected workspace/agent IDs
and Entra Instance preserved. No secret value was displayed.

After reloading the Fabric controls, Spark on-demand was Off at
14:33:24.218 UTC. Capacity overage was Off, threshold 0 CUhr at
14:33:40.839 UTC; the rendered fabric-switch is explicitly labelled Off.
No billing feature was changed.

The current deployment remains `b56f2e95-3a47-4e31-a122-1ab393005944`.
Authenticated workspace is current, 50 medicines, release
`sg-1a83df71f67f7087f60d7462`.
Case/user/scenario fingerprints are unchanged:
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8`,
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`,
`baeba8d351db6a038790abd3c03d7efb7879485bef71132d5cebee65c9d281d1`.

### Execution and recovery

Only set `Chat__Enabled=true` on the existing web app, preserving every other
setting and slot flag. This restarts the web worker; allow bounded cold-start
recovery without SQL/network changes. Resume only the scoped existing F2, verify
Active, recheck chat configuration and use the explicit delegated consent route
only with user-led consent if required. Ask at most one initial read-only supply
question, pinned to the current release; independently compare the answer with the
verified serving dataset before claiming it is working.

If execution or runtime acceptance fails, reset only the chat flag to its original
false value and pause the capacity this operation resumed; do not overwrite
concurrent settings, change roles/consent automatically, or switch providers.
On successful acceptance leave F2 Active as explicitly requested, document ongoing
billing and the existing midnight observation-expiry boundary.

### Section 7: Validation proof

17 November 2026, approximately 14:36 UTC: `enable-chat.ps1` passed the PowerShell
parser. Exact SHA-256 comparison confirmed all seven existing API/Core/frontend
artefacts match the currently deployed validated release; no code build/deployment
is needed for this single-setting change.

The shared `validate-deployment.ps1` passed all five checks using the existing
`infra\fabric.bicep`, group scope and previously resolved Fabric parameter file:
CLI, authentication, Bicep compilation, ARM validation and what-if. The first
generic invocations targeted the unrelated full-app template with wrong scope/
unresolved parameters; those read-only checks failed and were corrected to the
actual existing Fabric target. No infrastructure was applied. The helper's
human-readable what-if counters are not treated as a proposed resource delta.

Policy assignment readback returned no target/inherited assignments. Static review
confirms no generated/changed role, identity, network, SQL or compute-SKU resource.
Existing delegated scopes remain unchanged; consent will be user-led if needed.
Only the flag `Chat__Enabled` and the existing capacity state may change.
Encrypted recovery and compare-every-setting/slot checks are present; failure
cleanup restores the flag and pauses capacity if resumed by this operation.
No scenario/publication approval or billing-gate extension is included.

### All validation checks pass

- [x] Core validation: CLI/authentication and shared read-only build/ARM
  validate/what-if helper. No infrastructure template will be applied.
- [x] Docker build: not applicable; no container/package changes.
- [x] Azure Policy validation: inspect existing assignments; no SKU, region,
  network, identity or resource additions.
- [x] Static role boundary: no generated/changed role assignment. Existing chat
  requires delegated DataAgent.Read.All/DataAgent.Execute.All; no app-only fallback.
- [x] Runtime/tool check: existing hosts remain .NET 8; no Node server or frontend
  build is deployed. Local `node` now resolves to v26.13.0, but it is not a target
  runtime and is not used by this configuration-only operation.
- [x] Wrapper syntax, encrypted backup, exact single-setting delta and rollback
  reviewed; current billing switches and source fingerprints captured.

### Enablement applied; waiting for user-led delegated sign-in

At 14:39:52 UTC the execution wrapper confirmed only `Chat__Enabled` changed to
true; all other 40 setting values and all 41 slot flags were preserved.
The existing F2 was resumed and confirmed Active. It is intentionally left active
per the owner's explicit running-period choice; ongoing billing applies.
No application package or infrastructure was deployed.

The old web worker initially served its cached disabled configuration. One explicit
web-only restart was requested; at 14:45:57 UTC the replacement endpoint returned
`loginRequired=true` with the explicit delegated-access notice. The browser is on
the expected tenant's account picker for the existing web client and only the
previously implemented Fabric Read/Execute scopes plus OpenID sign-in scopes.
The user must select their account and review any consent prompt themselves.
No grant, role expansion, identity substitution or inference was performed.

Live API identity-role readback matches the existing five assignments. The bundled
diagnostic script's obsolete deployment-list command failed; the supported
deployment-log list had already confirmed the unchanged deployment. AppLens and
the bounded SCM log request timed out; neither was used to justify a configuration
workaround. The direct application response confirms the new flag is active.
Evidence is in `files\chat-enable-20261117` under the session artefact directory.
Runtime answer acceptance is still pending, not a working-chat claim.

### Failed runtime acceptance and completed recovery

The delayed first sign-in callback failed with a missing correlation cookie after
the account-picker flow had been open for over 20 minutes. A fresh same-account
sign-in succeeded without code, policy or permission changes.
At 15:11:02 UTC `GET /api/chat` returned `available=true`, `mode=fabric` and
`loginRequired=false`; the user-facing panel was enabled.

Exactly one stock-cover question for Amoxicillin MED-1042 was submitted through
the real production chat UI at 15:11:38.811 UTC. The upstream MCP exchange returned
HTTP 200, but the application rejected the result with InvalidDataException and
returned 503. Existing logging records only the exception type, not enough to
distinguish the fixed unsuccessful-tool-result/empty/oversized-answer checks.
Do not claim a working answer or a specific response-shape root cause yet.
The verified comparison values are 6,324 units and 402.4287 units/day at
17 November 00:00 UTC, or approximately 15.7 days excluding receipts.

Per the approved failure cleanup, `Chat__Enabled` was restored to false and F2
independently confirmed Paused at 15:15:19.309 UTC. No application deployment,
permission/role grant, fallback, dataset/scenario write or extra model question
was performed. Current source and UI stay unchanged. `rollback.json` captures
the completed recovery. A code correction and further paid acceptance need
separate owner approval.

---

# SupplyGuard prevention-first production release - 17 November 2026

Status: Deployed / Verified

Publication source hash: b0de7e5a136a8b1258c086b40668795969bfbd9d2abf5787675f271a94e53840

## Current owner request

The owner approved the local preview and explicitly requested pushing it into the
production app. Reuse the established SupplyGuard subscription/resource group and
Sweden Central hosts. Preserve the newer live delegated Fabric-chat/research code,
today's authentication correction, News work, existing cases/approvals/receipts and
saved hypothetical results.

Recipe: existing-only `azcli` application release. Reconcile source first, validate
the merged API/Core/Functions/frontend consumers and back up exact live site packages,
encrypted settings and immutable dataset/case fingerprints before changing anything.
Deploy schema-1/schema-2-compatible consumers before a version-2 publication.
Never deploy the local fixture provider/configuration or substitute its payload for
a Fabric execution.

The owner separately approved one paid pilot/full Fabric publication after the app
release, with pause even on failure. No schedule, new resource,
permission change, external message or new what-if run is implied. Pause F2 after
owned publication even on failure. No GitHub push/merge is implied by deployment.

## Preparation and validation proof

Source reconciliation, fresh live readback and coordinated-release validation completed.

The newer delegated Fabric-chat/research source has been reconciled from checkpoint
`b3692f2`, retaining the prevention/News implementation, the corrected scenario
notebook-specific submission route and the narrow SQL startup-reset retry. No
wholesale checkout copy or edit to another checkout was made. Existing delegated
scopes/consent UI are retained; token acquisition names the OIDC scheme explicitly.
The approved Entra cloud Instance setting is now a startup prerequisite.

Fresh readback: exact existing tenant/subscription/operator, API/Functions Running,
F2 Paused. The live deployment is unchanged at `2261393d-6781-4e53-b59b-9c2e2022cb39`.
API backup ZIP SHA-256 `697fb2f7db5786af515bc4272ca70e1329f8f7f4ffebb0e3e5cf2e5428404154`;
both host settings are DPAPI-encrypted in the release evidence directory.

**Owner-approved Functions recovery exception:** fresh package download through
SCM is unavailable and direct deployment-storage reads are blocked by existing
network rules. No network/permission/basic-publishing change was made. The owner
explicitly approved using the archived validated 27 October Functions release,
not claiming it is a freshly verified copy of current bytes. The 132-file recovery
ZIP is preserved with SHA-256
`e5aa90b45b6c0f311452aab8ee32c531f1fffdb87ac436a740bbea7325c755b4`.
Host runtime is Running; no Functions writes appeared in the past seven-day activity
read. Settings remain separately backed up.

Pre-release case/user fingerprints are unchanged at
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8` /
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`.
The original v4/v5 cases/receipt and three open/v1 cases remain; scenario collection
hash is `baeba8d351db6a038790abd3c03d7efb7879485bef71132d5cebee65c9d281d1`.
Existing baseline stays `sg-05258de30c4fc3406b534811`,
SHA-256 `d3bda9999b84a1921287708375a5bcb8126081c3ef52eff014d292667ec4be70`,
until the separately approved version-2 publication succeeds.

### All validation checks pass - coordinated production release

- [x] Reconciliation: delegated Fabric chat/research preserved, no Azure OpenAI
  fallback reintroduced; News/prevention/history retained; corrected scenario
  submission and narrow SQL retry preserved.
- [x] Core tests 82, Python tests 25, frontend tests 27; API/Functions Release
  compilation/publish and frontend type-check/build pass.
- [x] Actual local current/historical HTTP journeys and Edge News/prevention/
  research-control journeys pass against the reconciled source. No external
  regulator request, paid News search or model question was used.
- [x] Exact API ZIP backup and encrypted settings for both hosts captured; owner
  explicitly approved archived validated Functions recovery instead of claiming
  a fresh private-package backup.
- [x] API and Functions contain identical new Core DLL bytes. API delta has exactly
  seven files under verified root/`wwwroot` paths, no local data/settings.
  Functions package contains all 132 files including extension payloads.
- [x] Live profile/provider/Entra Instance preserved; no new settings required;
  startup inference probe disabled; SCM basic publishing remains false on both hosts.
- [x] F2/Sweden Central initially Paused; Spark on-demand Off observed at
  12:27:45 UTC; capacity overage Off/0 CUhr at 12:27:58 UTC.
- [x] Existing-resource/static-role boundary unchanged; no infrastructure, role,
  SQL schema/tier, authentication-policy or network deployment.
- [x] Shared azcli read-only ARM validation and final release-recipe review.

### Section 7: Production validation proof

17 November 2026: `dotnet test` = 82 pass; reconciled API publish and Functions
publish pass; frontend `npm test` = 27 pass and `npm run build` succeeds.
Python 25 tests and original Replay/approval/idempotency/forecast/chat/scenario/News
guards passed during the immediately preceding local stage; changed integration
was then exercised by `Test-Prevention.ps1`, `check-news.cjs` and
`check-prevention.cjs` (research responses synthetic/mocked, no external calls).
No dependency was upgraded: MCP Core 1.4.0 matches the live dependency manifest.
Production hosts remain .NET 8; Node 24 is a frontend build tool only.

API delta SHA-256 `3f5e2e36d6fbd6f1013b89268f6bd15c9de923ea4df101e192a8ba35060d54b3`:
API/Core DLL/PDB, `wwwroot/index.html`,
`wwwroot/assets/index-C-sPpds9.js`, `wwwroot/assets/index-Ca2OMUk3.css`.
The generated API dependency/runtime manifests match current live bytes and are
not replaced. All other site assets remain through no-clean deployment.
Functions ZIP SHA-256
`6b1b30dc5dfbf13d2833496987a837b3062f5419e0238bf23e0e9cd77bf4efb8`.
At 12:34 UTC the shared helper passed CLI/authentication, Bicep compilation, ARM
validation and what-if. Its human-readable property-word counters are not treated
as resource counts; no infrastructure template is being applied. Deployment wrapper
syntax passed; current-first-phase/source-hash guards and all recovery artefacts exist.
Evidence/recovery:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\production-prevention-20261117`.

### Execution and recovery recipe

Use the established subscription `837e8181-490b-4b26-88de-1e3a895924e0`,
resource group `rg-supplyguard-dev-def4`, Sweden Central API
`app-supplyguard-dev-def4` and Flex Functions `func-supplyguard-dev-def4`.
Do not reapply any infrastructure template.
Deploy the backward-compatible complete Functions package while the API still
serves the version-1 baseline, through the
documented CLI Flex package/OneDeploy route, not a basic-auth ZIP publishing change.
Then stop the web app and confirm requests no longer reach its old worker before
replacing mapped assemblies. Deploy the seven-file API delta no-clean, then start the web app and allow a bounded
cold-start recovery window without repeatedly restarting SQL or changing auth.
On application failure restore the exact API backup; use the owner-approved archived
Functions recovery only if needed. No baseline write occurs until compatible
consumers are healthy.

Verify actual new backend/history JSON and authenticated workspace/readiness, not
only deployment status/old health. Then invoke one current-source-bound pilot/full
publication with an independent outer pause, refusing missing resources or active
jobs. Confirm live 35/10/3/2 cohorts, all case/scenario fingerprints and F2 Paused.
No new scenario, paid inference/News test, automatic schedule, GitHub push or merge.

### Consumers deployed; approved data publication completed

The Functions Flex package command completed successfully through Entra with no
basic-publishing change. The restarted host is Running and all six expected
functions are indexed. Its private package bytes were not downloaded for a fresh
post-deployment hash audit; the uploaded local package/identical Core hash and host
index are the available evidence, consistent with the owner-approved recovery exception.

API deployment `b56f2e95-3a47-4e31-a122-1ab393005944` completed at 12:39:08 UTC.
The first startup failed in the SQL managed-identity authentication path, then
App Service's replacement started at 12:44:28 UTC without settings/SQL/network changes.
The bounded deployment wrapper confirmed fresh health at 12:44:43 UTC.
Authenticated workspace/readiness and the actual new historical JSON endpoint
return 200 at 12:45; history is explicitly read-only, not an old SPA HTML fallback.
The existing version-1 baseline is still accepted, proving consumer-first compatibility.

All seven API delta files match their release hashes; all other 100 site files are
identical to the backup (107 total files after adding two new hashed assets).
All 41 API settings and all 15 Functions settings are unchanged, including slot flags.
Managed-identity role readback confirms existing resource-scoped storage, Key Vault,
OpenAI and exact-capacity operator assignments; no role was created or expanded.
Case/user/scenario fingerprints still match the pre-release values. News configuration
is 200 and the restored research route rejects an unknown medicine before any
external request. No live model/News/regulator query was made.

The approved publication wrapper required this compatible-consumer proof, the
unchanged new API deployment, exact generator bytes, initially Paused F2, idle
notebooks, the approved private endpoint and existing bounded pool. A one-use
attempt marker prevents replaying the paid approval. This approval is consumed;
this completed phase does not authorise another publication.

### Final publication and production acceptance

The pilot `5a664c1d-b293-44d6-931b-6233394c82b6` and full job
`0a70f91b-0a43-495f-843b-b27f2fa48cad` completed without resubmission.
The full schema-2 release `sg-1a83df71f67f7087f60d7462` was published at
13:15:14.050901 UTC: 1,246,600 serving bytes, SHA-256
`4083ee122d9e19a27409661312133d1ddb7248e48c37866e97e2538a363cf535`,
1,543,868 records across 16 tables, including 15 supply signals and 962 planned
receipts. Source hash remains the exact approved `b0de7e5a...e53840`.
The manifest records the correct workspace/Lakehouse, private DNS and successful
private read/write verification. No local fixture was uploaded.

Publisher pause completed at 13:17:14.827 UTC; independent outer cleanup confirmed
Paused at 13:17:15.472 UTC, followed by a separate ARM Paused/F2 readback.
At 13:17:42 UTC authenticated workspace/readiness were 200 while F2 was paused.
The live release/hash match publication evidence. All 50 medicines have 156 history
points, 26 forecast weeks and planning evidence: 35 stable, 10 positive-stock
warnings in weeks 6-8, three positive-stock near-term risks and two zero-stock
shortages. Historical JSON is 200 with `readOnly=true` and the same release.
The live dashboard shows Shortage prevention, 13 prospective warnings, two recorded
shortages, dated evidence and explicit assumed-receipt limitations.

Complete case/user/scenario hashes match the pre-release values above. All five
case versions, the original receipt and the pandemic result hash remain unchanged;
old cases/results retain their original source. Both hosts are Running, all six
Functions remain indexed, and SCM basic publishing remains false on both hosts.
News configuration is 200; no live question, regulator search, News refresh,
case mutation or new scenario was used for this acceptance. Delegated Fabric chat
is preserved but not asserted available with F2 paused; no fallback or consent grant.
The scenario billing gate remains expired and new paid runs unavailable.

Observations remain dated 17 November 00:00 UTC and expire at 18 November 00:00 UTC.
After expiry the user can explicitly open verified read-only history; no automatic
refresh or schedule was added. The archived Functions recovery exception still
applies; do not roll incompatible old consumers over a schema-2 pointer.
Live endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/.
Final evidence is retained beside `publication.json`, `final-capacity.json` and
`production-acceptance.json` in the release evidence directory above.

---

# SupplyGuard prevention-first implementation - 17 November 2026

Status: Locally verified; hosted deployment validation blocked

## Scope and approval

The owner approved proceeding with the recommendations from `usecase.md`, with
progress updates. Implement the recommended first increment locally: a synthetic
portfolio with usable stock today and credible future disruption signals, one
consistent receipt-aware shortage projection, a prevention-focused worklist and an
explicit historical read-only workspace path. Preserve the existing Nordic shell,
News work, chat/simulations and version-bound human approvals.

Do not silently label expired data current or weaken the strict actionable-data
reader. Corrupt/unverifiable data stays unavailable. Existing cases/receipts and
saved hypothetical results remain immutable and tied to their original source.
Clinical scoring, therapeutic substitution, external supplier contact and regulatory
submissions do not gain additional autonomy in this increment.

No Azure/Fabric resume, paid inference/publication, live deployment, new permission,
schedule, push or merge is authorised by this local implementation stage. The live
build is newer than this worktree; preserve and account for that integration boundary
before any future release. Do not edit another checkout.

## Implemented local scope

- Generator `2.0.0`, serving schema 2: 16 tables, with dated `supply_signals` and
  `planned_receipts` in addition to the prior 14. Actual measured outputs are
  35 stable, 10 positive-stock warnings in weeks 6-8, three positive-stock near-term
  risks and two existing shortages. The mix was checked across winter/summer dates.
- New receipt-aware case projection is bound into immutable source fingerprints.
  No shortfall in the horizon is represented by a nullable date, not an invented
  stockout. Legacy sources omit the new outlook field and retain their old hashes.
- New worklist separates recorded stock, future shortfall, source evidence and
  an illustrative 28-day sourcing/review allowance. A past calculated deadline
  becomes "Immediate review", not an impossible retrospective instruction.
- Explicit historical read-only endpoint and opt-in UI, without automatic success
  fallback or weakening the strict current-data endpoint. Case mutations, stale
  case evidence, local current-grounded chat and new paid runs are gated.
- Development+Replay-only `LocalFixture` provider and fixture writer allow full
  local end-to-end checks without Fabric/Azure/model requests. Production rejects
  this provider. The fixture's connectivity flag is synthetic test metadata, not
  an actual private-network attestation.
- News work, Nordic layout, mounted chat and saved simulation views are retained.
  No clinical/scoring/substitution/allocation-policy or communications autonomy changed.

### All validation checks pass - local implementation scope

- [x] Core tests: 80 pass, including old-source compatibility, prospective case
  projection, null no-shortfall dates, historical corruption/future/backdated rejection,
  known-at signals and receipt reconciliation.
- [x] Python tests: 25 pass, including measured 35/10/3/2 cohorts, physical stock
  conservation, no future-known notice leakage and existing what-if conservation.
- [x] Frontend tests: 27 pass, including separate current/future/unknown states,
  review deadlines, known evidence and unchanged navigation/summary semantics.
- [x] API/Functions Release builds: zero warnings/errors; frontend type-check/build.
- [x] Real local HTTP: 24 prospective/historical guards pass, including actual
  source-pinned case investigation, selected-dataset chat and corrupt-history rejection.
- [x] Existing Replay journey, forecast, chat, scenario and News guards pass,
  including approval requirements, idempotent receipts and source invalidation.
- [x] Edge: actual local data, 13/2/50-row filters, dated evidence, preserved chat/
  News, explicit historical opt-in, disabled stale case/scenario controls and current
  retry without historical fallback. Four viewports (375, 768, 812 landscape, 1440)
  have no horizontal page overflow; reduced motion and keyboard-native controls.
  Desktop and mobile output inspected with UI/UX Pro Max accessibility guidance.
- [x] No added dependencies, new cloud resources/roles, Azure/Fabric operations,
  paid inference/publication, external messages, source push or merge.
- [x] Publisher now requires a Validated **current first phase** and the exact
  combined generator source hash. Offline routing tests prove historical approval
  cannot publish this changed schema. Candidate source hash:
  `b0de7e5a136a8b1258c086b40668795969bfbd9d2abf5787675f271a94e53840`.
- [ ] Hosted release validation: blocked pending newer-source reconciliation and
  a separately approved coordinated application/source-contract rollout.

### Section 7: Local validation proof and release blockers

Commands: `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release`,
API/Functions Release builds, `python -m unittest discover -s fabric -p 'test_*.py'`,
`npm --prefix frontend test`, `npm --prefix frontend run build`,
`scripts\Test-Prevention.ps1` in current/historical modes,
and existing `Test-LocalJourney`, `Test-Forecast`, `Test-Chat`,
`Test-ScenarioPlanning`, `Test-News` scripts against isolated local Replay.
`scripts\Test-FabricOrchestration.ps1` additionally passes the source-bound
publication-approval guard and existing operation/job routing checks.
Headless Edge `check-prevention.cjs` passed the real API/UI journeys; no live data
or News corpus was acquired. Final builds produce `index-SP0p47xC.js` and
`index-DXeIjVgW.css`. Local source/artefacts are preserved; generated fixtures,
ledgers and screenshots live in the session directory, not committed source.

The actual live build is still `2261393d-6781-4e53-b59b-9c2e2022cb39`, containing
newer delegated Fabric-chat/research source than this worktree. That source checkpoint
was inspected read-only (`b3692f2`); it was not overwritten or copied wholesale over
the uncommitted News work. A hosted release must reconcile both implementations and
preserve today's approved `Authentication__Instance` setting.

Do not publish schema 2 while the live reader only accepts schema 1. API/Core/
Functions and frontend source-contract consumers must be released together before
an independently approved paid version-2 publication. Current provider integration,
live authentication, model access and Azure policy/RBAC are not revalidated by these
local checks. Do not mark the hosted deployment Validated until those gates are met.
Azure validation was invoked for the local hand-off and stopped at the known hosted
release blockers; no infrastructure preview or cloud operation was run in this stage.
Node 24 remains the local/CI frontend build major; production serves static assets
from the existing .NET host, not a new Node runtime. No runtime upgrade was applied.

Current preview: `http://127.0.0.1:5262`, loopback only, explicitly Local Development
Replay with verified synthetic fixture data and disabled paid integrations.
The detached preview process is intentionally retained for the user's review;
all bounded historical/legacy HTTP/UI helper processes were stopped.
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\prevention-20261117`
and the session's `files\ui-validation` directory.

---

# SupplyGuard manual baseline refresh - 17 November 2026

Status: Published and verified - 17 November 2026, 11:12 UTC

## Completed refresh

The approved unchanged publisher ran once, with pilot
`d827671c-f497-4c83-90dc-ae0610ae7ea2` followed by full job
`a1a2d448-25e8-4fac-a5ac-6b00f11607c6`.
Full release `sg-05258de30c4fc3406b534811` was privately published at
11:10:35.589438 UTC: 1,112,031 bytes, SHA-256
`d3bda9999b84a1921287708375a5bcb8126081c3ef52eff014d292667ec4be70`,
1,542,701 records across 14 tables, 50 medicines, 156 history/26 forecast weeks.
AsOf is 17 November 00:00 UTC; the existing 24-hour policy therefore expires it
at 18 November 00:00 UTC. No old payload was retimestamped.

The publisher confirmed F2 Paused at **11:12:23 UTC**; independent outer cleanup
confirmed Paused at **11:12:24 UTC**, and ARM readback remains Paused at 11:12:58.
Authenticated workspace/readiness both return 200 while F2 is paused; the open
dashboard shows the signed-in user and no visible error. All five case-evidence
payload hashes, original versions/receipt, complete case/user hashes and saved
scenario collection match the pre-refresh values. No scenario was run.
Case SHA-256 `89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8`;
user SHA-256 `d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`.
The 16 November pandemic output remains pinned to its original baseline.

Current deployed build `2261393d-6781-4e53-b59b-9c2e2022cb39` is unchanged.
No application/Functions deployment, role, SQL, network, new resource, inference,
News request, recurring schedule or additional scenario approval was introduced.
Today's authentication fix remains intact. No scenario billing gate was extended.
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\signin-20261117`.

## Current scope

The owner explicitly approved one fresh synthetic dataset publication, including
the existing pilot validation, on the existing F2 capacity, followed by pause even
on failure. No recurring schedule, expiry relaxation, new resource, scenario run,
case/approval mutation, model/News request or application deployment is authorised.
Preserve the currently deployed build `2261393d-6781-4e53-b59b-9c2e2022cb39` and
today's approved Entra Instance-setting correction.

Recipe: existing `scripts\Publish-FabricScenario.ps1`, `azcli` operations only.
Subscription `837e8181-490b-4b26-88de-1e3a895924e0`, resource group
`rg-supplyguard-dev-def4`, Sweden Central capacity `fabsgdevdef4`;
workspace `20eee20c-3de0-4ff4-9e49-fa97788979cf`, Lakehouse
`f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2`.
Validate the unchanged publisher/generator/notebook, current target, paid-billing
switches and current identities before resuming compute. Publish with today's
actual UTC date, never retimestamp an old payload. Preserve baseline provenance
and saved scenario separation. Verify the resulting authenticated dashboard/readiness,
case fingerprints and independent Paused readback.

## Preparation and proof

No Fabric resume or publication has started.

### All validation checks pass - 17 November refresh

- [x] Core azcli validation: shared CLI/auth/Bicep/ARM validate/what-if helper,
  isolated `infra\fabric.bicep`, read-only preflight only; no infrastructure deployment.
- [x] Docker/application builds: not applicable, no application/package/dependency changes.
- [x] Functional baseline checks: 24 Python tests and all offline Fabric routing/
  completion-evidence guards pass; today's notebook definition prepared without cloud writes.
- [x] Static roles: unchanged resource-scoped publication role, no new role assignment.
- [x] Current target: exact tenant/subscription/operator, initially Paused F2/Sweden Central.
- [x] Both notebooks idle, no continuation token; existing workspace, Lakehouse,
  baseline/what-if notebooks and private Blob endpoint identities verified.
- [x] Current billing portal: Spark on-demand Off (checkbox false) at 10:47:33 UTC;
  capacity overage Off (switch false), 0 CUhr threshold at 10:47:47 UTC.
- [x] Final preflight, independent pause/recovery wrapper and evidence capture.

### Section 7: Refresh validation proof

17 November 2026:
`scripts\Test-FabricOrchestration.ps1` passes all offline tests.
`python -m unittest discover -s fabric -p 'test_*.py'`: 24 pass.
Dry-run `Publish-FabricScenario.ps1 -AsOf 2026-11-17` prepares a notebook only.
Publisher SHA-256 `4394f472c06e2d166e16977b2a46041d90a2ab388e50eacfe2073d463a5de11a`
and combined raw generator/notebook hash
`52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`
match the previously validated release exactly; source/template diff is empty.
The existing publisher user has Storage Blob Data Contributor at the serving
container, not a new account/subscription-wide grant.

The private Blob managed endpoint is Approved/Succeeded for the exact existing
storage account. Spark settings/pools reads while Paused returned 404, so validate
the existing pool after resume before invoking the unchanged publisher. Abort on
missing/mismatched resources; never let a missing item trigger provisioning.
Saved scenario collection hash before refresh:
`baeba8d351db6a038790abd3c03d7efb7879485bef71132d5cebee65c9d281d1`.
It contains only the completed pandemic and earlier failed run; neither owns capacity.

This is the owner's approved new synthetic baseline, not a retimestamp of old data.
It will have AsOf 17 November 00:00 UTC and retain the existing 24-hour reader policy.
The current app/newer Fabric data-agent item are not overwritten or reconfigured.
No inference/scenario acceptance is authorised. Failure must independently pause F2.

10:49 UTC: the shared validation helper passes CLI/authentication, Bicep compilation,
ARM validation and what-if. Its human-readable property-word counters are not treated
as resource counts; this operation applies no infrastructure template at all.
No new capacity/storage/role is requested. Existing static resource-scoped role and
Sweden Central placement are unchanged; current ARM preflight reports no policy denial.
The session execution wrapper independently verifies initial Paused/F2 identity,
unchanged source hashes and idle notebooks, resumes only that capacity, checks the
existing bounded pool, invokes the unchanged publisher once and pauses in outer
`finally`, in addition to the publisher's inner pause. It refuses missing resources.
All five existing cases were read through authenticated evidence endpoints at 10:48:
original versions 4/5 and three versions 1, with the original sole receipt. Their
complete evidence payload hashes are retained for the post-refresh comparison.

---

# SupplyGuard medical supply-chain news - 16 November 2026

Status: Deployed and verified - 16 November 2026, 17:55 UTC

## Final News acceptance

Final deployment `2e1a8b89-2565-449f-9fdc-1e67361629a4` completed at 17:49:31 UTC.
The web worker was stopped before replacing mapped assemblies and started afterwards.
All seven target files match the validated package; the other 92 files from the
immediate 97-file recovery point are hash-identical (99 final files including two new
hashed static assets). No further settings, identities, roles or resources changed.

Cold startup failed once with SQL TCP-provider login error 0 ("Success") in the
unchanged case-store initialisation path. A bounded health wait confirmed recovery at
17:53:46 UTC without SQL, networking, credentials, retry-policy or additional restart
changes. Deployment status alone was not treated as runtime readiness.

The separately approved second briefing succeeded at 17:54 UTC: **five cited AI
briefings**, three matching provider thumbnails loaded, two explicitly labelled
missing-image slots. Strict schema, date/citation/copy guards and optional source
navigation instrumentation passed. No provider article/model payload was saved as a
fixture or evaluation corpus. The earlier failed request used its own separately
approved five-search/one-summary budget; the retry used only its further approved
five-search/one-summary budget. No additional paid request is scheduled or running.

At 17:55: authenticated workspace, readiness, chat and scenario configuration return
200. Chat remains `azureOpenAi`/available. Five-case SHA-256
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8` and user SHA-256
`d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15` are unchanged.
The verified reader still serves `sg-78dfb07ba896d7b679f78ce7`, SHA-256
`ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
observed 16 November 00:00 UTC. No baseline write or freshness extension occurred.
The completed pandemic and earlier failed run remain the only scenario records;
neither owns capacity. Existing OpenAI User role and SQL Online/S0 are unchanged.

**Capacity observation:** F2 was Paused at 17:50, but Active at 17:55. Azure Activity
Log identifies a separate owner-account resume at 17:52:25 UTC, correlation
`353166fd-ec27-4471-afba-396323a8ed93`. This was not a News operation; no new scenario
was submitted here. The separately resumed capacity was left untouched.

The live browser is open on the compact News page: local headline/publisher filter,
topic/date controls above a keyboard-scrollable illustrated list, nearby publishers/
source dates and optional relevance detail. All three supplied images loaded.
No new Microsoft branding, raw-article archive, automatic refresh or case/forecast
action was introduced. Source changes remain local; no push/merge to main was made.

## Owner-approved formatter correction and second bounded briefing

The first request at 17:29 UTC proved keyless Web IQ and model access: all five News
searches completed before one existing-model request, which returned HTTP 200.
The application rejected the generated text at its presentation-validation guard;
the original wording did not distinguish missing text from an overlong field.
No actual article/model payload was retained for replay or evaluation.

The owner separately approved the formatter fix, deployment and **one further**
bounded briefing (at most five News searches and one model summary).
Use strict JSON Schema with required fields and supplied citation-ID enum, concise
prompt targets, bounded presentation headroom (140/900/400 characters) and no text
truncation. Azure documents `maxLength` as unsupported in structured output schemas,
so keep deterministic server-side bounds and do not send unsupported schema keywords.
Missing/oversized text errors record lengths only, never provider content.
Date filtering, known/unique citations, verbatim-copy limits, input/output/request
budgets, no-cache/no-write safeguards, credentials and all resources are unchanged.
The owner subsequently requested a compact top search area and a scrollable illustrated
news list. Preserve the Nordic shell, move long disclosures below the list and use only
the matching optional `thumbnail.url` returned for each cited source. Unsafe/missing or
failed thumbnails show a labelled neutral image slot, never a stock/generated photo.
Images load directly with no referrer; do not proxy, archive or make paid Image Search
requests. A small local headline/publisher filter never becomes a provider query.
This changes API/Core assemblies and the frontend, so update four DLL/PDB files at the
application root and exactly three static files under the existing `wwwroot` child.
Stop the web worker before replacing mapped assemblies, then start it. Do not reapply
templates or change settings/roles.
Run the next live request only once; the initial request's budget is already consumed.

Reference: https://learn.microsoft.com/azure/foundry/openai/how-to/structured-outputs

### Formatter/list validation proof - 17:46 UTC

- 77 C# tests pass, including strict schema/known IDs, bounded full-text headroom,
  unchanged copy limits and optional matched thumbnails with unsafe URLs excluded.
- API/Functions Release builds: zero warnings/errors. Frontend type-check/build
  and all 24 existing frontend regression tests pass.
- Eight local News HTTP guards pass. Updated headless Edge synthetic-only journeys
  pass: eight-row single-column list, matching/missing/broken thumbnails, local
  filtering without a paid request, compact controls above the list, keyboard
  scrolling, four viewports, explicit refresh failure and preserved chat.
- The local fixture screenshot was reviewed; all temporary local helpers stopped.
  No additional provider request or real-article fixture was used.
- Package `news-list-final.zip` contains exactly four application-root DLL/PDB files
  and three static files under `wwwroot`; SHA-256
  `54cea3503c9a80121674e2527dfd8419cf0ea18c34d4d28918dc71fdd2409a59`.
  Frontend: `index-BOw_8qxv.js`, `index-BhQYCeW0.css`.
- Existing 97-file site backup `final-news-live.zip` is the immediate recovery point;
  original 95-file pre-News backup and encrypted settings are also retained.
- No new resources, roles, settings, dependencies or network/auth changes.
  Existing policy and static identity reviews remain applicable.
- Core CLI/auth/Bicep/ARM read-only preflight will be rerun before deployment;
  Docker remains not applicable and no infrastructure template is being applied.

17:47 UTC: the shared CLI/auth/Bicep/ARM validate/what-if helper passes again.
There is no infrastructure execution; the same provider-managed endpoint/internal-ID
what-if noise recorded above is not a proposed ZIP change. All current application,
UI, static identity/policy, artifact layout and recovery checks pass. No unresolved
validation error or additional live request remains in preparation.

## Current stage: News application release

The account-only stage below is complete. Deployment
`supplyguard-webiq-onboarding-20261116` succeeded at 16:32:24 UTC, creating only
`webiq-supplyguard-dev-def4` (global, G3, statistics disabled) in the approved
subscription/resource group. The connected Production profile permits News, 15 QPS.
Web IQ AppID: `EE9EA528858CE4736F8BF1A0BA40FC9FB1929C51`.
After separate explicit approval, the existing API managed identity client ID
`50653d95-7ab8-4f1e-9f2f-bc6defba60f4` was bound through the visible Entra UI;
the binding row was verified at 16:42:42 UTC. No key was revealed or copied.
Runtime managed-identity acceptance remains unproven until the bounded live request.

The owner explicitly approved implementing and deploying this News page and one
user briefing: **at most five News Search calls and one existing-model summary**.
No live News Search requests have been made during preparation. Synthetic fixtures
only were used for tests; no actual retrieved articles become fixtures/evaluation data.

Recipe: `azcli`, existing App Service code update only, no infrastructure reapplication.
Target: `app-supplyguard-dev-def4`, Sweden Central, subscription
`837e8181-490b-4b26-88de-1e3a895924e0`, resource group `rg-supplyguard-dev-def4`,
tenant `b1687307-eff6-4c06-98a5-b11dd5b1c503`.
No new resources or roles in this application stage; preserve the account/profile
already provisioned. Do not reapply existing Fabric/SQL/Functions/App Service Bicep.

### Application implementation and functional verification

Verified locally at 17:08 UTC on 16 November 2026:

- 72 C# tests, including synthetic keyless News authentication, fixed public queries,
  date filtering (never crawl-date freshness), unsafe URLs, strict citations,
  copied-text limits, no shared cache, malformed-provider failures and trusted pings.
- API and Functions Release builds: zero warnings/errors; frontend type-check/build
  and all 24 frontend regression tests pass.
- Eight local News HTTP guards, 21 existing chat guards and 11 scenario guards pass.
  Development cannot request paid News or invent a fallback feed. No ledger changes.
- Headless Edge: five-page/deep-link navigation, four viewports (375, 768, 812 landscape,
  1440), reduced motion, no horizontal overflow, manual-only queries, filters,
  nearby publisher/source links, previous-briefing/error state and preserved chat.
- The UI/UX Pro Max web/accessibility guidance was reviewed; existing Nordic tokens,
  flag, fjord photograph, shell and mounted chat/scenario views are retained.
- No stock/forecast/case/patient/chat context is passed to the public provider/model
  briefing; no tools, raw-content archive or news-triggered writes are introduced.
- Requests are single-flight with a 60-second server budget; all-topics is five
  fixed searches, then at most one summary. JSON/input/output and citations are bounded.
  Source telemetry is limited to the documented HTTPS host/path, without bearer
  headers or automatic redirects. Original publisher navigation remains adjacent.

### Application delivery and recovery

Before changing the site, back up its exact current files and DPAPI-encrypt app
settings locally; record file hashes and read-only case/user/baseline fingerprints.
Upload only changed API/Core assemblies/symbols and the frontend index/new hashed
JS/CSS assets, through Entra-authenticated no-clean ZIP deployment. Keep old assets,
mountain image, Functions package, original data reader and case/approval ledger.
Keep SCM basic publishing disabled. Set only `News__Enabled=true` and the approved
`News__AppId`; do not change existing model, SQL, auth, networking or scenario settings.

Verify the new backend and authenticated workspace/configuration, not just deployment
status or an old worker's health. Execute the one bounded briefing in the actual
protected UI, without persisting/logging provider articles or creating an evaluation
corpus. If managed identity/profile access fails, stop: no API-key, CLI-token,
browser-token or expanded-permission fallback. A final AI briefing and source links
may remain in that user's view under the reviewed terms.

Recheck existing case/user fingerprints and baseline pointer; F2 must remain Paused.
News needs no Fabric resume and cannot extend the current baseline's
17 November 00:00 UTC expiry or alter the saved pandemic comparison.
On application failure restore exact backed-up files and only the changed News
settings; no database/Fabric rollback, auth weakening or other resource changes.
Do not push/merge source to main without separate authorisation.

### All validation checks pass - News application stage

- [x] Core validation: shared CLI/authentication/Bicep/ARM validate/what-if helper
  against the isolated existing `infra\webiq.bicep`; read-only, no template deployment.
  The application ZIP is an existing-site code update, not an infrastructure rollout.
- [x] Docker build: not applicable (existing managed .NET App Service ZIP deployment).
- [x] Azure Policy validation: current target/ARM preflight; no inferred exemption
  from an empty scoped assignment list.
- [x] Application builds, synthetic tests and local backend/UI functional verification.
- [x] Static role verification: no generated/changed role assignments in this stage;
  existing API identity/model relationship and approved Web IQ profile binding only.
- [x] Current endpoint/fingerprint/recovery backup and exact ZIP manifest.

### Section 7: News application validation proof

16 November 2026, 17:08 UTC: `dotnet test` = 72 pass; API/Functions Release
`dotnet build` = zero warnings/errors; frontend `npm test` = 24 pass;
`npm run build` = type-check and Vite success.
`scripts\Test-News.ps1`, `Test-Chat.ps1`, `Test-ScenarioPlanning.ps1` =
8 + 21 + 11 local HTTP guards; local helper stopped.
Headless Edge synthetic-only `check-news.cjs` passed four responsive viewports,
manual-only refresh, route/history, attribution, failure and preserved-chat journeys.
17:10 UTC: Azure CLI confirms exact Enabled subscription/tenant, app Running with
unchanged principal `5fc5d0e7-9588-4649-949d-59166952871d`, Web IQ account
Succeeded/global/G3, existing `gpt-5.4-mini` version `2026-03-17` Succeeded, F2 Paused.
Runtime Web IQ access is deliberately not yet asserted.

17:12 UTC: shared `validate-deployment.ps1` CLI/auth/Bicep/ARM validate/what-if =
OVERALL PASS. Machine-readable what-if has one existing account Modify, with only
provider-populated `properties.endpoint` and `properties.internalId` shown as property
deletions; no resource Create/Delete. The helper's text counter counts property words,
not resource changes. **No template is being applied in this code-only stage.**
The generated account JSON is disposable validation output.

Azure Policy MCP returned the inherited MCAPS governance deploy/modify, audit and
deny assignments, Azure Security Baseline, resource-creation restrictions and
West Europe restriction, plus existing Defender initiatives. No policy/region
exception or new resource is requested; ARM preflight succeeds. Existing app remains
Sweden Central, with its current identity, HTTPS/private data boundaries and disabled
SCM basic publishing.

17:12 UTC: authenticated `/api/workspace` = 200; five-case SHA-256
`89fa6e7fd648d8839218567a42335be0c764c2e9dc4b62de9d88f21dfc2e46c8`,
user SHA-256 `d13129bd70b471fcdeaa31d2e8b9e29994a87d4b5454a1ac3160d7b07599db15`.
Original v4/v5 cases/receipt and three approved open/v1 cases are unchanged.
Verified serving reader reports current release `sg-78dfb07ba896d7b679f78ce7`,
hash `ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
observed 16 November 00:00 UTC. Direct client blob download is blocked by the
existing storage firewall; no network rule is changed. The current reader's
release/hash is the available pre/post comparison, not a fresh direct pointer audit.

17:15 UTC: all 95 live site files backed up, ZIP SHA-256
`2c61b262146353c7a86ffe1f30dd951aff88d4923f38934e7916a6d13157585f`.
App settings are DPAPI-encrypted in the session evidence directory, never printed.
Release ZIP contains exactly seven changed files; SHA-256
`2d315ec12dd5658c531174965fb34c35032c1fd0119c0cb47ef8aba48df8bc27`.
Only API/Core DLL/PDB, `index.html`, `index-u_4zOvBf.js`, `index-B7HNWwDW.css`.
All other live assets/dependencies stay in place through no-clean deployment.
Evidence/recovery:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\news-20261116`.

### Application delivery recovery - 17:27 UTC

Initial OneDeploy `38b6bbc7-ac2b-460b-81d9-cd72178dcc73` completed at 17:19:19 UTC.
Seven uploaded files matched their local hashes; all other existing files/settings
were preserved, with only the two approved News settings added.
The old worker continued serving while assemblies were replaced, producing a
`BadImageFormatException`; an explicit web-only recycle was requested at 17:22.
The first replacement failed its startup probe, then the replacement became ready.
At 17:27 authenticated `/api/news/configuration` is JSON/200 with six configured topics.
No live News request has yet been made.

The initial static ZIP entries landed at the application root instead of the existing
ASP.NET `wwwroot` child. The backed-up `wwwroot/index.html` confirms the required
layout. This publishing-only recovery uses the same validated frontend bytes, exactly
three files under `wwwroot`, no DLL/config changes and `restart=false`:
`news-static-correction.zip`, SHA-256
`2a8cd5278a9c1e5c6833d97f9696dd870c2666e7100ed18c28dd947bb67e95d9`.
After correct-path verification, remove only the three accidentally added root-level
static files if they still match this release and were absent from the pre-release ZIP.
No template, role, network, SQL or Fabric changes are part of recovery.

## Requested scope

Add a **News** entry to the existing left navigation and a matching Nordic page for
recent public articles about events potentially affecting medical supply chains.
The owner asked specifically about Microsoft Web IQ. Preserve the existing dashboard,
chat, cases, forecasts, simulation results and baseline provenance.

## Initial research

Official Microsoft documentation confirms Web IQ has a dedicated News Search REST API,
`POST https://api.microsoft.ai/v3/search/news`. It is public-web retrieval, not Work IQ
enterprise-context search or an LLM. Access/onboarding, authentication, rate/cost and
content-use requirements must be verified before wiring the provider.

References:
https://learn.microsoft.com/web-iq/overview
https://learn.microsoft.com/web-iq/reference/news-search

## Boundaries and pending decisions

Server-side provider calls only; no credentials in the browser. Show publisher, article
timestamp, source link, retrieval time and explicit stale/error/empty states. Retrieved
article content is untrusted data, never application/model instructions. Do not equate
news relevance with a confirmed stock shortage, auto-create cases or change forecasts.
No new paid resource, permission/authentication change, background schedule, deployment,
Fabric resume or alteration of existing cases is authorised by this planning skeleton.

Pending: Web IQ account/AppID availability, agreed news scope/refresh policy and approval
of any onboarding/billing or production changes. Do not substitute fabricated news or
silently switch providers.

## Read-only subscription check - 16 November 2026, 15:55 UTC

The owner selected checking the existing SupplyGuard subscription before onboarding.
Exact target remains `837e8181-490b-4b26-88de-1e3a895924e0`,
`ME-MngEnvMCAP246494-sagoudie-1`.

- Subscription is Enabled; quota/location placement `Internal_2014-09-01`;
  spending limit Off.
- `Microsoft.WebIQ` is visible but NotRegistered. Account API version
  `2026-06-01-preview`, location `global`.
- Visible `DefaultFeature` and `PrivateWebIqOffering` are both NotRegistered.
- No `Microsoft.WebIQ/accounts` resource exists in this subscription.

No resource provider/feature was registered, account created, term accepted, billing
changed, credential collected or paid News request made. These metadata do not prove
commercial paid-subscription eligibility or service entitlement. Do not infer either
approval or definitive ineligibility from an Internal quota or registration state.
The deployment guide says subscription enablement may require the Microsoft account team.

## Onboarding direction and proposed resource

The owner selected **Continue Web IQ onboarding; ask before creating a paid resource
or accepting terms**. This is not consent to create the account, accept a contract,
register private preview features, bind an identity or make paid runtime requests.

Proposed single resource, subject to explicit approval and eligibility:
`webiq-supplyguard-dev-def4`, `Microsoft.WebIQ/accounts`, kind `WebIQ.Grounding`,
SKU `G3`, location `global`, existing `rg-supplyguard-dev-def4` and subscription above.
Keep the app in Sweden Central; do not describe the global Web IQ service as an EU-only
or existing Azure OpenAI data-boundary feature. Only generic public news queries leave
the app, with no case, stock, patient or internal-chat data.

Published News Search list price is US$7 per 1,000 calls; existing Azure OpenAI summary
inference is additional. No GBP conversion/contract price is asserted. Creation,
subscription enablement and billing eligibility must be resolved before runtime tests.
The owner must review/approve the Web IQ terms separately before any acceptance/use.
Only documented provider registration is contemplated; do not self-enrol the private
offering/default feature as a workaround for an entitlement rejection.

The owner subsequently **approved this one metered account** and, in a separate
confirmation after opening the terms, stated **I have reviewed the terms and authorise
proceeding for this demo**. These approvals permit the documented provider-registration
prerequisite, validation and creation of this one account if eligible. They do not
permit private-feature enrolment, another subscription/resource, login-policy changes,
credential disclosure or unattended paid requests.

Account recipe: `azcli`, resource-group scope, `infra\webiq.bicep`, no parameter file.
Use the existing subscription/resource group above; no Bicep for existing apps/Fabric/SQL
will be reapplied. Account has no runtime identity/role assignment in this template;
Web IQ profile/AppID and runtime binding are subsequent connection gates. Stop if
subscription enablement is rejected rather than broadening permissions or creating
another account as a probe.

## Account-stage predeployment checks

The approved `Microsoft.WebIQ` provider-registration prerequisite is complete
(`Registered`). No Web IQ feature was enrolled; both visible feature states remained
NotRegistered. No account or API credential has been created.

The isolated Bicep compiles. Azure quota CLI returns BadRequest for the Web IQ/global
scope, so this is not treated as an unlimited/available quota. Authoritative inventory
is zero accounts; planned total is one. No resource-count quota value is documented in
the reviewed Web IQ guidance; the published initial 15 QPS is a runtime profile limit,
not an account-count quota. ARM validation/what-if and actual entitlement are gates.
The CLI scoped policy listing returned no assignments; do not infer that inherited
policy cannot apply. ARM preflight remains authoritative.

### All validation checks pass - account stage only

- [x] Exact approved subscription/resource group, one global G3 account, current CLI auth.
- [x] Bicep compiles; application builds/Docker not applicable to account-only creation.
- [x] Static roles: no role grants, runtime identity or secret in this template.
- [x] Existing count 0, planned count 1; quota API unsupported, entitlement not assumed.
- [x] Shared Azure validation helper: CLI/auth/Bicep/ARM validate/what-if all passed.
- [x] Machine-readable what-if independently confirms exactly one account Create,
  no Modify/Delete; all pre-existing SupplyGuard resources are Ignore.
- [x] All account-stage proof recorded; no unresolved validation errors.

### Section 7: Account validation proof

Provider readback: Registered; account-type API `2026-06-01-preview`, global.
Template: `infra\webiq.bicep`; default name `webiq-supplyguard-dev-def4`.
Azure quota CLI: BadRequest (unsupported/not an eligibility approval).
No app/Functions/Fabric/SQL deployment, paid search or raw news content acquisition.
The News application/credentials remain a subsequent stage, not pre-emptively connected.
The helper's human-readable addition counter reported two additions because it counts
output additions too. The compiled template contains exactly one resource and one
output; the machine-readable resource changes confirm just the approved account.
Evidence:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\news-20261116\account-what-if.json`.

## Proposed page and provider flow

Add `/news` and a News navigation row below Simulations, retaining the existing navy/
copper Nordic shell, system fonts, flag, mountain image and mounted chat. Use an
informational news-briefing layout, not a marketing hero or an unrelated new palette.
Topics: outbreaks/demand, manufacturing/recalls, cyber incidents, transport/logistics
and trade/geopolitics. Public generic queries only; do not send cases, stock figures,
patient/personal data or existing chat history to Web IQ.

Use the dedicated News API followed by the existing Azure OpenAI model for concise,
paraphrased briefings with nearby publisher attribution and source navigation links.
Mark potential relevance as unconfirmed, not clinical urgency or a stock prediction.
Display source `lastUpdatedAt` as an update date, not guaranteed publication time;
never substitute `crawledAt` for article publication. Undated results are explicitly
separate/excluded from dated-recent counts. Show request/retrieval time and failures.

## Access, billing and content-use gates

Web IQ requires its own `Microsoft.WebIQ/accounts` resource (documented location
`global`), a connected Web IQ AppID and runtime credentials/binding. The existing
OpenAI resource or this assistant's web-search capability is not app access.
Official documentation says a paid Azure subscription is required and Azure credits
do not apply; subscription enablement may require the Microsoft account team.
No provider registration, account creation, terms acceptance, app binding or paid query
will be performed without the owner's corresponding approval.

The published terms materially affect this design: Web IQ content is for LLM grounding/
summaries and source navigation, not a plain raw-news mirror. No shared raw-content
cache, archive, link index, training or evaluation corpus; retrieved content is transient
within one logical request. Source attribution must be near summaries; verbatim
grounding content per source is limited to the lesser of 200 characters or the
publisher's limit. No added Microsoft attribution/branding without written permission.
Publisher licensing obligations and the service's separate privacy terms remain the
owner's responsibility. The page is informational, not safety-critical automation.

Default proposal: user-initiated briefing refresh, no background schedule, no raw
article persistence or reuse across queries. Keep only the resulting briefing/source
attribution in that user's current view, subject to the applicable terms. Review
publisher/link instrumentation requirements before enabling live retrieval.

References:
https://learn.microsoft.com/web-iq/get-started/deploy-azure-cli
https://learn.microsoft.com/web-iq/get-started/authentication
https://learn.microsoft.com/web-iq/resources/pricing
https://www.microsoft.com/en-us/webiq/webiq-legal

---

# SupplyGuard verified-data live chat and scenario correction - 16 November 2026

Status: Deployed and verified - 16 November 2026

## Final acceptance

Authenticated workspace/readiness and live chat are verified healthy. The combined
release is `ae6ef4bf-74dc-4a4b-97be-cdf18cbc7643`; the bounded SQL-startup retry is
`cedfaff7-62fb-4a2c-bb6e-a22a6fd72783`. Both completed through Entra OneDeploy;
no resources, permissions, SQL tiers or authentication policies were changed.

The owner requested the corrected acceptance as a **pandemic demand surge across all
50 medicines**, +50% for 30 days, receipts unchanged. Run
`5c180c25b6ff45d880064bf615238f02`, Fabric job
`c71d0657-55c5-4519-bdfe-3dc4da1654ac`, completed at 12:27:39 UTC.
Independent ARM monitoring confirmed F2 Paused at 12:29:16 UTC; API state is completed,
capacity ownership released and result SHA-256
`0a889679f94ed9ac97b8843984aa3682adf90bc00b3803d52acf111f5ec601f9`.
All 50 baseline/scenario balance arrays and impacts match independent local execution
of the unchanged deterministic engine: 182 days, 9,100 daily rows, 45 medicines with
earlier shortfall (the other five were already at zero).

The five-case JSON fingerprint, user fingerprint and baseline pointer SHA-256
`47404dceed5049f3a61044bdeae660e7314f51fcf33de6010adcb38e9fd6442a`
are identical before/after this simulation. The owner separately authorised creating
three new version-1/open cases; no case investigation, approval, order or message was
performed. Original case versions and receipt remain unchanged.

The owner explicitly chose to leave Run enabled for manually confirmed paid runs.
F2 remains Paused while idle; no recurring refresh/run exists. Current source and billing
attestation expire at **17 November 00:00 UTC**, not 24 hours after publication or execution.
Completed comparisons remain historical results; they do not refresh/promote baseline data.
At 15:09 UTC the live workspace, readiness, chat and scenario configuration return 200;
SQL remains Online/S0 and independent ARM confirms F2 Paused. The open browser shows the
Paracetamol baseline-versus-pandemic plot and the 50-medicine impact table.

The saved result was verified through private serving storage/API and independently
recomputed in full. An additional direct OneLake validation-manifest read while Paused
returned capacity-unavailable; no paid resume was made merely to re-read that file.
Do not claim a separate post-pause direct Delta/manifest audit.

## Current owner-approved scope

The owner requested getting all features working and selected **existing Azure OpenAI,
grounded in verified Fabric data**, rather than a new conversational Fabric data agent.
The signed-in workspace and readiness are now verified healthy at 11:09 UTC, with
50 medicines and unchanged case/user fingerprints. The passkey callback failure was
Entra `AADSTS135018` and resolved with a fresh sign-in; no authentication policy changed.

Implement a real, bounded, read-only model-backed chat using the existing deployment,
managed identity and private endpoint. Load only the same verified current Fabric release
used by the dashboard; no Replay fallback or direct conversational Fabric-agent claim.
Keep existing prompts, conversation/navigation state, synthetic-data and no-action labels.
Require verifiable release-bound citations, validate any model-selected medicine IDs,
calculate numerical facts deterministically, and fail explicitly on stale source/model errors.
No case/approval, stock, order, message, baseline pointer or identity writes.
This describes chat's boundary. The owner subsequently approved three separate new,
uninvestigated shortage cases (Amoxicillin, Metformin, Finasteride); these were created
at 12:13 UTC, version 1/open, no approvals/receipts/model calls. Original cases unchanged.

Reuse existing transport/configuration patterns; no new SDK dependencies, resources,
permissions, SQL tiers or authentication changes. Preserve existing replay-only behaviour
locally. Add focused grounding/model-failure tests and keep request/time/token budgets.

Deploy chat plus the already approved notebook-specific parameter endpoint correction
in one disabled-first API release after azure-validate. Preserve the exact current UI
and Functions. Verify authenticated workspace, actual model-backed answers and safety
boundaries, then perform at most the one still-unused corrected scenario run. Pause F2
afterwards. The owner's later explicit choice permits manually confirmed subsequent
runs until the current source/billing attestation expires; no extra automatic test is
included. Record any unmet feature
or required broader permission explicitly rather than claiming success.

### Implementation and validation proof

The combined release `ae6ef4bf-74dc-4a4b-97be-cdf18cbc7643` completed at 11:27:24 UTC.
After a SQL-login startup retry by the platform, the new backend recovered. Four actual
model-backed questions passed at 11:36 UTC: current stock cover, a delivery follow-up
retaining medicine context, the full 156-week history, and refusal of an order/email
request. All supported answers returned the exact current release ID/SHA citations.

Deployment recovery also includes a narrowly scoped startup connection retry:
at most three initial SQL-open attempts, only for the observed inner SocketException
ConnectionReset; 5/10-second waits, warnings logged, no auth-error retry or fallback.
SQL schema/readiness remains behind successful connection. API build and 63 C# tests
pass after this change; no SQL/network/identity settings change. Its API DLL/PDB-only
recovery package is 126,281 bytes, SHA-256
`be59e80d2928c184ba50cb1f0d0d38bd2c04cdb19ea1b5c95545f8ba2ae058ad`.
Apply it with the required scenario-enable restart, not as an extra standalone restart.

The model performs semantic question routing only (portfolio/cover/delivery/demand/
forecast/assumptions/unsupported). All answer text, numerical calculations and citations
are constructed by application code from verified source objects; no model prose or
action tool can become an answer. One model call per question, 30-second timeout,
1,200 completion tokens, one concurrent request per process and strict intent/ID/horizon
validation. Reported token usage over 12,000 fails explicitly; it cannot reverse tokens
already consumed. Replay remains local-only. `Chat__Enabled` is an explicit gate.

The existing `gpt-5.4-mini` deployment (version `2026-03-17`, DataZoneStandard) was
read back Succeeded; existing endpoint and managed-identity audience are reused.
The owner's choice authorises bounded live chat smoke questions against generated
data, not real business/patient data or any clinical/action capability.

All 59 C# tests, 24 frontend tests, API/Functions Release builds and production UI
build pass. Eight focused model/grounding cases cover source freshness/no fallback,
unknown IDs/intents/horizons, generated citations, clinical/write refusal routing,
HTTP provider errors and incomplete model responses. Local HTTP regression passes
21 chat and 11 scenario assertions; the exact helper process was stopped.

### All validation checks pass

- [x] Core CLI/tenant/target, existing model deployment, builds/tests and bounded guards.
- [x] Static runtime role scope unchanged: existing OpenAI User, Blob and exact F2
  actions; no new role grant, resource, SQL or authentication change.
- [x] Bicep provisioning/what-if and Docker not applicable; existing code-only apps.
- [x] Recovery: exact 94-file pre-change site ZIP and DPAPI-encrypted settings retained.
- [x] Package/dependency manifests: existing API deps/runtime JSON unchanged.

### Section 7: Validation Proof - combined release

At 11:09 UTC authenticated `/api/workspace` and `/readyz` return 200; SQL, evidence,
ADLS and current dataset are ready. Case/user fingerprints and receipt are unchanged.
At 11:19:09 UTC actual app managed-identity preflight returns 200 with F2 Paused,
no active jobs, private scenario write/read verified and unchanged baseline pointer
SHA-256 `47404dceed5049f3a61044bdeae660e7314f51fcf33de6010adcb38e9fd6442a`.

The six-file package is 332,117 bytes, SHA-256
`1b5570cb15c999657e308d03a76d787d50e1fff808fd38d490ee65356c1cf757`.
It contains API/Core DLL/PDB, the matching index and new JS `index-BdBbEK5v.js`.
CSS, flag/mountain assets, other dependencies, Functions and all persisted data are
excluded and preserved. Only chat's mode label changes visually.

`recipe.type: azcli`; reuse the existing Sweden Central apps/subscription described below.
The earlier two-file fix was rolled back; the following is its retained incident record.

---

# SupplyGuard resume and notebook parameter correction - 16 November 2026

Status: API fix rolled back; liveness recovered, authenticated acceptance pending

At 10:48:32 UTC the existing app recovered without another deployment or SQL/network
change: `/healthz` returns 200 with `status=ok`; anonymous `/api/workspace` correctly
returns 401. The signed-in workspace has not yet been reverified after recovery.
The owner's closed browser tabs were not reopened. New scenarios remain disabled;
the corrected scenario has not run and live conversational chat is still unconnected.
Earlier startup-failure observations below are retained as the incident timeline,
not the current liveness result.

## Current execution state

The fresh baseline completed successfully: `sg-78dfb07ba896d7b679f78ce7`,
SHA-256 `ed116451de0e7d0e8a3779f29c91fc3f24ec41e1522e5de0c8dc11bf071f266a`,
published 10:23:39 UTC, observations expire 17 November 00:00 UTC. Authenticated
workspace returned 200 with all 50 medicines and unchanged case/user fingerprints.
The publication and independent outer cleanup confirmed F2 Paused at 10:25:43 UTC.

The validated API-only fix deployed as `3c05bedb-f707-4024-8ce2-cc722052525f`.
Site comparison confirmed only API DLL/PDB changed; 92 other files were unchanged.
The replacement container then failed at `SqlCaseStore.InitializeAsync`:
SQL login transport reset by peer (TCP Provider error 35). SQL remains Online/S0;
managed-identity authentication, SQL policy, tiers and networking were not changed.
This is a demonstrated startup blocker, not evidence that the corrected scenario failed.
No corrected scenario has been submitted; its one approved attempt remains unused.

At the owner's explicit request, restored only the exact pre-change API DLL/PDB through
deployment `5cebbbfb-4857-4697-b4a9-2a37ce594998`, completed 10:39:22 UTC.
At 10:40:37 UTC all 94 site files match the pre-change recovery ZIP byte-for-byte.
F2 remains Paused and new scenarios remain disabled. At 10:42:37 UTC, authenticated
workspace had not recovered within the bounded post-rollback wait; platform logs
confirm the restored container also exited 134 during startup at 10:41:41 UTC.
Restoring the exact files did not restore application readiness. Further work is SQL
startup/connectivity recovery, not another Fabric resume or scenario submission.
The one-line source fix below remains local, not the current deployed backend.

## Scope and current approval

The owner approved one fresh current-dated baseline, bounded diagnostics and at most
one corrected scenario run, with the existing F2 paused after each workflow. Existing
Web/Functions are already Running, SQL is Online/S0 and F2 was Paused before execution.
No new resources, permissions, SQL tiers/authentication changes, case mutations or
recurring work are authorised. Preserve the deployed Nordic dashboard, flag, mountain
banner, chatbot, original case receipts and reconciled Fabric foundation.
The owner separately approved deploying this minimal API endpoint correction before
using that one corrected run. No retry loop or additional paid attempts are included.

## Demonstrated fault and minimal correction

The retained 27 October Spark driver stdout identifies `ValueError: Invalid run ID.`
at the notebook's first run-ID guard, before storage reads or result writes. The API
submitted top-level parameters to the generic item scheduler endpoint; no usable
`run_id` reached the parameter cell. Use the documented notebook-specific
`notebooks/{id}/jobs/execute/instances?beta=false` endpoint, with its documented
top-level parameter list. Preserve the parameter-cell definition, immutable run
request, domain arithmetic, source freshness and owner/cleanup lifecycle.

Reference:
https://learn.microsoft.com/rest/api/fabric/notebook/background-jobs/run-on-demand-notebook

## Existing-only delivery recipe

`recipe.type: azcli`; existing subscription
`837e8181-490b-4b26-88de-1e3a895924e0`, resource group `rg-supplyguard-dev-def4`,
Sweden Central; existing API app `app-supplyguard-dev-def4`.

1. Complete the unchanged approved baseline refresh once, independently confirm its
   final pause, and verify current release, case/evidence and user preservation.
2. Change only the notebook submission endpoint in the existing API. Keep UI,
   Functions, baseline notebook/generator, SQL and authentication untouched.
3. Run focused C# regression/build and notebook/model checks; retain the exact live
   API recovery package and setting fingerprints. Deploy only the rebuilt API assembly
   and matching symbols in a no-clean ZIP; no frontend/Core/dependency files are uploaded.
4. Validate through azure-validate, then deploy the API via Entra-authenticated
   OneDeploy while scenario submissions remain disabled. No Bicep provisioning,
   Docker, role grants or environment recreation.
5. Recheck hosted preflight and current billing controls; enable only for the one
   approved corrected run. Verify actual parameter injection, result integrity,
   case/latest-pointer preservation and final F2 pause. Disable new runs afterwards.
   Do not submit a second job if the corrected attempt fails or acknowledgement is uncertain.

## Validation proof

The API Release build passed with zero warnings/errors; all 51 C# and 24 Python tests
passed. The API runtime/dependency manifests match the deployed versions byte-for-byte.
The rebuilt Core has the same assembly version and identical method signatures/IL as
the live original; only source-revision metadata differs. Core is not being uploaded.
The two-file API DLL/PDB package is 124,693 bytes, SHA-256
`efd0afc2342ef0b3b2113647671cdbc0c135bb3eccf432beeecc3ffe0bcd7b97`.
The exact pre-fix API recovery ZIP is 11,001,620 bytes, SHA-256
`4bec620cadf61a408cd7d76df6491d4b9e53651324dbfb46672189097bee224c`;
settings are backed up using Windows DPAPI. New scenario runs remain disabled.
No UI, Core, dependencies, Functions, notebook or resource files are in the package.

### All validation checks pass

- [x] Core CLI/tenant/target check, builds, deterministic tests and dependency compatibility.
- [x] Existing-only API deployment; Bicep provisioning/validation/what-if not applicable.
- [x] Docker not applicable; existing code-based App Service.
- [x] Static role/policy scope unchanged; same Fabric Notebook execution and Blob/ARM
  actions, no grant or infrastructure configuration change.
- [x] Isolated scenario/chat HTTP guard regression: 11 scenario and 21 chat assertions
  passed against Development/Replay on loopback 5246; exact helper process stopped.
- [x] Existing Azure validation recipe: no infrastructure/container operations apply.
  CLI identity/target, build, static unchanged roles, recovery and package proofs pass.

### Section 7: Validation Proof - 16 November 2026

Read-only ARM at 09:59 UTC confirmed both existing apps Running, SQL Online/S0,
Sweden Central F2 Paused. Portal controls observed at 10:00:27 and 10:00:44 UTC
explicitly show Spark on-demand Off, capacity overage Off, threshold 0 CUhr and disabled
threshold input. Historical baseline/scenario job lists were terminal before resume.
Current API liveness is 200; authenticated stale workspace correctly returned 503,
not a generated fallback. Case evidence versions 4/5 and the original receipt were
read and fingerprinted before publication. Source raw generator hash remains
`52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`.

The root-cause evidence is retained in
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\resume-20261116\driver-stdout-decoded.log`.
Historical deployment records below remain historical; they do not prove this fix.

---

# SupplyGuard executive dashboard and Fabric scenario planning

Status: Deployed - scenario acceptance failed; new paid runs disabled

## Latest execution checkpoint - 27 October 2026, 19:49 UTC

The executive dashboard, simulations page, API and existing Function-host extension are
deployed. Actual managed-identity/private-storage preflight passed. The single approved
Fabric job `828e3397-e639-4cf6-b1fa-6ad1793f9965` failed inside Spark with
`System_Cancelled_Session_Statements_Failed`; the underlying cell error is not known.
No successful hosted scenario output is claimed. The run is terminal failed and has
released capacity ownership; independent ARM confirms F2 Paused.

The owner stopped for the night instead of approving further paid diagnostics/retry.
`ScenarioRunner__Enabled=false`, history connected, no recurring work. The operational
baseline/case/user fingerprints and receipt are unchanged. Do not re-enable or resume
for diagnostics without fresh approval and current billing-control checks.
See `docs\azure-deployment.md` and `docs\weekend-mode.md` for exact release, rollback,
role, failure and next-day freshness records. The following validation/proposal sections
are retained as the predeployment record, not a claim that paid acceptance passed.

## Scope

Make the high-level operational summary the primary dashboard surface, with red urgent
issues, amber alerts and accessible text/icon equivalents; lower the detailed stock list.
Add a separate simulation workspace for hypothetical pandemic-demand and one-month
cyber-disruption scenarios. The owner selected Fabric-generated, separately stored
scenario datasets, not an instant browser-only calculator.

## Existing boundaries to preserve

Retain the approved Nordic layout, flag, mountain image, chatbot, identity labels,
deep links, case safety controls and current Fabric dataset provenance.
Existing case-action simulation receipts are not scenario-planning results.
Never replace the baseline publication pointer with a hypothetical scenario.
Do not modify existing cases, source releases or the other worktree's uncommitted changes.

## Proposed implementation

### Executive front page

Keep the Nordic shell, original flag and compact mountain header. Place the operational
summary immediately below it: red urgent stock/critical issues, amber forecast/case alerts,
and pending human reviews, each with a text label, icon, count and link to evidence.
Use the existing operational-summary rules and medicine-level deduplication rather than
equating clinical risk with a colour. Red overrides amber for a medicine with both signals.
Show last-known/error/empty states explicitly; never display an all-clear from missing data.
Move a collapsed, searchable stock overview below the high-level summary and priority list.

### Separate simulations page

Add a deep-linked `/simulations` page with two explicitly hypothetical presets:
- Pandemic-like demand surge: selected medicines receive an editable temporary demand uplift.
- Cyber-related logistics outage: selected medicine receipts are disrupted for 30 calendar days.

Expose affected medicines, start date, duration, demand change, receipt reduction and
delivery-recovery assumptions within bounded limits. Preset values are illustrative,
not epidemiological predictions or claims about a particular medicine's COVID response.
Show the unmodified baseline and scenario side by side, shortage dates, affected products,
unmet units and recovery, with explicit model assumptions and dataset provenance.

Existing case receipts move to a separately labelled "Recorded case-action simulations"
history section. They are never counted as completed what-if runs.

### Fabric computation and isolated persistence

Use the existing F2 `fabsgdevdef4`, workspace and Lakehouse in Sweden Central.
Add a dedicated parameterised scenario notebook/item rather than rewriting the operational
generator notebook for each click. Pin the immutable baseline dataset ID/hash plus generator
and scenario-engine versions to each run. Historical baseline facts remain unchanged.
Persist scenario inputs and results under separate run identifiers/Delta tables and
private serving paths; scenario publication must never write operational `latest.json`.
No scenario output can create cases, issue orders, change approvals or become baseline implicitly.

Provide asynchronous start/status/results/cancel through the authenticated existing API
and an extension of the existing workflow host, not a synchronous browser wait or CLI
secrets in the web process. Store run status/history separately from the case ledger.
Use idempotent submission, a single capacity-work owner/lease and bounded job timeouts;
on failure/cancel, record the error and pause capacity only when no owned jobs remain.
If the capacity was already active for unrelated work, do not claim ownership or pause it.

### Compute consent and permission boundary

Each UI submission must disclose that it starts paid Fabric compute and requires an
explicit confirmation. Do not start a recurring schedule. Reuse scoped managed identity
where supported, with only the required workspace/notebook, private-storage and scoped
capacity resume/suspend permissions. Tenant/service-principal execution support and
private storage identity must be validated before enabling the hosted Run action.
No browser token, administrator CLI credential or new owner-wide role is embedded in code.

### Existing-source integration

The baseline foundation was preserved in commit `bebd1af` and reconciled with
redesign/scenario checkpoint `ea50722`. Retain the newer executive UI/scenarios
and full foundation generator/notebook/publisher/infra/regression tests together.
The shared baseline reader, core data parser and baseline tests are byte-identical
between the source checkpoints. Existing freshness and case-release bindings
remain enforced. No other worktree or Azure resource was changed by reconciliation.

The combined checkout passed 51 C# tests, all 24 Python baseline/scenario tests,
24 frontend summary/navigation regression tests, frontend type-check/build,
API/Functions builds, production dependency audit and offline Fabric orchestration.
An isolated Development+Replay instance on port 5234 passed the complete local
journey, forecast, chat and disconnected-scenario boundary scripts plus all four
page routes. Its private local ledger was separate from existing data and its
owned process was stopped after verification. These are source-integration
checks, not a new cloud deployment or paid Fabric acceptance run.

## Approval and delivery boundary

The owner approved "Approve the build and local verification" on 27 October 2026.
At 18:38 UTC, the owner additionally selected **Approve hosted deployment and one bounded paid test**.
This authorises one dedicated notebook in the existing workspace, only required scoped
permissions, deployment to the existing API/Functions/frontend, and one bounded F2
scenario acceptance test with final capacity pause. It does not authorise baseline
publication, existing case mutations, capacity scaling, recurring runs or new compute services.
Until connected and validated, the UI must state "Fabric scenario runner not connected"
and must not return a local answer labelled as a Fabric run.

The existing production apps/data remain untouched during preflight; F2 remains paused
until the single approved acceptance run. Keep both API and Function deployment recovery
packages and settings fingerprints; do not broaden authentication or publishing-password policies.
This plan does not authorise real patient/business data or establish clinical correctness.

## Validation and delivery

Implementation/local checks are complete; hosted connection and deployment gates remain pending.
Test exact no-change baseline equality, inventory conservation, 30-day
boundary/partial weeks, affected-medicine isolation, deterministic outputs, separate
storage namespaces and no write to baseline pointer/cases. Cover idempotency, simultaneous
runs, cancel/failure/recovery, capacity ownership, authorisation and stale/missing baselines.
Check red/amber deduplication, low-stock priorities, collapsed stock, all-clear/missing-data
states, responsive navigation and unchanged chatbot/conversation behaviour.
Validate the staged deployment below through azure-validate, then use azure-deploy under
the owner's recorded hosted approval. A disabled deployment is not evidence that the
Fabric runner works; runtime connection and the paid acceptance remain separate gates.

## Staged hosted delivery - approved 27 October 2026

1. Retain the current API ZIP and encrypted settings for both apps. The exact Function
   package lives in its private deployment container, not the unsupported Flex SCM ZIP
   endpoint. A temporary Storage Blob Data Reader assignment to the operator at that
   container only may be used for recovery; remove that exact assignment after backup.
   The existing authenticated App Service SSH tunnel provides private-network access:
   no public firewall, storage-key, publishing-password or authentication changes.
   Do not replace Function code without its verified current recovery package.
2. Create the dedicated scenario notebook while F2 remains paused. Grant the API identity
   only the three actions in `infra/scenario-capacity-role.json`, assigned at the exact
   existing F2 capacity. Add Fabric workspace Contributor, the documented minimum
   notebook-execution role; it allows editing items within this dedicated workspace.
   Do not change tenant-wide service-principal settings if access is blocked.
3. Publish the built API/frontend and Function packages to the existing apps using
   Microsoft Entra-authenticated OneDeploy. Preserve all unrelated settings and deploy
   `ScenarioRunner__Enabled=false`, `ScenarioRunner__PermissionsValidated=false`.
4. Call the protected same-origin managed-identity preflight against the new dedicated
   notebook. Verify ARM reads, notebook/job reads, private scenario Blob write/read and
   byte-identical baseline latest pointer. This never resumes capacity or runs a notebook.
5. Only after preflight passes, attest the current portal billing proof, enable the runner
   and perform the owner's one bounded scenario acceptance test. Independently confirm
   final F2 Paused, exact baseline/case/user preservation, result provenance and routes.
   If a gate fails, retain disabled execution and report the blocker rather than making
   broader permission/network/authentication changes.

### All validation checks pass - predeployment stage

- [x] 1. Core validation: correct CLI subscription/tenant, fresh frontend/API/Functions
  builds and local deterministic/HTTP checks. Existing Bicep provisioning validation
  and what-if are not applicable: no Bicep/resource provisioning is being deployed.
- [x] 2. Docker build: not applicable; existing code-based App Service and Flex Functions.
- [x] 3. Azure Policy validation: Azure MCP returned inherited management-group and
  subscription assignments. The apparent resource-creation blocker denies classic
  resource types only; the deny initiative covers VM/AKS/SQL/provisioned AI/HSM controls.
  None requires altering this code-only deployment or its scoped role grants.
  Sweden Central is retained; no West Europe resource or authentication change.
- [x] Static role verification: capacity role grants read/resume/suspend only, at the exact
  F2 assignment scope; its RG assignable scope is not a grant. API retains existing Blob
  Data Contributor for run storage. No new Function runtime grants are required.
- [x] Isolated HTTP regression: 11 scenario assertions and 21 existing-chat assertions.
- [x] Domain/model/frontend tests: 51 C#, 8 Python and 4 Node tests; both backend builds
  have zero warnings/errors; final Vite bundle built successfully.
- [x] API rollback ZIP: 10,800,856 bytes; both apps' existing settings encrypted with
  Windows DPAPI in the session artifact folder. Exact Function package backup is a
  mandatory first deployment-stage gate before replacing any Function code.

### Section 7: Validation Proof - hosted predeployment

Evidence folder:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\scenario-hosted-20261027`.

At 18:55 UTC F2 is independently Paused, Sweden Central, unchanged F2 SKU.
Portal observations at 18:51-18:55 show Spark on-demand Off (checkbox checked false),
capacity overage Off (fabric-switch checked false, aria-label Off), threshold 0 CUhr
and disabled threshold input. These are control observations, not inferences from Paused.
Authenticated workspace remains on `sg-0667964d8b39cb8abea40f9c`, expiring
28 October 00:00 UTC. Case/user fingerprints remain byte-identical to preflight.
Hosted chat remains honestly `notConnected`.

Release packages were published into the evidence folder with no `App_Data`:
API SHA-256 `29a10c64a097124b26bef96668d0830ba80b825fa331bf04a716a87e0a1a78d5`;
Functions SHA-256 `e5aa90b45b6c0f311452aab8ee32c531f1fffdb87ac436a740bbea7325c755b4`.
Function metadata contains both the preserved case workflow and new scenario workflow.
Private package recovery reached the storage endpoint through the authenticated tunnel;
the operator lacks Blob read permission, so the narrowly scoped temporary Reader grant
is a deployment-stage prerequisite, not a reason to enable public storage or shared keys.

Paid acceptance, hosted managed-identity execution and final deployment verification are
post-deployment gates, not pre-emptively passed by this validation record.

## Local implementation proof - 27 October 2026

### All validation checks pass - local scope only

- [x] Core/build validation: frontend, API, Functions and deterministic/domain tests.
- [x] Functional verification: isolated HTTP guards, existing chat and browser fixtures.
- [x] Container build: not applicable; existing .NET App Service/Functions architecture.
- [x] Infrastructure validation/what-if: not applicable to local implementation; no template deployment.
- [x] Hosted role/policy plan: scoped grants approved; static actions/scopes and applicable
  policy reviewed in the staged predeployment proof above. Applying and reading back
  these grants is an azure-deploy delivery step.
- [ ] Post-deployment acceptance: parameter contract, MI execution, storage/lease recovery
  and pause ownership still require the one approved live run.

The future deployment recipe remains `recipe.type: azcli` against the existing
Sweden Central SupplyGuard apps and F2 in subscription `837e8181-490b-4b26-88de-1e3a895924e0`.
No new role grants, notebook creation or deployment commands had been executed at this
local-proof checkpoint. The later approval and staged predeployment validation above
supersede its original local-only delivery boundary. Validated means ready for that
disabled-first deployment, not that paid acceptance has already passed.

| Surface | Evidence |
|---|---|
| Approved design | Existing Nordic sidebar, flag, mountain image, aurora and chatbot retained; executive red/amber priority tiles/worklist above collapsed searchable stock |
| Routes | `/simulations` added without breaking existing page/query/history navigation |
| Source preservation | Required Fabric serving files recovered from exact matching checkpoint `5e13d04`; the other session's worktree was not edited |
| UI build | Fresh `npm --prefix frontend run build`: TypeScript and Vite pass |
| Frontend tests | `npm --prefix frontend test`: 4 tests pass, including highest-severity deduplication and exact full-26-week coverage |
| Python model | `python -m unittest discover -s fabric -p 'test_*.py'`: 8 tests pass, including exact 30-day boundaries, partial weeks, no-op equality, daily conservation and isolated publication paths |
| Domain/lifecycle | Isolated .NET 8 SDK, `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release --no-restore`: 51 pass |
| Backend compilation | API and Functions Release builds pass, no warnings/errors |
| Notebook preparation | `scripts\Prepare-SimulationNotebook.ps1` produces the parameter-cell notebook locally; no Fabric API called |
| Real HTTP boundary | `scripts\Test-ScenarioPlanning.ps1` against isolated local Replay: 9 assertions pass; unavailable runner explicitly disabled, header/origin/body/path guards and unchanged case ledger |
| Existing chat | `scripts\Test-Chat.ps1` against same isolated app: 21 assertions pass |
| Browser fixture | External Edge checks: red/amber counts, collapse/search, consent, presets, pinned inputs, actual Python comparison fixtures, cancel/history, stale-source action gating, five viewport sizes, text contrast and form persistence pass |
| Scope | No notebook deployment, paid scenario execution, capacity resume, role/settings changes or production API mutations |

Hosted validation must still verify the dedicated notebook parameter contract, managed-identity
execution and private Blob writes, capacity/action scopes, distributed lease behaviour, actual
cancel/recovery/pause and independently unchanged baseline pointer/cases. Local fixtures are
not evidence that these services are connected. `PermissionsValidated` and `Enabled` remain false
by default. The `cleanupRequired` uncertain-submission path needs operator reconciliation and
cost monitoring; no duplicate job or unowned capacity pause is attempted.

See `docs/scenario-planning.md` for deployment prerequisites and recovery limitations.

---

# Previous SupplyGuard Nordic blend release - 26 October 2026, 21:55 UTC

Status: Deployed (runtime paused at the owner's request)

## 1. Scope and approval

The owner approved the dark-sidebar/aurora/copper blend and requested "push / deploy the chnages".
Publish committed design `e7aaa8c`, preserving the flag, mountain banner, compact dashboard,
existing routes, account identity and chatbot. Reuse the same explicitly confirmed live target.
Only frontend static files may be uploaded. No API binaries, configuration, authentication,
infrastructure, Functions, model, stored-data changes or restart.

## 2. Existing target and recipe

- Subscription: ME-MngEnvMCAP246494-sagoudie-1 (`837e8181-490b-4b26-88de-1e3a895924e0`)
- Tenant: `b1687307-eff6-4c06-98a5-b11dd5b1c503`
- Resource group: `rg-supplyguard-dev-def4`
- Region: Sweden Central
- App Service: `app-supplyguard-dev-def4`
- Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/
- `recipe.type: azcli`; Entra-authenticated individual static-file deployments.

## 3. Artifact and recovery

Freshly build the committed frontend; identify/hash JavaScript, CSS, the bundled fjord photograph
and index. Back up the current live application and exact index before uploading. Retain old
assets; upload hashed assets first and the index last. Use `--type static --clean false
--restart false` and exact destinations under `/home/site/wwwroot/wwwroot`. Guard against a
concurrent index change. The recovery archive may contain App_Data; never upload that data.

## 4. All validation checks pass

- [x] Core: CLI identity and exact running target, fresh frontend build and artifact hashes.
- [x] Build/behaviour: responsive UI, contrast and keyboard checks, real local chatbot/context,
  deep links and conversation persistence; no hosted mutating checks.
- [x] Infrastructure compile/validate/what-if: not applicable; no infrastructure changes.
- [x] Docker: not applicable; existing App Service static-file update.
- [x] Policy/roles: publishing basic authentication remains disabled; roles/configuration unchanged.
- [x] Recovery: current-site backup and old index retained; only static assets selected.

## 7. Validation Proof

Fresh release validation completed on 26 October 2026; evidence consolidated at 22:11 UTC.

| Check | Command/evidence | Result |
|---|---|---|
| Identity/target | Isolated-profile Azure CLI account and Web App reads | Correct approved subscription/tenant; Running, Sweden Central |
| Build | `npm --prefix frontend run build`; `git diff --check` | TypeScript/Vite and whitespace checks pass |
| Dependency audit | `npm --prefix frontend audit --omit=dev --audit-level=high` | Pass, zero vulnerabilities after a transient proxy rate limit cleared |
| UI browser | External `check-ui.cjs`, isolated loopback 5211 | Six viewports, compact dashboard, contrast, keyboard, routes, approval/simulation guards and refresh recovery pass |
| Real chat browser | External `check-release-chat.cjs`, isolated loopback 5211 | Context, answers, reset, persistent conversation across views, mobile launcher/Escape, unavailable hosted state and unchanged cases pass |
| Existing live integration | Current live bundle and the SupplyGuard resume worktree read | Chat contract unchanged; current Fabric provenance, release bindings, scenario selection, 30-second polling, stale-action guards and variable history retained |
| Fabric compatibility | External `check-fabric-compat.cjs`, browser-intercepted generated fixture | Release-bound create/invalidate, provenance, stale-source gating, 156-week history and mobile reflow pass; no hosted mutations |
| Roles/policy | App managed-identity role reads, scoped policy query, SCM publishing policy | Original four runtime roles retained; no applicable policy assignments returned; basic publishing false |
| Recovery | Fresh Entra-authenticated live-site ZIP and exact index | 10,665,289 bytes, 90 entries; current API/Core differ from earlier release and will not be uploaded or replaced |
| Artifact | Four-file SHA-256 manifest | Only JS, CSS, original fjord image and index; no API, settings, infrastructure or data uploads |
| Hosted preflight | Anonymous health/workspace/chat requests | 200 / 401 / 401 |
| Scope | No `src` or `infra` changes; no dependency-manifest changes | Backend, infrastructure, auth configuration and data preserved |
| Cost/pause coordination | ARM capacity read and peer confirmation at 22:06 UTC | SupplyGuard F2 `fabsgdevdef4` already Paused; no in-flight Fabric work, no paid generation needed now |

Final assets:
- `index-DRj73DYo.js`, 280086 bytes, SHA-256 `12D8F996151F5D7B11A63E84BF16C671E4595E9E873FC6845B7C7A2CFC0C79D4`
- `index-C8sRcSs5.css`, 41851 bytes, SHA-256 `C4F353BBA52119671E7050452770879A00FB4CEF3DFCDE9B95CA5360802DEFEA`
- `norway-fjord-C66y0MhZ.jpg`, unchanged, SHA-256 `321843417AC8300223A1E0A1C254D28125DD8216B25A69FA0FE693DE94D488A1`
- `index.html`, 484 bytes, SHA-256 `50349B5177910407D61AEF2CADA35D0FC92941A9E642FF7C9915C3D2E5395E4E`

## 8. Approved overnight pause

After deployment verification, stop only the existing SupplyGuard Web and Function apps.
Fabric capacity is already paused; retain it and all SQL, storage, networking and model resources.
Do not delete resources, downsize databases, execute paid Fabric generation or erase local worktrees.
Stopping Web/Functions does not eliminate App Service plan, SQL or storage charges.
The current generated observations expire at 27 October 00:00 UTC: next-day use needs a fresh,
approved publication from the existing SupplyGuard resume workflow, not simply starting the apps.

## 9. Delivery and pause result

The approved blend and current Fabric frontend safeguards were pushed on
`samgoudie-webapp-redesign` in `e7aaa8c` and `125f430`.
The four validated static files were published and SHA-256 verified at 22:15 UTC.
Health returned 200, anonymous workspace/chat returned 401, and existing page routes returned 200.
A fresh post-release archive comparison confirmed all 86 non-frontend files, including
the currently deployed API/Core DLLs, are byte-identical to the immediate pre-release backup.
No backend, configuration, source dataset or case data was uploaded or modified.

At 22:16:54 UTC, ARM confirmed:
- `app-supplyguard-dev-def4`: Stopped.
- `func-supplyguard-dev-def4`: Stopped.
- Fabric `fabsgdevdef4`: Paused (already paused before this rollout).

The application is intentionally offline until resumed. Local SupplyGuard preview processes
on 5195, 5201 and 5211 were stopped by their verified specific PIDs; the coordinating session
also stopped its original 5192 preview. Checked preview ports have no remaining listener.
Source worktrees and local/cloud data are retained. Restart and fresh-publication requirements
are recorded in `docs/weekend-mode.md`; no automatic wake-up or paid generation is scheduled.

---

# Previous SupplyGuard Nordic dashboard release - 26 October 2026

Status: Deployed

## 1. Scope and approval

The owner requested pushing the approved Nordic dashboard and making it live, confirmed
the existing subscription/location, and explicitly required that the chatbot not be erased.
Retain the earlier chat implementation, API contracts/routes, account identity labels,
Norwegian-flag shield and supplied fjord photograph while integrating the compact three-view design.
No infrastructure, Azure app settings, authentication controls, Functions, model, database
schema or hosted case mutations are authorised by this release.

## 2. Existing target

- Subscription: ME-MngEnvMCAP246494-sagoudie-1 (`837e8181-490b-4b26-88de-1e3a895924e0`)
- Tenant: `b1687307-eff6-4c06-98a5-b11dd5b1c503`
- Resource group: `rg-supplyguard-dev-def4`
- Region: Sweden Central
- App Service: `app-supplyguard-dev-def4` (observed Running)
- Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/
- Recipe: `recipe.type: azcli`, Entra-authenticated App Service static-file deployment.

## 3. Source and package

Combine the approved UI commit with `origin/samgoudie-supplyguard-resume`; resolve
layout conflicts without discarding `SupplyChat`, its backend or account identity behaviour.
Use the existing isolated .NET 8 SDK to build/test and publish the API into a fresh ignored
validation directory. The source publish is validation only: deploy only the generated
frontend JavaScript, CSS, photograph and index using `az webapp deploy --type static`,
`--clean false`, `--restart false` and explicit paths under `/home/site/wwwroot/wwwroot`.
Upload hashed assets first and index last. Do not upload DLLs, settings or App_Data.
Push the integrated release branch without force. Preserve the already-deployed `/outlook`
and `/cases` deep links, medicine/case query parameters and browser history.

## 4. Release verification

Confirm exact bundle/image URLs, liveness, anonymous API denial and authenticated
read-only workspace/chat availability. Open the chatbot on desktop and mobile and confirm
its existing hosted state/notice. Do not send chat questions or mutate hosted cases.

## 5. Recovery

The active deployment is `afce63ed-d047-4331-936e-0c5d60aa7d50`, completed 26 October
2026 at 14:28:09Z. A complete 11,422,004-byte live application recovery ZIP was downloaded
with Entra authentication. It includes runtime App_Data: retain it locally for recovery,
but never upload that data or include it in the new release. Restore the prior static index
if frontend health fails; old hashed assets are retained. The embedded browser currently
returns 401, so signed-in read-only comparison requires the owner's browser session.
No new resources, publishing-password enablement or access-policy changes.

## 6. All validation checks pass

- [x] Core validation: CLI/authentication and exact running Azure target; frontend build,
  API build/publish, domain tests and isolated local HTTP journeys.
- [x] Bicep compilation/validation/what-if: not applicable to a code-only deployment;
  verify infrastructure source and app configuration are unchanged.
- [x] Docker build: not applicable; this is an existing App Service static-file update.
- [x] Azure policy validation: verify existing SCM publishing restrictions and applicable
  policy assignments; no policy, role or network changes.
- [x] Static/live roles: confirm existing runtime roles remain sufficient for unchanged dependencies.
- [x] Chat/UI regression: preserve the launcher, configuration route, local answers, medicine context,
  conversation across view changes, unavailable-Live state, identity labels and all safety controls.
- [x] Artifact and rollback: verify only generated static files are selected; no DLLs, appsettings or App_Data; retain exact previous index and assets.

## 7. Validation Proof

Fresh validation completed through the azure-validate workflow on 26 October 2026;
evidence consolidated at 17:37 UTC. Historical proofs below are not substituted for these checks.

| Check | Command/evidence | Result |
|---|---|---|
| Target | Isolated Azure CLI `az account show`, `az webapp show` | Exact approved tenant/subscription, Sweden Central, Running |
| Frontend | `npm --prefix frontend run build` | TypeScript/Vite pass; index-BNmuR0LN.js, index-bTOJNWot.css, original fjord asset |
| Production dependencies | `npm --prefix frontend audit --omit=dev --audit-level=high` | Zero vulnerabilities |
| API source | Isolated SDK 8.0.427: `dotnet build` / `dotnet publish` API in Release | Pass; no warnings/errors; source publish excludes App_Data |
| Tests | `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release` | 32 actual tests passed, including all chat tests |
| Chat HTTP | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5195` | 21 assertions pass; read-only state unchanged, six grounded prompts, origin/body limits |
| Local HTTP journeys | `scripts\Test-Forecast.ps1` and `scripts\Test-LocalJourney.ps1`, same isolated loopback app | Forecast conservation and 30 safety journey assertions pass; no hosted mutations |
| Browser UI | External Edge fixture regression | Six viewport sizes, compact 1100px limit, photo-composited contrast, keyboard focus, stock/case workflows and error/loading/empty states pass |
| Real local browser chat | External `check-release-chat.cjs` against real local API | Answers, medicine context, New chat, persistence across all pages, mobile dialog/Escape, unavailable-Live notice, unchanged case state pass |
| Existing routes | Reused deployed navigation helper | `/outlook`, `/cases`, medicine/case queries, back/forward, unknown IDs and missing-page handling pass; horizon survives page changes |
| Backend preservation | `git diff origin/samgoudie-supplyguard-resume -- src`; static deployment manifest | No backend differences from previous chat branch; no backend file will be uploaded |
| Roles | `infra/modules/role-assignments.bicep`; `az role assignment list` for existing app identity | Existing resource-scoped OpenAI User, lake/evidence Blob Data Contributor and Key Vault Secrets User retained |
| Policy/publishing | Applicable RG policy query and SCM publishing-policy read | No applicable assignments returned; SCM basic publishing remains false |
| Recovery | Entra-authenticated current-site ZIP and exact prior index | 11,422,004 bytes, 144 files; prior chat/identity/fjord bundle confirmed; App_Data will not be uploaded |
| Static artifact | Four-file SHA-256 manifest in session release artifacts | Only JS (277394 bytes), CSS (35582), fjord JPG (140799) and index (484); index uploaded last |
| Hosted preflight | Anonymous `/healthz`, `/api/workspace`, `/api/chat` | 200, 401, 401; authenticated embedded-browser comparison not yet available |
| Scope/diff | `git diff --check`; no infra/azure.yaml diffs | Pass; no infrastructure, runtime, auth configuration, hosted API calls with mutations or app restart |

Release artifact SHA-256:
- JS: `989BBD3CADF6B6A449AEF289F9ED81F1FEC1206CE312CAF9BD16A986F8358472`
- CSS: `F4DDD6D6FA87B1F268A5F8297BD50EF139E3BE22AD93CFD4E0817BF8239A41CD`
- Photograph: `321843417AC8300223A1E0A1C254D28125DD8216B25A69FA0FE693DE94D488A1`
- Index: `D60B415983D861911432FABC1523664106B629067B587D88772C4A433A55F8EF`

## 8. Deployment result

Deployed from pushed release commit `ca998eb` on branch `samgoudie-webapp-redesign`.
The three hashed assets were uploaded and individually SHA-256 verified before the
index was switched at 17:41 UTC on 26 October 2026. Every upload used Entra-authenticated
`az webapp deploy --type static --clean false --restart false` with an explicit
static-file destination. The live index matches the validated SHA-256.

Post-release verification at 17:42 UTC:
- `/healthz` returns 200; anonymous `/api/workspace` and `/api/chat` return 401.
- Existing `/outlook?medicine=MED-1042` and `/cases` routes return 200.
- The Browser panel loads the new Supply dashboard bundle, navigation and flag branding.
  An existing tab required a cache-busting reload; a hard refresh may be needed.
- A second full-site download compared to the pre-release backup confirms all 128
  non-frontend files are byte-identical, including the API/Core DLLs and all 38 App_Data files.
  No backend binary, settings file, saved state, authentication control or restart was deployed.
- Runtime roles are unchanged and SCM basic publishing remains false.
- The chatbot launcher, contracts, local responses, page-persistent conversation and
  disconnected-Live behaviour passed real local browser/HTTP tests. Its live API is
  unchanged byte-for-byte. The embedded browser remains unauthenticated, so a signed-in
  private workspace/chat interaction was not claimed as completed.

Rollback retains the prior exact static index, prior hashed assets on the server and
the original complete recovery ZIP in the session release artifacts. Recovery would
replace only the static index, not the stored application data.

---

# Earlier SupplyGuard deployment plan and validation history

## Fabric application serving - 26 October 2026

Status: Validated. This is the application-serving slice of the
approved Fabric-first direction, not a new capacity or permission request.
Mode: MODIFY. Recipe: azcli; ZIP deployment to existing Web/API
`app-supplyguard-dev-def4`, established subscription/tenant and Sweden Central.
No infrastructure deployment, SKU change, new identity, role, endpoint,
licence, database migration or Functions deployment is included.

The first serving deployment is runtime accepted: the full Fabric release,
all 50 medicines, 156 history weeks, private dependencies and original case/
identity fingerprints pass with F2 paused. Final visual verification found
that the provenance panel used the legacy dark `--surface` token with dark
employee text. A frontend-only follow-up replaces it with the existing
`--employee-surface` token. That correction was revalidated, deployed and
accepted at 19:11 UTC. No API, application settings or Fabric execution
change was needed.

### Scope and acceptance

- Enable only after the full Fabric run proves persisted counts, private
  publication and a complete latest pointer. Keep F2 paused after that run.
- Use the existing API managed identity and its existing source-account role
  to read `fabric-serving` over the existing private Blob connection.
- Add only `DataSource__Provider=Fabric`, the actual `Fabric__WorkspaceId`
  and actual `Fabric__LakehouseId`. Preserve all 29 existing settings.
- Verify the manifest, exact payload length/SHA-256, source/config identity,
  all 50 medicines, required table dimensions, stock/forecast conservation,
  approved workspace/Lakehouse and observation/publication timestamps.
  Observations older than 24 hours fail explicitly; no application-scenario
  or Replay fallback is allowed in configured Fabric mode.
- Workspace, create and evidence refresh share that snapshot. New requests
  carry the displayed dataset release ID; changes return conflict before
  source publication. Case-source IDs are unique, original dataset ID/hash
  are fingerprint-bound provenance, and observation dates are never restamped.
- Keep old cases, source artefacts, approvals and receipts unchanged.
  Explicit evidence refresh replaces the displayed product/stock/scenario
  with the new facts and invalidates the prior recommendation. Receipted
  cases remain immutable.
- Replace duplicated disconnected banners with compact, expandable generated
  Fabric provenance. Show actual observation/publication dates; do not claim
  real business feeds, clinical validation or an all-EU processing boundary.
  Display actual history lengths, retain grouped warnings/pages/Entra sign-in.
- Hosted chat/data-agent integration remains unavailable and out of scope.

### Preservation and rollback

Fresh authenticated baseline at 18:05 UTC: workspace/readiness HTTP 200, two
unchanged ledger cases; saved case remains version 5 with its original receipt.
Browser session storage held SHA-256 fingerprints of the complete cases and
identity for post-deployment comparison; the temporary key/frame were removed
after final acceptance at 19:16 UTC. The 29-setting fingerprint remains
`27A2F2CC2EE42C271C96FF4F3F87C04C56096F91052856BA4503A089BD9B4AD5`.
Non-secret setting names/hash are recorded in the ignored artefact folder.

Deploy only the API ZIP; use the documented Entra-authenticated route. Keep
SCM/FTP basic publishing disabled. Retain the existing
`api-workspace-release-20261026.zip` as rollback. On consumer failure, remove
only the three newly introduced source settings and restore that known ZIP;
never rewrite cases or relax storage/authentication to obtain a green check.

### All validation checks pass - application serving

- [x] Core azcli target/authentication review; code-only deployment, no Bicep
  apply/what-if required because no infrastructure is changed.
- [x] Docker not applicable; existing .NET App Service runtime.
- [x] Azure Policy: no resource/policy/firewall/role changes; retain previous
  effective policy/provider findings and verify publishing restrictions.
- [x] Build: 38 Core tests, frontend tests/type-check/build, actual generator
  JSON accepted by the C# parser and case-source verification for all products.
- [x] Static roles: existing application identity reads the source account;
  no newly granted privilege.
- [x] Full cloud publication proof, packaged ZIP inspection and isolated
  local application journey before deployment.

### Section 7: Validation Proof - application serving

Preparation has passed 38 Core tests and an API build without warnings.
The actual full generator JSON was accepted by the C# consumer, including
verified case-source fingerprints for all 50 medicines. All 23 frontend tests,
type-check and build pass. The isolated packaged API passed
`Test-LocalJourney.ps1`, `Test-Chat.ps1` and `Test-Forecast.ps1` at port 5194,
using a separate local ledger/evidence/source folder. Its temporary process
was stopped; the original preview remains responsive.

Release publishing uses an isolated `OutputPath`, avoiding the original
preview's locked Release DLLs without changing `BaseOutputPath` exclusions.
The clean ZIP contains 90 entries, no nested bin/obj/App_Data or case files,
and root API/static assets. It is 8,235,563 bytes, SHA-256
`1380B7E80C1B1AA8412E931062E7DAC060D32795AE17ED9AE1E061C8266D0292`,
at `.artifacts\api-fabric-serving-20261026.zip`. Its API and Core DLL hashes
match the assemblies exercised in the isolated journey. Assets are
`index-D4sQcQC_.js` and `index-9a646Q_a.css`. Forecast evidence now displays
the actual method and model-neutral demand/error labels; the seasonal Fabric
baseline is not described as the application's earlier regression fit.

The frontend-only contrast correction passes the same 23 tests, type-check and
build (`npm test --prefix .\frontend` and `npm run build --prefix .\frontend`).
`dotnet publish -c Release --no-restore` used the isolated `OutputPath` and a
new empty staging path. Its clean package is `.artifacts\api-fabric-serving-contrast-20261026.zip`,
8,235,563 bytes, 90 entries, SHA-256
`0C0A11B58E7C3F2C5E1366EC53BC9F081D50F000DA7A5E1631D6105F1607BDAB`.
Its API/Core assembly hashes are unchanged from the isolated journey above.
New assets are `index-DoX7JQQ3.js` and `index-DF4QrHTM.css`; the JS bytes also
remain unchanged. No infrastructure validation/apply is applicable to this
code-only follow-up. CLI target/authentication, retained settings, private
networking, disabled publishing and existing role scopes were rechecked at
18:58 UTC. The original policy/role review remains applicable: no resource,
SKU, identity, role, firewall or configuration change is proposed.

Static role review confirms the existing `apiLake` assignment in
`infra/modules/role-assignments.bicep`: the API identity has resource-scoped
Blob Data Contributor, required for existing case-source writes and sufficient
for serving reads. No new role is proposed. The 29-setting fingerprint was
rechecked and matches the baseline. Full cloud publication now passes as
recorded below. The initial app deployment is now runtime accepted.
At 18:37 UTC the full two-case, saved version-5 receipt and user JSON hashes
still match the 18:05 baseline. The exact revised generator package was also
checked against the packaged C# parser, with all 50 case-source fingerprints
verified locally. Those clearly labelled local fixtures are not cloud proof.

Full job `4be04fec-b1c6-4d29-a329-b04032c845b6` completed with all 14 tables
and 1,542,579 records for the selected full release. The immutable private
copy and latest pointer were read back successfully. Release
`sg-7d1b6ab60452069d65c4e50f` is 1,112,522 bytes, SHA-256
`92320cd455ba15b249452c33eaa3698a81e1d069e3b327b197858dfe5694794c`,
published at 18:43:37 UTC from the revised `52184f...` package. Private DNS
is `10.250.0.7`; authenticated read/write passed. F2 was confirmed paused at
18:45:34 UTC and independently queried as Paused at 18:46 UTC. Live publisher
and application data-role scopes are correct; SCM basic publishing is false.
The baseline active Web deployment is `3ea027e8-617f-4f7c-a06f-5c247b3431bd`
from 17:40 UTC, predating the captured 18:05 baseline. The retained workspace
ZIP remains the documented rollback package.

OneDeploy `97cff592-f1f7-4be0-8413-368e6988dfe3` completed at 18:47:38 UTC.
After the settings-triggered first warm-up failed, the next platform startup
passed and served this deployment at 18:50:45 UTC without intervention.
Liveness, authenticated workspace/readiness and exact hosted asset hashes
pass; anonymous workspace access remains 401. The API reports the exact
full release/hash, 50 medicines, 156 history and 26 forecast weeks. Both
complete case records and the user still match the pre-release hashes;
the saved version-5 receipt is unchanged. A mismatched dataset request
returns 409 before a write. Chat remains explicitly not connected.
The 29 retained settings still match, total 32, identity/four roles and
SCM/FTP restrictions are unchanged, and source public networking/shared keys
remain disabled. F2 was independently Paused at 18:58 UTC. All three pages,
expanded provenance, final-medicine deep link and receipt pass responsive
checks at 320/390/768/1024/1680px.

The contrast follow-up OneDeploy `6352549e-48ae-4182-8add-e972edcf1b0d`
completed at 19:10:18 UTC, status 4/complete/active. Exact hosted JS/CSS hashes,
workspace/readiness/liveness, full source dimensions, retained settings and
four runtime roles pass. F2 remains Paused at 19:11 UTC; SCM/FTP basic publishing
is false. Expanded source text measures at least 5.68:1 contrast.

The saved version-5 case/receipt and user JSON remain byte-for-byte unchanged.
The other case's existing Durable approval deadline elapsed at 19:09:56 UTC
and its authenticated timer expired it at 19:10:04 UTC (version 3 to 4).
Reversing only that expiry transition in a client-side comparison copy
reproduces the exact original two-case hash; no server state was reverted.
No deployment-induced source/evidence/case migration occurred.

## Fabric-first scenario dataset - 26 October 2026

Status: Validated; the owner approved proceeding with the Fabric-first approach
at 15:47 UTC. The foundation, full private publication and application serving
are verified; F2 is paused. The final source-panel contrast follow-up is
accepted in the application section above.

Mode: MODIFY. Recipe: azcli, retaining the existing application and SQL ledger.
Use the established SupplyGuard subscription and tenant, Sweden Central, and
the previously approved F2 pay-as-you-go scope with autoscale billing off.
Pause after initial validation. Higher capacity or additional paid services
require an explicit cost decision before execution.

The owner subsequently explicitly chose: "Proceed with Sweden Central F2 for
generated data only, accepting the US metadata boundary." This placement
decision does not clear real business/patient data or waive mandatory
regulatory acceptance requirements.

The owner then approved the F2 setup and private-publication scope, including
associated usage charges, the single Blob managed endpoint, new private
container and container-scoped publisher permission. Proceed with preparation
and validation were followed by the bounded deployment and runtime proof below.

### Approved direction

Generate reproducible scenario history directly in a Fabric Lakehouse, pilot
first, then expand towards 50 medicine products, 10 fictional sites, five
fictional suppliers and three years of daily observations. Maintain coherent
stock, demand, unmet demand, orders, receipts and supplier records. Forecast
features must not contain restricted scenario labels or future outcomes.
Retain dataset version, seed, time origin, schema and measured row/file counts.

Prepare curated executive risk, trend, supplier/delivery and regional views
for the SLT journey. SupplyGuard remains the presentation/decision workspace.
The intended application-serving boundary is a validated, versioned release
in the existing private Azure lake; do not assume a Fabric network path or
weaken storage restrictions. Preserve historical cases, approvals and receipts.

### Preflight and implementation gates

1. Recheck Azure/Fabric identity, capacity inventory, licence/tenant settings,
   tenant home region, workspace permissions, regional quota and policies.
2. Resolve supported private publishing connectivity, required scoped
   permissions and any incremental network costs before resource creation.
3. Finalise the resource/notebook/publication plan and validation evidence
   before cloud deployment; use azure-validate then azure-deploy.
4. Generate and verify a small pilot in Fabric before scaling. Publish only
   complete validated releases; retries must not duplicate stock or orders.
5. Wire the supported serving release into the app only after proving the
   complete read path. Show actual source/import health and preserve truthful
   scenario provenance; no silent fallback to generated in-process snapshots.

Public DMP context remains conditional on supported access and reuse terms.
Do not claim a public-feed integration until it actually runs. Fabric data
agents, Power BI licences/reports and real business-system writes are not
implicitly provisioned by this data-generation approval.

### Fresh preflight evidence

- The established Azure subscription/tenant is selected. Fabric capacities
  and workspaces APIs succeed: no accessible capacities and only My workspace.
- Azure lists no Fabric capacities. `Microsoft.Fabric` is now `Registered`;
  this phase observed that state and did not register the provider.
- Sweden Central reports `CapacityQuota` usage 0 CU, limit 512 CU.
- The admin tenant-settings API returns HTTP 403 `InsufficientScopes` with
  the current CLI token. This does not establish whether the relevant tenant
  settings are enabled or whether the user can create a workspace.
- Owner sign-in succeeded with the tenant-native SupplyGuard account. The
  account panel confirms a Free account in the selected tenant.
- Help > About Power BI reports the tenant home region as **Central US
  (Iowa)**. This is not the previously observed external account's US trial.
  Central US and Sweden Central both support Fabric Data Engineering, so
  the documented two-region availability prerequisite is met; that alone
  does not prove endpoint creation or a working private connection.
- Microsoft documents that Multi-Geo places compute/OneLake in the selected
  capacity region, but some metadata remains in the tenant home region,
  including permissions and semantic-model credentials/report metadata.
  Certain features also process data in the home region. A Sweden Central
  capacity therefore does not make this an exclusively EU-resident platform.
  Obtain an explicit owner decision on this newly verified boundary before
  provisioning. Do not treat scenario-only data as a regulatory waiver.
- The existing HNS-enabled source lake still has public networking and shared
  keys disabled, with its two existing private connections approved.
- Current Microsoft guidance supports Spark managed private endpoints on
  Fabric capacity, subject to Data Engineering availability in both the
  tenant home region and the capacity region. Blob and DFS need separate
  endpoints if both are used. This is design support, not an actual network
  probe; endpoint approval, authentication and incremental costs remain gates.

No capacity, workspace, Lakehouse, permission, network setting or application
deployment was changed by these checks.

References:
- https://learn.microsoft.com/en-us/fabric/admin/service-admin-premium-multi-geo
- https://learn.microsoft.com/en-us/fabric/admin/region-availability
- https://learn.microsoft.com/en-us/fabric/security/security-managed-private-endpoints-create

### Concrete preparation and publication scope

Create an isolated `infra/fabric.bicep`; never redeploy the application
foundation. Target subscription `837e8181-490b-4b26-88de-1e3a895924e0`, tenant
`b1687307-eff6-4c06-98a5-b11dd5b1c503`, existing resource group
`rg-supplyguard-dev-def4`, Sweden Central.

- One F2 capacity, `fabsgdevdef4`, administered by the authenticated
  tenant-native owner. No upgrade, reservation or optional autoscale billing.
- One dedicated Fabric workspace assigned directly to the Sweden Central
  capacity before creating data items, one Lakehouse and one generation
  notebook. No trial, Power BI licence/report, gateway, Foundry resource or
  data agent. Fabric Free supports these non-Power BI items on an F capacity.
- One new private container, `fabric-serving`, in `stsglakedevdef4`, keeping
  the existing `supplyguard-releases` case-source container unchanged.
- Grant the authenticated publisher user Storage Blob Data Contributor
  **only on the new container**. Existing application identity roles remain
  unchanged. The user has inherited Azure Owner, but no existing data role.
- One Fabric-managed private endpoint for the lake's `blob` subresource.
  Publish flat versioned blobs through authenticated Blob REST, not external
  ADLS Spark reads; no DFS endpoint is needed for that selected API surface.
  Retain both existing application private endpoints and the storage firewall.
  Approve only the new request correlated to this Fabric workspace.
- Prove private DNS, authenticated write/read and content hashes before
  publishing a complete serving release. Do not use a shortcut, shared key,
  anonymous SAS or public-network exception as a fallback.

The private-publication permission/connection scope requires owner approval
before it is applied. Fabric compute is estimated at GBP 0.2868 per active
hour; OneLake hot storage at GBP 0.0174/GB-month. Existing Azure storage,
transactions and network usage remain chargeable. Do not assert that managed
networking is free: no separate managed-endpoint price was established in the
retrieved documentation. No separately provisioned gateway or inbound
Private Link service is included.

### Provisioning limit checklist

| Resource | Planned change | Current and resulting inventory | Evidence |
|---|---|---|---|
| Fabric F2 | One capacity / 2 CU | 0 -> 2 CU; limit 512 CU | Fabric provider Sweden Central usages API; Azure capacity inventory empty |
| Storage container | One in existing account | 1 -> 2 containers; data budget initially 1-2 GB, not yet measured | ARM container inventory; Blob storage limits are account-capacity based |
| Scoped publisher role | One container-scoped assignment | 39 -> 40 subscription assignments; below 4,000 limit | Azure role-assignment inventory |
| Fabric workspace/items | One new workspace, one Lakehouse, one notebook | Only personal workspace exists; no SupplyGuard Fabric items | Fabric API inventory and unsubmitted creation form |
| Fabric-managed endpoint | One Blob endpoint in new workspace | No existing SupplyGuard Fabric workspace/endpoint | Supported Fabric REST API and both regions' Data Engineering availability |

Quota CLI was attempted after installing its missing extension. It returns
`MissingRegistrationForResourceProvider` for `Microsoft.Quota`; that provider
was not registered solely for this check. The resource provider's own usages
API supplies the actual 0/512 CU limit above. Effective Azure permissions in
the target resource group are `*` with no `notActions`.

The Fabric portal offers the workspace-creation form. Fabric mode is disabled
while there is no eligible capacity. The user cannot see tenant settings in
the admin portal, and the current CLI token cannot read that admin API.
Actual workspace/item creation and the private probe therefore remain runtime
gates, not completed preflight proofs. Pause the F2 on failure as well as after
successful initial validation; do not leave it running to await user input.

### Files and execution sequence

Prepare a standard-library Python scenario generator and local invariant
tests, a thin Fabric notebook wrapper for typed Delta/curated tables and Blob
publication, the isolated Bicep template, and a PowerShell provisioning/job
runner with explicit context checks, bounded waits and guaranteed pause.

Run local checks and Bicep provider validation/what-if before deployment.
Generate a six-product/two-site/two-supplier 90-day pilot in Fabric; check
inventory conservation, fulfilled/unmet demand, orders/receipts, deterministic
release identity, row counts and actual file sizes. Scale to the approved
50/10/5/1,095-day dataset only after the pilot passes. Publish the versioned
serving artefact only after complete validation; commit the latest pointer
last with concurrency protection.

Integrate the verified serving release with workspace and new-case source
consumers consistently. Keep old cases and their original provenance intact.
No silent in-process fallback for a configured Fabric source. The UI must
describe the connected source as generated scenario data, with actual dataset
origin, publication time and failure/staleness state. Hosted conversational
chat remains separate.

Acceptance: persisted and queryable Fabric tables, measured counts/bytes,
verified private publication/read path, consistent truthful app consumption,
preserved saved case/authentication, and the capacity confirmed paused.
Use `azure-validate` and then `azure-deploy`. The initial foundation has
deployed; publication and application consumption remain separate gates.

### Foundation preparation and validation hand-off

The first deployment slice is the isolated capacity, data items and private
publication. Application serving is a subsequent slice, after the release
exists; it requires its own application validation/deployment and must not be
reported complete with the foundation. No application source/configuration
has been changed by this slice.

Prepared `infra/fabric.bicep`, `fabric/scenario.py`, `fabric/test_scenario.py`,
`fabric/notebook.py` and `scripts/Publish-FabricScenario.ps1`. The Spark
workspace uses a fixed Small/three-node custom pool for the managed network;
this is workload configuration on the approved F2, not optional autoscale
billing or another Azure service. Both worker and node autoscaling are off.

Local preparation evidence:
- Ten Python tests pass, including deterministic repeatability, stock,
  receipt/demand reconciliation, actual receipt-derived historical lead times,
  non-empty held-out backtests, future-value exclusion and 28-day site metrics.
- Full 50/10/5/1,095-day generation and invariants pass locally: 1,542,579
  records across 14 tables; 547,500 inventory, 547,500 demand, 273,750 supplier
  observations, 37,405 orders, 44,504 receipts and 13,000 latest forecasts.
- Generation took 4.80 seconds locally. Serving JSON is 1,112,367 bytes before
  Fabric publication metadata. These are not measured Delta/OneLake sizes
  or evidence of a cloud run.
- Bicep compilation, PowerShell parsing and offline notebook preparation
  pass. Provider validation/what-if and runtime private probes are not yet
  complete. The runner rejects cloud execution until this phase is Validated.

### All validation checks pass - current Fabric foundation

- [x] Core azcli validation: CLI/authentication, isolated Bicep compilation,
  target provider validation and what-if through the standard
  `azure-validate` PowerShell helper, with explicit template/parameters.
- [x] What-if review: only the named F2, private serving container and scoped
  publisher assignment; no application, SQL, existing endpoint or firewall
  modifications/deletions.
- [x] Docker build: not applicable; this slice has no containerised workload.
- [x] Azure Policy validation: inspect inherited assignments and actual
  provider validation result. No exemption, policy or enforcement change.
- [x] Build verification: Python tests/full generation, notebook-cell parsing,
  PowerShell parser/offline payload and final isolated Bicep build.
- [x] Static role verification: the publisher user's Blob Data Contributor
  grant is only on `fabric-serving`; token-based Blob read/write matches that
  role. Existing application roles and case storage remain untouched.

### Section 7: Validation Proof - current Fabric foundation

Current-phase validation completed on 26 October 2026 by 17:04 UTC.
The validate workflow records `completedStep: UpdateStatus`.

Commands and results for this phase:
- Standard `azure-validate/references/recipes/scripts/validate-deployment.ps1`
  with `-Scope group`, the approved subscription/resource group,
  `-Template .\infra\fabric.bicep` and the explicit ignored
  `.artifacts\fabric\validation.parameters.json`: **OVERALL PASS**.
  CLI/authentication, compilation, provider validation and what-if passed.
- Machine-readable what-if saved to `.artifacts\fabric\what-if.json`: exactly
  **three Create resources**, no Modify/Delete; existing resources are Ignore.
  They are `fabsgdevdef4`, `fabric-serving` with `publicAccess: None`, and
  container-scoped role assignment `71b1cd3f-f575-510d-bbe1-321e1c9a4af2`.
  The helper's four Create text lines include nested output, not four resources.
- Azure MCP inherited policy inventory succeeded. Reviewed applicable
  governance deploy/audit/deny, security-baseline, resource-creation and
  West Europe restriction assignments; target provider validation accepted
  this Sweden Central deployment. No policy/exemption changes.
- `python -B -m unittest discover -s .\fabric -p 'test_*.py' -v`:
  **10 passed**. Full generation/invariants and all 100 non-empty product
  backtests passed, with proof in `.artifacts\fabric\local-validation.json`.
- Initial source hash
  `b640b1fa09aa5aa41c69efbb9008cf27c631c1f3837a02a08d4ebb910690b065`.
  Offline notebook packaging, AST parsing of all three Python cells and the
  PowerShell parser passed. Mocked authenticated-request formatting passed.
- Static role review: publisher `cdc201d6-d8e1-4293-8048-3ffd1462131c` is a
  User, Blob Data Contributor `ba92f5b4-2d11-453d-a403-e96b0029c9fe` is scoped
  exactly to the new container, and token-based write/read matches its data
  actions. There are no new service identities or application role changes.

Revalidation before the data run, 26 October 2026 by 17:19 UTC:
- Blob OAuth requests now explicitly include the RFC 1123 `x-ms-date`
  header. Exact revised source/package hash:
  `e498224e5d1d2a283606069816cabdd4d7bec067d4d13da0247f14ee961821af`.
- All 10 tests, full generation/counts, notebook-cell parsing and final
  PowerShell parsing/offline preparation pass. Revised full release ID is
  `sg-b13209e8afdfa71062f5abfa`, serving JSON 1,112,367 bytes before metadata.
- The standard provider-validation helper passes again. The JSON resume
  preview (`.artifacts\fabric\resume-what-if.json`) has **no resource
  deletions**; its only Modify is the container's server-default encryption
  properties omitted from the template. Helper Delete lines are properties,
  not resources.
- The resumed data run now deliberately **does not reapply Bicep** to
  existing resources. It verifies the private/keyless storage account and
  private container, preserving those server defaults and existing capacity
  settings, then resumes the already scoped F2. Role review remains unchanged.

Runtime item-creation permissions, managed-endpoint approval and private
read/write/Delta persistence remain deployment gates. The runner's initial
`-ProvisionOnly` execution pauses F2 before Spark. Inspect that optional Spark
on-demand billing and capacity overage are off in the portal before a scoped
`-Resume -CapacityBillingVerified` run. These flags do not enable either
billing feature. Failure must leave the capacity paused.

### Initial foundation execution and billing check

`-Execute -ProvisionOnly` completed on 26 October 2026. Evidence:
`.artifacts\fabric\run-20261026T170459188.json`.

- F2 `fabsgdevdef4`, Sweden Central; Fabric ID
  `990f62a1-a1e6-4b90-bfe5-708aab538b14`.
- Workspace `20eee20c-3de0-4ff4-9e49-fa97788979cf`, assigned to that capacity;
  workspace creation is now proved rather than inferred from the form.
- Private container and exact publisher data role created. Live role query
  confirms the expected user, data role and container scope.
- Capacity **Paused** at 17:07:28 UTC, independently confirmed by ARM.
  Storage public networking remains Disabled and shared keys remain false.
- In OneLake catalog > Govern > this capacity's settings, Spark on-demand
  billing explicitly shows **Off**. Capacity overage's `fabric-switch`
  explicitly has `aria-label="Off"`; its 0-CUhr input and Apply are disabled.
  No settings were changed or applied. DOM evidence is recorded in
  `.artifacts\fabric\billing-verification.json`.
- At that initial foundation milestone, no managed endpoint, Lakehouse,
  notebook or dataset had been created.

### Runtime recovery and current publication package

The managed Blob endpoint is now approved/succeeded; Lakehouse
`f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2`, notebook
`104326f7-54e8-4bd5-8e79-f8cc78375884` and the bounded Small pool exist.
Canonical asynchronous-operation polling preserves the authenticated-host
guard. Notebook result parsing now supports the actual `properties.exitValue`
response as well as the documented abbreviated root form.

Recovered proof for pilot job `4de2c6a5-be8e-42c3-b227-206282504213` confirms
completion at 17:38:41 UTC: 13 persisted tables, 1,080 inventory/demand/supplier
rows each, private storage DNS `10.250.0.7`, authenticated Blob write/read and
an immutable 45,733-byte serving release. Its release is
`sg-f621ecd7199f905903f5f445`, SHA-256
`a1d611307b1b68db7418c672f02af125f303214b6c5fb0ca99ad1cc3f240196f`.
Active Delta data files then totalled 92,614 bytes; this excludes transaction
logs and is not the full dataset's footprint. Evidence is the ignored
`job-4de2c6a5-be8e-42c3-b227-206282504213.json` artefact.

The subsequent pilot retry exposed an HNS Blob behaviour: immutable
`If-None-Match: *` publication returned HTTP 409 `BlobAlreadyExists`, not 412.
The original release was preserved. Driver stdout identified the exact PUT;
the failure was not a private-network or generator failure. Every attempt and
bounded diagnostic resume confirmed F2 paused afterwards.

The revised publisher accepts **only** that specific 409 collision (or 412),
reads the original bytes and checks all generated content, excluding only the
publication timestamp. Other conflicts and changed content still fail. Four
focused publication tests plus the ten generator tests passed. The HNS revision
used generator/notebook source hash:
`f8b851b1db8e8e74f36c34e3a22c3f933f4e5f21647582672df43870d9a9ba51`.
Offline canonical-operation/job routing and both exit-value response shapes
also pass. The standard provider validation/what-if passes again; resume
still skips Bicep, so server-default encryption properties are not modified.

The new application consumer is being prepared locally but is not deployed
or enabled. It reads only the private serving container using the existing
application identity, validates release/hash/dimensions/chronology and binds
workspace, create and evidence-refresh operations to the same dataset.
The application slice retains a separate deployment gate.

### Full-size Spark schema correction and revalidation

The HNS-corrected pilot `b027c9f8-fecb-4b22-9e64-736e4d823b2b` completed:
private DNS/read/write, all 13 pilot tables and immutable publication passed.
Full job `6485d7ae-62e2-4d42-a794-f8fa89e20ad6` then failed at Spark frame
creation: `DoubleType()` rejected integer `0` in `forecast_weekly.demand_low`.
This was a full-size numeric-schema edge case, not a connectivity or capacity
failure. Both the run and its bounded log-retrieval window confirmed F2 paused.
No full latest pointer or application connection was established.

The lower-bound clamp now uses floating-point zero, preserving the declared
double type when a forecast reaches zero without changing its numeric value.
A focused zero-bound regression and full 1,542,579-row scalar-schema test
check every column and pilot/full schema compatibility before another paid
run. All **16 Python tests** pass. Offline operation/job mocks and all three
packaged notebook cells pass as well. Exact revised source/package hash:
`52184fdfa59be2722f27b217d6005a52e8ef3e98871f1380f21f226325680789`.

The standard provider-validation helper passes again. Machine-readable
`.artifacts\fabric\full-schema-what-if.json` confirms no resource deletion,
unchanged capacity and role, and only the previously documented container
server-default property preview. Resume still skips Bicep entirely. The
approved SKU, network, billing switches, permissions and static role review
are unchanged.

### Full publication execution - 26 October 2026

The corrected pilot and full run both completed. Evidence:
`.artifacts\fabric\run-20261026T182657762.json`.
Full job `4be04fec-b1c6-4d29-a329-b04032c845b6` persisted 14 tables for
50 products, 10 sites, five suppliers and 1,095 observation days:
547,500 inventory, 547,500 demand, 273,750 supplier rows; 37,405 orders,
44,504 receipts, 78,000 weekly demand rows, 13,000 forecasts, 100 evaluations,
500 site risks, 250 supplier metrics, five events and 65 catalogue rows.
The selected release totals 1,542,579 records.

Immutable release `sg-7d1b6ab60452069d65c4e50f`, its exact content hash and
the latest pointer passed private readback. Serving bytes: 1,112,522.
Active Delta data files across all retained releases total 14,291,790 bytes;
this includes pilot/failed-run partitions and excludes Delta logs, other
files and platform storage. It is not the selected release's exclusive size.
The source observation origin is 26 October 00:00 UTC, not publication time.

The runner paused F2 at 18:45:34 UTC; a separate ARM query confirmed Paused.
No infrastructure was reapplied, billing switch enabled, public-network
exception introduced, role broadened or existing case changed. Application
serving remains a separately validated Web/API deployment.

## Authorised business feeds and source status - 26 October 2026

Status: Generated operational data approved by the subsequent Fabric-first
decision above; supported public-feed ingestion remains conditional.
Mode: MODIFY. The concrete resource/network plan and deployment gates above
still apply.

The owner requested genuine business feeds and removal of the synthetic-data
banner, then confirmed that no business dataset is available and requested
recommendations for public data or a sufficiently realistic generated scenario.
Do not represent the existing or expanded generated catalogue as actual
business inventory.

### Scenario approach and separately conditional public context

Combine separately labelled public shortage intelligence with reproducible
generated operational history. Illustrative target: 50 medicine products,
10 fictional sites, five fictional suppliers and three years of daily history.
Start with the existing product definitions and expand only with explicit
product/unit mappings. Generate coherent demand, unmet demand, receipts,
stock movements, orders, delivery delays and supplier observations, not
independent random chart points. Keep scenario labels separate from forecast
features and evaluate on held-out time periods.

Exercise seasonal demand, supplier interruption, delayed deliveries, stale
data, incompatible products and insufficient alternative supply. Seed and
version each release, publish it atomically, preserve historical cases, and
make the dashboard and investigation consume the same selected source facts.
A working scheduled ingestion path does not make generated stock real.

Public-source research on 26 October:

- DMP's pharmacy shortage overview is publicly accessible and states weekday
  updates and pack-level company reporting. It is not hospital stock or a
  delivery commitment. A documented supported automated access route and
  reuse terms have not been confirmed; do not promise or implement an
  undocumented scraped feed as a production integration.
  Source: https://www.dmp.no/forsyningssikkerhet/legemiddelmangel/oversikt-over-legemiddelmangel---for-apotek
- NHSBSA's current English Prescribing Dataset with SNOMED codes publishes
  monthly dispensing data with a two-month publication delay. Its page
  specifies Open Government Licence reuse and attribution. It is an optional
  England-specific historical comparison, not Norwegian demand or warehouse
  inventory; importing it is not part of the initial recommendation.
  Source: https://opendata.nhsbsa.net/dataset/english-prescribing-dataset-epd-with-snomed-code
- EMA documents ESMP reporting and system interoperability for national
  authorities and marketing authorisation holders. Do not assume its
  reporting interface is an anonymously readable business-stock feed.
  Source: https://www.ema.europa.eu/en/human-regulatory-overview/post-authorisation/medicine-shortages-availability-issues/european-shortages-monitoring-platform

Prepare and validate the scenario locally first without purchasing capacity.
Persisting it in Fabric remains subject to the existing prerequisites and an
approved implementation/deployment plan. Replace the large warning with
concise, accessible dataset-specific provenance and health only after the
corresponding data path works; keep generated operations and public reports
visibly distinct.

### Initial scope and invariants

- Identify the first authorised stock, demand, order/delivery or supplier
  source and its owner. Public shortage reports are contextual intelligence,
  not a substitute for an organisation's inventory or delivery records.
- Agree the source contract, product/unit mappings, authentication,
  connectivity, update frequency and stale-data thresholds before selecting
  an ingestion implementation. Do not request secrets in chat.
- Connect read-only first. Assess every consumer of the generated catalogue,
  including dashboard forecasts and case-source publication, so an assessment
  cannot silently use synthetic facts for a genuine-data selection.
- Replace the banner with concise source and synchronisation status only for
  datasets actually connected. Distinguish source observation time, successful
  ingestion time and browser load time. Surface stale/partial/failed feeds;
  do not fall back silently to generated values.
- Preserve historical synthetic cases and receipts with their original
  provenance. Genuine inputs do not establish clinical validation or authorise
  orders, messages, stock movements or other external writes.
- Keep existing authentication, approval and private-network boundaries.
  Obtain data-owner approval and resolve applicable regulatory requirements
  before ingesting real business data.

### Pending decisions and gates

The generated-only initial Fabric phase is approved. Supported public access
and reuse, refresh target and the verified private network route remain
unresolved. Any future actual business system still requires authorised access
and an agreed contract.
Existing SupplyGuard Azure context remains the target unless the owner
chooses otherwise. Fabric remains
unprovisioned; its documented tenant, licensing and private-connectivity gates
still apply. Do not incur new capacity costs or broaden the earlier bounded
F2 approval without an explicit cost decision.

No connector, infrastructure, source permissions, application configuration,
business records or deployed UI has been changed for this request. Finalise
the architecture and present it for approval after source selection; then
implement, validate and deploy through the established workflow.

## Workspace pages and grouped executive alerts - 26 October 2026

Status: Validated (application-code update only; no resource provisioning).

The owner requested separate pages behind the left-hand workspace navigation,
with Executive overview first, Supply outlook and Case review. The overview
must not include the full charts or case controls. Keep the Norwegian theme,
real hosted Entra identity, local identity distinction and provenance labels.

Group related forecast and case signals into one expandable alert per medicine
without hiding individual warnings or case links. Count affected medicines in
the critical/warning headline tiles, using the highest severity per medicine.
The owner selected "Cases needing attention": count each unresolved case once,
excluding completed, rejected and receipted records. Ready-for-approval counts
remain a separate, precisely labelled measure of valid pending proposals.
Red critical and yellow warning backgrounds remain; the case tile is yellow
for outstanding cases, green for a known zero and neutral for unknown/stale zero.

Preserve selections, forecast horizon, draft decision notes, browser history,
direct-page refresh, modified-click/new-tab links and the existing approval
guards. Alert links must open the right page and selected medicine or case.
No case, approval, receipt or historical identity may be changed by navigation.

Owner approval to build and publish to the same existing Azure app remains in
effect. Recipe: `recipe.type: azcli`, application-only ZIP to
`app-supplyguard-dev-def4` in the established Sweden Central subscription.
No resources, capacity, network, authentication, roles, Functions, models or
database migrations. Revalidate the final package; the earlier unpublished
summary ZIPs are superseded. Retain the deployed Norway ZIP as rollback and
compare the captured full hosted user/case and configuration baselines.

### All validation checks pass - workspace release

- [x] 1. Core Validation (CLI, auth, build, validate, what-if): Azure CLI,
  explicit tenant/subscription, Running Sweden Central app and HTTPS verified.
  Frontend type-check/build, 23 summary/navigation tests, 32 domain tests,
  isolated API publish and ZIP inspection pass. Infrastructure compile,
  validate and what-if are not applicable to this code-only release.
- [x] 2. Docker Build (if containerized): not applicable; .NET ZIP, no container.
- [x] 3. Azure Policy Validation: inherited/subscription assignments retrieved;
  no resource/location/security configuration changes. SCM basic publishing
  remains disabled. This is not production-compliance certification.
- [x] UI/navigation: three distinct page bodies, grouped alert details,
  individual case drill-down, selection, history, heading focus, 26-week
  horizon and unsaved decision note preserved across page navigation.
- [x] Direct routes and errors: existing SPA fallback serves page URLs;
  direct saved-case load and explicit unknown-page view verified.
- [x] Responsive: each page, expanded alert details, selected saved-case
  receipt and expanded case form checked at 320/390/768/1024/1680px.
  Fixed the narrow case-grid intrinsic-width issue; final checks all pass.
- [x] Case guard states: valid pending proposal, expired proposal, zero/open
  case colours, manual refresh failure/recovery and mock-only create-case
  navigation pass. No real case mutation during these checks.
- [x] Regression: 21 local chat HTTP checks pass; local ledger hash unchanged.
- [x] Hosted account/case baseline and authenticated readiness rechecked;
  29-setting fingerprint unchanged immediately before validation.

### Role Assignment Verification - workspace release

Verified for unchanged dependencies. No infrastructure or role assignment
is modified. Navigation/grouping read the existing workspace API; expiry
guards only further restrict client controls. The unchanged API identity
has the resource-scoped OpenAI, lake/evidence storage and Key Vault roles
recorded below. No new data-plane privilege is introduced.

### 7. Validation Proof - workspace release

26 October 2026. Final ZIP verified at 14:23:10 UTC; Azure context/settings
rechecked at 14:24:23 UTC. These are the pre-deployment checks; the completed
release is recorded below.

| Check | Command/evidence | Result |
|---|---|---|
| Summary/navigation | `npm test --prefix frontend` | 23 pass; grouped counts retain every signal and case link, deadline/closed-case/immutability and route/query/modifier handling covered |
| Frontend | `npm run build --prefix frontend` | Type-check/build pass; index-BuVWmC_u.js / index-CLnAuWWc.css |
| Domain | Isolated .NET SDK test command, Release, no restore | 32 pass |
| Publish | Isolated Release `dotnet publish`, UseAppHost=false, no restore | Fresh `.artifacts\api-workspace-release-20261026` without stopping preview |
| Package | Required root files, assets, exclusions and checksum | 92 entries; 8161322 bytes; `.artifacts\api-workspace-release-20261026.zip`; SHA256 FE5D096F2FD10EAD1AFCC7D10524C76CFEDEE297EB98D600978911695267B8E7 |
| Real local overview | Actual workspace and rendered overview | 2 medicine warnings, 5 unresolved cases; Amoxicillin expands to all 6 forecast/case details |
| Workspace UI | Read-only real-data navigation and isolated client fixtures | Distinct views, case/medicine targets, history, focus, persistent horizon/note, expiry guards, colours and one mock-only create response pass |
| Responsive | All three pages at five widths, expanded details/forms and receipt | No page overflow; one H1 per page; temporary frames removed |
| Direct URLs | HTTP GET `/`, `/outlook`, `/cases`; browser direct case query and unknown route | Existing SPA fallback and intended client page/selection confirmed |
| Chat/ledger | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` | 21 pass; ledger SHA256 DB60F86250258BA0DF301596634D13A91D74172D6DB8B30B0B8C6F6579944555 unchanged |
| Azure context | `az account show`; `az webapp show`; SCM policy GET | Correct established tenant/subscription; Running, Sweden Central, HTTPS-only; API principal unchanged; SCM false |
| Configuration | Sorted name/value/slotSetting JSON hash | 29 settings; 27A2F2CC2EE42C271C96FF4F3F87C04C56096F91052856BA4503A089BD9B4AD5, matches original baseline |
| Account/case/readiness | Authenticated workspace compared with full captured JSON; `/readyz` | User and full saved case unchanged; one version-5 simulated case with original receipt; readiness 200 |
| Infrastructure/roles | `git diff --name-only -- infra`; existing role query and unchanged data operations | No infrastructure changes or new permission requirements |
| Policy | Azure MCP policy_assignment_list including inherited scope | Nine assignments returned; existing code-only target and controls retained |
| Recovery | Verified deployed Norway ZIP | `.artifacts\api-norway-release-20261026-bd8815a.zip`, SHA256 4CC9DE6670C1A6234FBB1933DC3A4AEB40741E480700BE8FF4A67E95772E8A0F retained |

### Deployment result - workspace release

OneDeploy `afce63ed-d047-4331-936e-0c5d60aa7d50` completed at
`2026-10-26T14:28:09.1473206Z`, status 4, complete true, active true.
Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/

Exact hosted JavaScript, CSS and photograph hashes match the validated ZIP.
Direct `/outlook` and `/cases` URLs serve the new app. An explicit browser
reload loaded the new document; the three separate views, warning dropdowns,
selected medicine/case, Back/Forward and original saved receipt pass.
All three hosted pages also pass at the five recorded viewport widths,
including expanded details/forms and the saved receipt, with one H1 per view.

Full hosted user and saved-case JSON match the pre-release baseline. The
existing case remains version 5 with its original simulated receipt.
Hosted summary: 0 critical, 2 grouped warnings, 0 unresolved cases.
No development ledger was deployed. Temporary baseline keys and frames removed.

Liveness 200; anonymous workspace 401; authenticated workspace/readiness 200.
All 29 settings retain the recorded fingerprint. Hosted chat remains
notConnected/unavailable; a question returns 503 without Replay fallback.
No additional manual restart was required after this ZIP deployment.
No Functions, infrastructure, authentication, model, capacity or migration work.

### Live Role Verification - workspace release

Post-deployment `az webapp identity show` returns the original API principal
`5fc5d0e7-9588-4649-949d-59166952871d`. Its live role-assignment query confirms
OpenAI User on the existing inference resource, Blob Data Contributor on
the lake and evidence accounts, and Key Vault Secrets User on the vault,
all resource scoped. Status: Pass; no grants or scope changes.

## High-level operational summary and issue call-outs - 26 October 2026

Status: Validated for its earlier scope; superseded before publication by the
workspace-pages scope above. Its intermediate summary packages were not deployed.

Add a prominent high-level summary at the top of the page, ahead of the
decorative hero, highlighting critical operational issues and warnings.
Use existing workspace snapshots, forecasts and case state; do not invent
live business feeds, clinical severity or new AI-generated assessments.

Inspect current risk definitions and available case/data signals before
finalising the severity rules and presenting the implementation plan.
Keep links into medicine and case detail, accessible severity labels,
mobile readability, loading/error/empty-data states and synthetic-data
provenance. No infrastructure, resource, authentication, model or case mutations.
Hosted publication scope requires owner approval before execution.

Proposed implementation: a "Supply at a glance" panel above the fjord hero,
with a concise plain-English outlook, critical/warning/action counts, a bounded
prioritised issue list and links into the affected medicine or case.
Critical signals are recorded zero stock or existing unresolved case assessments
already labelled critical; do not invent a new clinical score. Forecast warnings
reuse the dashboard's existing shortage-within-eight-weeks rule. Failed,
escalated or invalidated unresolved cases and pending human reviews are surfaced
separately so completed simulated cases are not presented as open work.
Include the earliest dated forecast shortfall and explicit synthetic-data /
disconnected-feed provenance. Loading, unavailable, failed-refresh and empty
data states must not imply that everything is healthy.

If approved for publication, use the existing code-only azcli ZIP route to
`app-supplyguard-dev-def4`, Sweden Central, in the established subscription.
Preserve Entra settings and the hosted saved-case baseline. Add focused
summary-rule coverage, verify normal/critical/warning/empty/error states,
responsive layouts and navigation locally, then validate and deploy only
after owner approval. No new Azure resources or capacity.

Owner selected "Build and publish to the existing Azure site (Recommended)".
Follow-up: colour the full critical tile red and warnings tile yellow.
Awaiting review is green at zero and yellow when pending; unknown counts and
stale zero-review figures must not show a false green state.

Recipe: `recipe.type: azcli`, existing App Service ZIP deployment only.
No Bicep, Terraform, AZD provisioning, Docker, Functions publishing, model,
network, authentication, role, capacity or database changes apply.

### All validation checks pass - operational summary

- [x] 1. Core Validation (CLI, auth, build, validate, what-if): correct isolated Azure context, existing Running Sweden Central
  app, frontend type-check/build, 14 focused summary tests, 32 domain tests,
  isolated API publish, ZIP root/exclusion checks and rollback verification.
- [x] UI: loading, critical priority, last-known critical refresh failure,
  empty data, pending review, recovery and snapshot-scoped all-clear wording.
  Medicine/case links, one H1 and summary-before-hero structure checked.
- [x] Responsive: 320/390/768/1024/1680px, no horizontal page overflow.
- [x] Local regressions: 21 chat checks; local case ledger hash unchanged.
- [x] 2. Docker Build (if containerized): not applicable to this .NET ZIP.
- [x] 3. Azure Policy Validation: applicable inherited and subscription
  assignments retrieved read-only. No location/resource/configuration changes
  proposed; Sweden Central and disabled SCM basic publishing preserved.
- [x] Runtime/security: .NET 8, Production/Live, SCM basic publishing false;
  existing resource-scoped managed-identity roles unchanged.
- [x] Hosted baseline: full saved-case/user representations captured read-only.
  All 29 settings fingerprinted without displaying secret values.
- [x] Docker and infrastructure validate/what-if: not applicable, code-only ZIP.

### Role Assignment Verification - operational summary

Status: Verified for unchanged dependencies. No infrastructure/role assignments
were generated or modified; the new summary reads the existing workspace API.
API identity still uses resource-scoped OpenAI User, lake/evidence Blob Data
Contributor and Key Vault Secrets User. The UI introduces no new data-plane
operation or privilege requirement; live role query is recorded below and will
be repeated after deployment.

### 7. Validation Proof - operational summary

Checks performed on 26 October 2026; final coloured-tile package verified at
14:01:36 UTC. This replaces the unpublished initial summary package.

| Check | Actual command/evidence | Result |
|---|---|---|
| Summary rules | `npm test --prefix frontend` | 14 tests pass, including eight/nine-week boundary, deduplication, receipt exclusion, deadline validity, missing forecasts and immutability |
| Frontend | `npm run build --prefix frontend` | Type-check/build pass; index-Bw9Cew_U.js / index-CmtOZV-W.css |
| Domain | Isolated SDK `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release --no-restore` | 32 pass |
| Publish | Fresh isolated `dotnet publish`, no restore, Release, UseAppHost=false | Pass without interrupting local preview |
| ZIP | Required DLL/deps/runtimeconfig/index/assets and local-data/credential exclusions | 92 entries; 8159645 bytes |
| ZIP checksum | `.artifacts\api-summary-colours-20261026.zip` | SHA256 0B2E4B57D8414EF93FFED7DDA766B45BF09840A228EA5417F772CCE8A8B2214D |
| Recovery | `.artifacts\api-norway-release-20261026-bd8815a.zip` | Retained; SHA256 4CC9DE6670C1A6234FBB1933DC3A4AEB40741E480700BE8FF4A67E95772E8A0F |
| Browser states | Isolated same-origin frame, GET-only workspace fixtures, real React render | Loading/critical/error/empty/review/clear/recovery, responsive widths and structure pass; fixture/frame removed |
| Tile colours | Actual computed backgrounds, labels and counts in the rendered React panel | Red critical, yellow warnings; review zero green, positive yellow, loading/stale zero neutral; all normal text at least 4.5:1 contrast; five widths pass |
| Chat regression | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` | 21 pass; case ledger SHA256 remains DB60F86250258BA0DF301596634D13A91D74172D6DB8B30B0B8C6F6579944555 |
| Azure context | `az account show`; `az webapp show` | Established subscription/tenant, Sweden Central, Running; unchanged API principal |
| Settings | Sorted name/value/slotSetting JSON hash | 29; SHA256 27A2F2CC2EE42C271C96FF4F3F87C04C56096F91052856BA4503A089BD9B4AD5 |
| Runtime/roles | `az webapp config show`; SCM policy GET; `az role assignment list` for API identity | .NET 8, SCM false; OpenAI User, lake/evidence Blob Data Contributor, Key Vault Secrets User resource-scoped |
| Policy | Azure MCP policy_assignment_list at the resource group, including inherited assignments | Nine inherited/subscription assignments retrieved; existing Sweden Central code-only scope does not change resource/location/security configuration. Not a production-compliance certification |
| Hosted baseline | Authenticated `GET /api/workspace`, saved full case/user JSON in temporary sessionStorage | Azure Live; one version-5 case, original simulated receipt |

## Existing Azure app redesign deployment - 26 October 2026

Status: Validated (application-code update only; no resource provisioning).

Owner approval: "Deploy the redesign to the existing Azure app; do not
provision new resources". This supersedes the earlier local-only delivery hold
for the existing app, not the unresolved real-data or Fabric prerequisites.

Deploy the committed SupplyGuard application from `bd8815a` to the existing
Entra-protected `app-supplyguard-dev-def4` in `rg-supplyguard-dev-def4`,
subscription `837e8181-490b-4b26-88de-1e3a895924e0`, Sweden Central.
Keep existing authentication, application settings, network controls, managed
identities, SQL state, Function host and storage unchanged. No new resources,
capacity, role assignments, infrastructure deployment or database migrations.

Preparation: inspect the documented code deployment route and live app
configuration, validate the current release package, capture the existing
signed-in account and saved case, then deploy only the application artefact.
Verify the new asset hashes, fjord photograph, aurora and Norway-flag logo on
the hosted app, real Entra identity, backing-service readiness and unchanged
saved case. Synthetic-data and disconnected-integration labels must remain.
Live chat must report Fabric unavailable, with no local Replay fallback.

Recipe: `recipe.type: azcli`, using the documented Entra-authenticated App
Service ZIP deployment command, with asynchronous status checked to completion.
AZD setup, infrastructure provision/what-if, Functions publishing, SQL
migrations and Docker checks do not apply to this existing .NET ZIP update.
The existing subscription, tenant, Sweden Central location and hostname were
read back successfully using the established isolated Azure CLI profile.

Recovery: retain the verified previous portfolio ZIP at the documented
original repository path. Its SHA256 remains
`43EA28CFCC9943467EDD0DF4D4869C10799E62D385B499B033F3AFF95DEED291`,
8057391 bytes. If the release is unhealthy, investigate and restore that
package without changing infrastructure or weakening authentication.

### All validation checks pass (existing Azure app code release)

- [x] 1. Core Validation (CLI, auth, build, validate, what-if): Azure CLI
  authentication, explicit subscription/tenant, existing Running app and
  Sweden Central location match. Frontend build, .NET tests, API publish,
  ZIP layout and diff checks pass. Infrastructure compile/validate/what-if
  are not applicable: no infrastructure template is being deployed.
- [x] 2. Docker Build (if containerized): not applicable to this .NET ZIP release.
- [x] 3. Azure Policy Validation: SCM basic publishing remains disabled;
  runtime is .NET 8 with Production and Live settings. Policy assignments
  queried at resource-group scope. No infrastructure or policy changes.
- [x] Resource-scoped managed-identity roles match unchanged runtime
  dependencies. Resource creation, capacity, AZD setup and migrations do not apply.
- [x] Live account/case/readiness baseline captured read-only; rollback ZIP
  verified; package excludes local App_Data, credentials and development data.

### 7. Validation Proof - existing Azure app release

Pre-deployment checks performed on 26 October 2026, package verified at
13:08:29 UTC. No application deployment has yet been executed.

| Check | Command/evidence | Result |
|---|---|---|
| Azure context | Isolated profile `az account show`; `az webapp show` | Correct subscription/tenant, existing Running app, Sweden Central, HTTPS only |
| Frontend | `npm run build --prefix frontend` | Pass; index-BMlBIi4O.js / index-B_NyExA2.css |
| Core | Isolated SDK `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release --no-restore` | 32 tests pass |
| Publish | `dotnet publish src\SupplyGuard.Api\SupplyGuard.Api.csproj -c Release --no-restore -p:UseAppHost=false -p:BaseOutputPath=<isolated build directory>` | Pass; release built without interrupting the local preview |
| Package | ZIP root/required-file checks and local-data exclusions | 92 entries; DLL/deps/runtimeconfig/index/assets present; no App_Data or credentials |
| Package checksum | `.artifacts\api-norway-release-20261026-bd8815a.zip` | 8156887 bytes; SHA256 4CC9DE6670C1A6234FBB1933DC3A4AEB40741E480700BE8FF4A67E95772E8A0F |
| Runtime/security | `az webapp config show`; selected settings; SCM policy GET | DOTNETCORE 8.0, Production, Live; SCM basic publishing false |
| Existing roles | `az role assignment list` filtered by API principal | OpenAI User; lake/evidence Blob Data Contributor; Key Vault Secrets User, all resource scoped |
| Policy scope | Resource-group policy assignment query | No assignments returned at that scope; no policy or infrastructure modifications proposed |
| Configuration fingerprint | Sorted existing app settings hashed without exposing values | 29 settings; SHA256 27A2F2CC2EE42C271C96FF4F3F87C04C56096F91052856BA4503A089BD9B4AD5 |
| Hosted baseline | Authenticated browser workspace and readiness | Azure Live, existing signed-in account, one version-5 saved simulated case with original receipt; readiness HTTP 200 |
| Recovery | Previous deployed ZIP checksum and length checked against deployment record | Pass; previous portfolio release retained |

The initial publish retried locked files held by this session's local preview.
An isolated build output directory resolved the conflict; no unrelated process
was stopped, no running preview assembly was used as a release substitute, and
the final fresh publish/package checks passed.

### Deployment result - existing Azure app

OneDeploy `4e3414ab-79f1-4310-a7e7-34c3e09b1c68` completed at
`2026-10-26T13:11:26.2815833Z`, status 4, complete true, active true.
Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/

The exact hosted JavaScript, CSS and photo bytes match the verified ZIP.
A web-app-only restart loaded the matching API, then an explicit browser
reload replaced its cached older page. The fjord, aurora, Norway-flag logo,
new branding and genuine Entra identity are displayed on the hosted site.

Liveness HTTP 200; anonymous workspace HTTP 401; authenticated workspace and
backing-service readiness HTTP 200. The original account and complete saved
case representation match the captured pre-release baseline, including the
version-5 simulated receipt. No hosted records were changed.

Medicine selection, synchronised 26-week controls, receipt visibility and
disabled repeat execution pass. Hosted 390px and 768px layouts have no
horizontal overflow; the account, photo and flag stay visible. Chat reports
Fabric not connected; its composer and six prompts are disabled, and an
authenticated question returns HTTP 503 with no Replay answer.

All 29 application settings retain their original fingerprint. Runtime
resource-scoped roles remain unchanged and SCM basic publishing remains false.
No infrastructure, resource, capacity, permission, migration, Function package,
model deployment or real business integration was changed.

## Aurora background and supplied fjord photograph - 26 October 2026

Status: Validated (local preview only; no hosted deployment).

Refine the approved Norwegian design with a static aurora-inspired background,
replace the illustrated hero with the owner's attached fjord photograph, and
remove only the sidebar copy "Sample stock information only. No live orders
or messages." Keep the separate demonstration banner, synthetic-data labels,
identity distinction, case controls and chat behaviour unchanged.

The attached image shows a turquoise fjord between steep green cliffs, a
waterfall and warm clouds. Use that supplied photograph directly as a bundled
local JPEG, cropping only its white frame. Replace the decorative hero SVG
with the photo and a solid/dark-gradient text area. No external image hosts.
Use static green/teal/violet aurora ribbons on the dark page background and
sidebar, with opaque readable data/account surfaces and no new animation.

Implementation approval: owner selected "Yes, apply those changes locally".
Validate the production frontend bundle and image URL, responsive crops/layout, foreground contrast,
unchanged identity indicators, chat and retained demonstration warnings.
No backend behaviour, infrastructure, authentication control or capacity changes.

Scope amendment: owner requested removal of demo/demonstration branding, then
selected "Keep it local until real business data and operational integrations
are connected". Remove that branding from the interface and chat responses,
rename the local Replay identity to SupplyGuard Local User, and keep truthful
synthetic-data, unavailable integration and simulated-action labels. This
changes display text only, not authentication controls, workflow behaviour,
saved records or their historical audit identities. No hosted deployment.

### All validation checks pass (aurora, photograph and operational branding; local-only)

- [x] AZD installation, schema, environment, Azure authentication,
  subscription/location and provision preview: not applicable to this local-only
  display change; Azure configuration and infrastructure are unchanged.
- [x] Aspire checks, Docker context/package and Azure policy: not applicable;
  no Aspire, container, infrastructure, role or policy changes.
- [x] Build verification: frontend TypeScript/Vite, API Release build and
  existing core tests.
- [x] Local health, real workspace identity, bundled photo and original static
  aurora artwork load successfully.
- [x] Responsive layout and photo crops at 320, 390, 768, 1024 and 1680 pixels;
  account visibility, foreground contrast and no horizontal page overflow.
- [x] Interface/chat have no demo branding; synthetic-data and unavailable
  integration labels remain. Local Replay does not claim an Entra sign-in.
- [x] Chat HTTP regression checks, medicine/horizon selection, section links
  and retained local case/audit ledger are unchanged.

### 7. Validation Proof - aurora, photograph and operational branding

| Check | Evidence | Outcome |
|---|---|---|
| Frontend | `npm run build --prefix frontend` | Pass; index-DZDG4eF9.js / index-R5kuudff.css |
| API | Isolated .NET 8 SDK: `dotnet build src\SupplyGuard.Api\SupplyGuard.Api.csproj --configuration Release --no-restore` | Pass; no warnings or errors |
| Core regression | `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj --configuration Release --no-restore` | 32 tests pass |
| Chat and identity | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` | 21 assertions pass, including local identity, six grounded unbranded responses and unchanged case state |
| Assets | HTTP JPEG response; browser image decode and CSS background inspection; desktop/mobile screenshots | Photo 740 x 740, 140799 bytes, image/jpeg; original aurora visible; no external image host |
| Responsive UI | Same-origin frames at 320, 390, 768, 1024 and 1680 pixels | No horizontal page overflow; account in bounds; photo loads; no demo branding; synthetic-data warning retained |
| Readability | Protected opaque hero/account/card surfaces; desktop and 390px mobile visual inspection | Existing foreground colours/contrast retained; photo and aurora do not underlay hero text |
| Interaction | Medicine selection, synchronised 26-week controls, section anchor, local receipt, disabled re-execution and stock-cover chat | Pass; approval label is now Approve recommendation; answer remains 4 days |
| Local persistence | SHA256 of `.artifacts\chat-validation\cases.json` before/after checks | Unchanged: DB60F86250258BA0DF301596634D13A91D74172D6DB8B30B0B8C6F6579944555 |
| Scope | `git diff --name-only -- infra azure.yaml` returns no changes | Static roles, policy, Azure provisioning and packaging not applicable to this local-only display change |
| Delivery | Loopback-only Replay preview restarted with existing isolated data paths | No deployment, capacity provisioning, commit or push; historical audit identities preserved |

The initial saved-case check incorrectly used the hosted case ID against the
isolated local ledger. Inspection confirmed these are separate workspaces,
not a changed case. The corrected check preserves all six local cases,
including the existing version-5 simulated receipt, and verifies the persisted
ledger byte-for-byte. No data or audit records were edited.

## Norwegian heritage redesign and identity visibility - 26 October 2026

Status: Validated (local preview only; no hosted deployment).

Replace the understated green theme with a more distinctive Norwegian-inspired
composition, informed by researched historic design references. The owner
authorises structural exploration. Retain the Supply guard / powered by
copilot branding and all demonstration, forecast and approval boundaries.
Make the current account and authentication mode visible without representing
the local Replay identity as an actual Microsoft Entra ID session.

Research: Visit Norway's stave-church and Setesdal craft histories describe
timber construction, carved portals and the continuation of older wood-carving
traditions. Use those as inspiration for original interlaced-line details,
not copied museum artwork, sacred motifs or claims of historical authenticity:
https://www.visitnorway.com/typically-norwegian/stave-churches/
https://www.visitnorway.com/typically-norwegian/how-to-build-a-stave-church/

Proposed direction: fjord-blue and charcoal with parchment, copper and red
accents; a wide original fjord illustration, editorial headline, carved-line
crest, indexed sidebar navigation and a more purposeful summary/chart layout.
Preserve data meanings, accessible chart colours, all warnings and mobile use.

Identity: existing authenticated workspace returns name, email and a server-set
runtime profile. Display those account details prominently, even on mobile.
Only exact "Azure Live" identifies the hosted Entra authentication path.
Exact "Local Development + Replay" must show a demo session and clarify that
Entra ID sign-in is on the hosted app; unknown/loading states cannot claim a
verified login. No account is copied from another origin or substituted.

Execution approval: owner selected "Go ahead with that local redesign".
No backend/infrastructure/authentication changes or new costs. Validate the
frontend build, 320-1680px layouts, chart contrast, account-mode branches,
selection/horizon/case controls and read-only chat before hand-off.

### All validation checks pass (Norwegian redesign; local-only)

- [x] Frontend TypeScript/Vite build and diff checks pass.
- [x] Azure authentication, ARM/Bicep validation/what-if, Docker, policy and
  static role changes are not applicable: this phase only changes the
  frontend and documentation, with no new infrastructure or backend changes.
- [x] Desktop and 390 x 844 mobile screenshots inspected. Original fjord
  artwork, carved-line crest, section links and account panel are visible.
- [x] At 320, 390, 768, 1024 and 1680 pixel iframe widths, no horizontal page
  overflow; account stays visible. Focus outline is 3 pixels.
- [x] Isolated iframe UI fixtures cover exact Azure Live, Replay and unknown
  profiles: only Live shows Microsoft Entra ID, Replay states no local Entra
  sign-in, unknown cannot claim authentication. Name/email remain visible.
  These are display-branch tests, not new Entra authentication tests.
  Fetch mocks were restored and temporary iframes removed.
- [x] Existing hosted browser still displays its signed-in account. The local
  demo account is separate; no sign-out, credential transfer or Entra changes.
- [x] Section navigation reaches its target, medicine selection updates the
  detail view, 26-week selectors synchronise, simulated receipt remains and
  execution stays disabled. Chat returns grounded stock cover and sources.
- [x] All 20 existing chat HTTP checks pass, including ledger preservation.
  Mobile chat stays within left 8/right 367, top 16/bottom 776 at 390 x 844.
- [x] Contrast: muted text 5.68:1, primary button 7.08:1, hero title 13.22:1,
  hero accent 7.98:1; all chart lines >=4.90:1 against the plot surface.
  Not a full accessibility or production security certification.

### 7. Validation Proof - Norwegian redesign only

| Check | Evidence | Outcome |
|---|---|---|
| Frontend | `npm run build --prefix frontend` | Pass; index-TlCVEAjt.js / index-DMw9ckqu.css |
| Layout and interaction | Desktop, five iframe widths, section navigation, medicine/horizon controls, receipt and chat | Pass; warnings and state boundaries retained |
| Identity display | Scoped iframe fixtures for Live/Replay/unknown; existing hosted account read-only inspection | Pass; no fake local Entra session |
| Regression | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` | 20 assertions pass; cases unchanged |
| Scope | Frontend/docs only for this phase; existing backend/infrastructure untouched | Azure role/policy/deployment steps not applicable |
| Delivery | Loopback Replay preview only | No hosted deployment or push |

## Visual refresh and branding - 26 October 2026

Status: Validated (local preview only; no hosted deployment).

Scope: refresh the existing React dashboard and chat styling, replace the
sidebar letter logo with an original vector mark, and display "Supply guard"
with the subtitle "powered by copilot". Preserve all data, authentication,
warnings, case decisions and read-only chat behaviour. No infrastructure,
licensing, permissions or capacity changes.

The owner selected "Nordic minimal: soft-grey canvas, forest-green accents,
crisp typography" and approved the local redesign. Use warm-white cards,
a forest sidebar, restrained shadows and clear chart/status colours. Replace
the cartoon header artwork with an abstract supply-network illustration.
Validate the frontend build, desktop/mobile layouts, chart readability,
keyboard focus and existing interactions before handing over the local preview.

### All validation checks pass (visual refresh; local-only scope)

- [x] No backend, infrastructure, identity, tenant or capacity changes.
- [x] Azure authentication, infrastructure recipe validation/what-if, Docker
  build, deployment policy and static role changes are not applicable to this
  frontend-only local phase. Existing Bicep deployment records are unchanged.
- [x] Frontend TypeScript/Vite build and diff whitespace checks pass.
- [x] Desktop screenshot inspected: new shield/network branding, forest sidebar,
  soft-grey canvas, warm-white cards, status badges and dark chart series.
- [x] Browser medicine selection and both 13/26-week horizon controls remain
  synchronised; the selected simulated case retains its receipt and disabled
  execution control. No case mutation was performed.
- [x] Same-origin iframe viewports at 320, 390, 768, 1024 and 1680 pixels have
  no horizontal page overflow. The subtitle remains visible on mobile;
  keyboard-focus outline is 3 pixels. Mobile chat bounds remain inside the
  viewport (left 8/right 367, top 16/bottom 776 at 390 x 844).
- [x] Mobile chat screenshot inspected and grounded stock-cover answer confirmed:
  160 units / 40 units per day = 4 days. All 20 existing chat HTTP checks pass,
  including unchanged case/approval state.
- [x] Palette contrast checked: normal text 12.62:1, muted text 5.80:1,
  primary-button text 6.94:1, sidebar subtitle 7.86:1 and chart series
  4.63:1 or higher against the plot surface. This is not a full accessibility
  certification.

### 7. Validation Proof - visual refresh only

| Check | Evidence | Outcome |
|---|---|---|
| Frontend | `npm run build --prefix frontend` | Pass; index-BxJhiXbH.js / index-BFUyQJw5.css |
| Functional UI | Local desktop and five iframe widths; medicine selection, horizons, receipt and chat | Pass; no page overflow or state mutation |
| API regression | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` | 20 assertions pass |
| Scope | No infrastructure/backend changes in this visual-refresh phase | Azure auth/ARM, Docker, roles and policy changes not applicable |
| Delivery | Existing loopback-only Replay preview | Not deployed or pushed; hosted app remains unchanged |

## In-app supply-chain chat - 26 October 2026

Status: Validated (local implementation only; not approved for hosted deployment).

The owner selected "Build the chat UI/backend locally now; connect live Fabric
once ready". Implement and validate the UI/backend locally. Local Replay may
answer bounded questions from the actual synthetic catalogue/forecast, labelled
as rule-based Replay with no Fabric or model inference. Hosted Live must remain
visibly unavailable until a real Fabric data-agent connection and delegated
authentication have been implemented and validated.

### Proposed user experience

Add an accessible chat panel to the existing medicine dashboard, with clickable
starter questions and context from the selected medicine. Support portfolio and
medicine-specific questions, follow-up messages, visible loading/cancellation
and clear upstream or permission errors. Answers must identify synthetic data,
state freshness/source limitations and distinguish forecast assumptions from
observed events. Do not imply that supplier delays or causal explanations are
known when the connected data does not establish them.

Initial prompt examples:

- Which medicines are forecast to run short within eight weeks?
- Why is this medicine's projected stock falling?
- How long will current stock last if no deliveries arrive?
- When is the next planned delivery, and how many units are expected?
- How has demand for this medicine changed over the historical period?
- Which assumptions or missing data make this forecast uncertain?

Only offer prompts supported by the configured data sources. Show selected
medicine context explicitly; retain prior turns without silently changing the
subject when the dashboard selection changes.

### Proposed implementation and boundaries

Use a separate React chat component and authenticated backend endpoints, keeping
Fabric bearer tokens server-side. Connect the backend to a published Fabric
data agent through a supported MCP client. Preserve the allowlist, same-origin
request checks and user-level Fabric permissions. Existing sign-in does not
acquire downstream Fabric user tokens, so delegated-token acquisition and any
required consent must be explicitly configured and validated.

Keep chat read-only: no case creation, proposal decisions, execution, purchases
or regulatory submission tools. Bound inputs, conversation size and runtime.
Do not render model-provided HTML or use an elevated identity as a silent
substitute for user permissions. Report disconnected/paused/unavailable Fabric
explicitly; do not present scripted or local answers as live Fabric results.
Local Replay, if used for engineering checks, must remain labelled and must not
activate in the hosted Live profile.

Build and validate locally before a separately validated hosted release.
Cover prompt/context handling, unauthorised access, invalid/oversized inputs,
upstream failures, cancellation and unchanged case/approval behaviour.
Do not deploy the app or change Entra permissions/tenant settings during local
preparation. No new capacity costs beyond the existing approval are authorised.

### Outstanding live integration prerequisites

No Fabric capacity, Lakehouse or published data agent exists. Tenant home
region, AI/network settings, source permissions and the delegated authentication
path still need validation. The owner chose local UI/backend preparation first;
these live-integration checks do not block labelled local engineering validation.

### All validation checks pass (local-only scope)

- [x] Core validation: frontend type-check/build, API build, 32 passing domain
  tests including chat prompts, grounding, follow-ups and request boundaries.
  Azure CLI auth, ARM validate and what-if are not applicable: no Azure
  deployment or infrastructure change is proposed in this local phase.
- [x] Docker build: not applicable; existing .NET/React application, no container.
- [x] Azure policy/static roles: no infrastructure, role, Entra permission or
  tenant setting changes. Existing API authentication/allowlist and same-origin
  middleware apply to chat. Hosted authentication and Fabric permission
  integration are not claimed as validated by local Replay.
- [x] Local HTTP checks: all six grounded prompts, snapshot calculation,
  follow-up context, unsupported actions, malformed/oversized bodies,
  same-origin checks and unchanged case/approval state pass.
- [x] Browser: prompts and grounded answers, frozen medicine context across
  dashboard selection changes, new-chat context, surfaced upstream failure,
  cancellation with restored question, HTML-as-text and six-question cap pass.
  A same-origin iframe provided a real 390 x 844 viewport; it exposed a fixed
  panel/scrollbar width issue. Replacing viewport-width sizing with containing
  block percentages fixed it; final mobile bounds are left 8/right 367,
  top 16/bottom 776, with no panel overflow. Screenshot inspected.
- [x] Final review/diff check and validation proof.

### 7. Validation Proof - local chat only

| Check | Commands/evidence | Outcome |
|---|---|---|
| Frontend | `npm run build --prefix frontend` | TypeScript and Vite pass; final assets index-DF8dBysh.js / index-CWYtV-Cb.css |
| Core | `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj --configuration Release` | 32 pass, including bounded chat/grounding/validation tests |
| API | `dotnet build src\SupplyGuard.Api\SupplyGuard.Api.csproj --configuration Release` | Zero warnings/errors |
| HTTP | `scripts\Test-Chat.ps1 -BaseUri http://127.0.0.1:5192` | 20 assertions pass, including after the local ledger contains cases |
| Existing behaviour | `scripts\Test-LocalJourney.ps1 -BaseUri http://127.0.0.1:5192 -OutputDirectory .artifacts\chat-validation\journey` | 30 assertions pass across all four scenarios and approval/execution boundaries |
| Browser | Local loopback app, desktop and real 390-pixel iframe viewport | Grounding, context, errors, cancellation, safe text, cap and mobile layout pass |
| Scope | No changes beneath infra; existing API auth/allowlist applies to both routes | No role/Entra/tenant changes or hosted deployment |
| Diff | `git diff --check` | Pass |

The global host had no .NET SDK and frontend packages were absent. Restored
locked frontend dependencies with npm ci and installed Microsoft's .NET 8 SDK
8.0.427 into this session's isolated tools folder. No dependency manifest or
lockfile change was required. All HTTP/regression activity used isolated local
Replay storage under .artifacts\chat-validation, never the hosted case.

This validates local code, not live Fabric queries, delegated user access,
clinical safety, production performance or deployment readiness for Fabric.
No MCP client/agent connection or live data source is implemented in this phase.

## Incremental Fabric phase - 26 October 2026

Status: Preparing; Fabric user enrolment resolved, tenant home region and private-networking prerequisites outstanding. No capacity provisioned.

### Scope and cost approval

The owner explicitly approved F2 pay-as-you-go in Sweden Central in subscription
837e8181-490b-4b26-88de-1e3a895924e0, tenant
b1687307-eff6-4c06-98a5-b11dd5b1c503, with autoscale billing off and a pause
after initial validation. Use existing resource group rg-supplyguard-dev-def4.
The presented compute estimate is GBP 0.2868/hour, excluding storage, network
and VAT. No larger SKU, extra paid services, US trial or corporate-subscription
deployment is approved.

Keep the running application, SQL approval ledger, saved case, model deployments
and storage restrictions unchanged. The analytical extension uses synthetic data.

### Preparation evidence and outstanding gates

Device-code login succeeded for the existing tenant-native demo account.
Initial Fabric API access returned UserNotLicensed. The owner then completed
portal enrolment; capacities and workspaces API calls now succeed, with no
capacities and only the personal workspace returned.

Microsoft.Fabric is NotRegistered. Provider metadata lists Sweden Central;
the regional provider usage API reports CapacityQuota limit 512 CU and current
usage 0 CU. No provider registration or resource creation has occurred.

The owner intends to integrate Fabric data agents into the app. Include a
published, read-only data agent over curated data in the design, with a supported
MCP backend client, identity/permission checks, processing-boundary review and
workload-specific private-networking validation. Paid F2 meets the feature's
entry-capacity prerequisite, not a production sizing guarantee. No additional
Foundry resources or cross-geography processing settings are approved.

Before deployment: verify enrolled Fabric API access, workspace permissions,
tenant settings/home region, capacity-unit quota, required source permissions
and supported private connectivity. Prepare and validate the additive
infrastructure; do not reuse the historical code-release validation below.
After any approved provisioning, validate the intended workload and explicitly
pause the capacity, verify its paused state and record outcomes.

### Current validation status

No new infrastructure template, what-if, deployment or Fabric private read/write
probe has passed. Historical validation below applies only to the old app release.

## Historical long-range forecast release

Status: Deployed (16 October 2026 code-only release)

## Current release - 16 October 2026, 15:00 BST

The user explicitly authorises publishing all current forecasting changes to the existing public app: "change it in the public app, just do all chnages there".
The subsequent request to clarify stock statistics is included: explicit units used each day, days without deliveries, calculation cards, next delivery, warning key and chart explanations.
The next revision adds an all-six-medicine chart with distinct colours and selectable legend, synchronised 13/26-week controls and an independent daily depletion chart for each selected medicine.
The target, region and code-only azcli recipe below are unchanged. Publish the locally verified six-month history, 13/26-week forecast, synthetic six-to-eight-week warning scenarios, evidence tables and case-selection fix.
No infrastructure, authentication, database schema, model or Functions changes; no hosted case mutations.
Preparation is complete: frontend builds, 19 domain tests pass, real local forecast checks and 30 Replay journey assertions pass, and browser checks confirm horizon selection, warning charts and case-selection persistence.
Rebuild/publish into a fresh release directory, verify package contents, recheck Azure target/authentication, capture the authenticated case baseline, then deploy with Entra-authenticated ZIP deployment.
Retain the preceding employee release ZIP for rollback. Verify actual deployment completion, liveness, anonymous workspace denial, authenticated forecast payload, live charts and unchanged case state.

### Current release validation proof

### All validation checks pass

- [x] Core validation: correct authenticated subscription/tenant and running Sweden Central App Service, fresh frontend build, 19 passing domain tests, fresh API publish and diff check, 16 October 2026 15:01 BST. Infrastructure compilation/validate/what-if is not applicable to this code-only release.
- [x] Docker build: not applicable; .NET ZIP deployment.
- [x] Azure Policy Validation: SCM basic publishing remains false; applicable policy-assignment query returns none; API managed-identity assignments remain unchanged (OpenAI User, lake/evidence Blob Data Contributor, Key Vault Secrets User).
- [x] Functional validation: real local forecast API checks and 30 existing journey assertions; live browser baseline is one simulated case, version 5, receipt sim-ef8f55ea3e844c9092843207936be0f4, unchanged.
- [x] Package: .artifacts\api-forecast-clarity-20261016.zip, required root files/static assets present; App_Data absent. Previous employee release retained for rollback.

Fresh final build at 15:03 BST: `npm run build`, `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release --no-restore` (19/19), `dotnet publish` to the fresh clarity directory and `git diff --check` all pass.
Final real local API `scripts\Test-Forecast.ps1 -BaseUri http://127.0.0.1:5189` passes, including a current-stock investigation without approval/execution.
Browser checks confirm explicit "40 units used each day", "160 units ... = 4.0 days" calculation, four stock/delivery cards, warning key, no old shorthand and no horizontal overflow at 737 pixels. Visual inspection confirms readable six-medicine rows.
Static resource-scoped roles match the unchanged runtime dependencies; no infrastructure template is being deployed.
Final ZIP: 8,056,058 bytes; SHA-256 2749D6E9ABAC8E5015BCA83F3135C3172028EC99B5DFFDE4CCD65BC81B09AC65.
Assets: index-BAs9vhNX.js and index-CeLI3huS.css.
Validated through the azure-validate workflow on 16 October 2026 at 15:04 BST; all applicable checks pass, no unresolved failures.

### Portfolio revision validation - 15:08 BST

The same target, scoped roles, no-infrastructure policy checks and code-only recipe apply. Fresh TypeScript/Vite build, API publish and diff checks pass; 19 domain tests passed again at 15:06 BST.
Local browser clicked all six medicine rows: each selected detail name, small daily stock graph title and computed days of supply matched its medicine. Main chart has exactly six lines with six unique colours and six named legend buttons. Selecting the legend updates the medicine. Both controls switch together to 26 weeks; all six portfolio series contain 27 points (today plus 26 weeks). No horizontal page overflow at 737 pixels; chart and legend visually inspected.
Final ZIP .artifacts\api-portfolio-final-20261016.zip is 8,057,391 bytes, SHA-256 43EA28CFCC9943467EDD0DF4D4869C10799E62D385B499B033F3AFF95DEED291. Required root files are present, App_Data absent. Assets index-7U-BvUQl.js and index-D28cN--W.css.
Portfolio revision validated through the azure-validate workflow at 15:09 BST; no unresolved failures.
The preceding clarity release deployed successfully as 72faee65-1feb-4a35-ae5e-a5fdbaa416e6 at 14:04:47Z. It required an explicit App Service restart before the API loaded the new assembly; the live authenticated workspace then confirmed the outlook payload and four detail cards. The final portfolio revision must verify both the payload and matching static assets, not just deployment completion.

Historical results below apply only to the preceding employee release.

### Final portfolio deployment result

OneDeploy 0bcf7ebd-5d87-478f-8b65-aad53e4133cb completed at 2026-10-16T14:10:01.1303744Z, status 4, complete true, active true.
Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/
Exact final assets confirmed; liveness HTTP 200 and anonymous workspace HTTP 401. Authenticated browser confirmed six medicines each with 26 history and 26 future weeks, six chart lines/colours, all six medicine-specific row selections and small charts, legend selection, synchronised 26-week controls and unchanged existing case version/status/receipt.
Live resource-scoped managed-identity roles remain unchanged. No infrastructure, Functions, model, authentication or hosted case changes. Previous packages retained for recovery.

## Previous release record

## 1. Scope and approval

Code-only update to the existing application, authorised by the user's request on 16 October 2026: "make the changes to the public app".
Deploy the dark employee dashboard, original capsule illustration and six-medicine synthetic catalogue.
No infrastructure, authentication, model, database schema or Functions deployment changes.
Do not approve, reject, execute or invalidate any case.
The target matches the previously approved deployment. A confirmation was presented; the user requested autonomous continuation. The explicit request to update the public app authorises this bounded code release.

## 2. Target

- Subscription: 837e8181-490b-4b26-88de-1e3a895924e0
- Tenant: b1687307-eff6-4c06-98a5-b11dd5b1c503
- Resource group: rg-supplyguard-dev-def4
- Region: Sweden Central
- App Service: app-supplyguard-dev-def4
- Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/
- Azure CLI profile: C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\.azure-capstone-auth

## 3. Recipe

recipe.type: azcli

Use the existing Entra-authenticated App Service ZIP deployment route.
Build the React assets, test the .NET core, publish the API and package the publish directory contents.
Keep the existing Functions application and all configuration unchanged.

## 4. Prerequisites

Located the existing isolated .NET SDK 8.0.426 under the session files directory.
Azure account and existing app were read successfully on 16 October 2026; subscription, tenant, hostname and Sweden Central location match.
Review source changes and preserve unrelated working-tree changes.
No new resources or capacity changes: quota/provisioning and AZD environment creation are not applicable.

## 5. Release and verification

Build frontend, run domain tests, publish API, check package layout and diff.
Deploy the API ZIP, wait for actual deployment completion, then check liveness, unauthenticated denial, authenticated workspace and six medicine rows.
Confirm the dark interface, illustration, medicine selection and stock chart without creating or mutating cases.

## 6. Recovery

Retain the previous API package if present. If release health fails, diagnose and restore the known previous package without changing infrastructure or weakening authentication.

## 7. Validation Proof

### All validation checks pass

- [x] Core validation: authenticated Azure CLI, correct existing target, frontend build, domain tests and API publish.
- [x] Infrastructure validation/what-if: not applicable; no infrastructure deployment.
- [x] Docker build: not applicable; existing .NET App Service ZIP deployment.
- [x] Azure policy validation: target SCM basic publishing remains disabled; no resource changes. Applicable policy-assignment query returned none.
- [x] Role verification: existing signed-in user has inherited Owner; API roles match unchanged resource-scoped lake/evidence Blob Data Contributor, Key Vault Secrets User and OpenAI User assignments.
- [x] Local API checks: all six catalogue medicines match real API-created sources; invalid medicine returns HTTP 400. Existing 30 Replay journey assertions pass.

Fresh build and 13/13 domain tests passed on 16 October 2026 using isolated SDK 8.0.426.
API publish succeeded; frontend assets were included. Packaging detected pre-existing local Replay fixtures under App_Data; the API project now excludes App_Data from content/publishing. Republish to a fresh directory confirmed their absence.

| Check | Command run | Result | Timestamp (BST) |
|---|---|---|---|
| Azure target | `az account show`; `az webapp show` | Correct existing subscription, tenant and running Sweden Central app | 2026-10-16 14:37 |
| Frontend | `npm run build` in frontend | TypeScript and Vite pass | 2026-10-16 14:38 |
| Domain | `dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c Release` | 13/13 pass | 2026-10-16 14:38 |
| Real local API | GET workspace and POST six medicines; POST invalid medicine | Six matching sources; invalid input HTTP 400 | 2026-10-16 14:39 |
| Regression | `scripts\Test-LocalJourney.ps1 -BaseUri http://127.0.0.1:5188` | 30 assertions pass, isolated local data only | 2026-10-16 14:39 |
| Publish | `dotnet publish src\SupplyGuard.Api\SupplyGuard.Api.csproj -c Release -o .artifacts\api-employee-release-20261016` | Pass; required root files and static assets present, App_Data absent | 2026-10-16 14:39:59 |
| Package | `ZipFile.CreateFromDirectory` and `Get-FileHash` | 8,046,975 bytes; SHA-256 EDFBF6B050642BC7181F6AE8CDF5C067768ED16E41F973434681503D9A3B08B2 | 2026-10-16 14:39:59 |
| Diff | `git diff --check` | Pass | 2026-10-16 14:39:59 |
| Roles/policy | `az role assignment list`; `az policy assignment list`; publishing policy GET | Sufficient unchanged roles, no applicable policy assignment results, SCM basic publishing false | 2026-10-16 14:38 |

Validated by: azure-validate skill; all prescribed checks completed and failures resolved, 16 October 2026 14:40 BST.

### Pre-release live baseline

Authenticated workspace HTTP 200; one existing case `43d8da6f822042d985a0eaa3b42523e4`, version 5, status simulated, receipt `sim-ef8f55ea3e844c9092843207936be0f4`. This state predates this release and must remain unchanged.

## 8. Deployment result

App Service OneDeploy `c33138be-c90d-42ca-9155-43b25d606b3e` completed successfully at 2026-10-16T13:41:16Z, status 4, complete true.
Endpoint: https://app-supplyguard-dev-def4.azurewebsites.net/

Post-release liveness HTTP 200; unauthenticated workspace HTTP 401. The homepage serves the exact new JS `index-D23-HguW.js` and CSS `index--i4uREya.css`.
Authenticated post-release verification completed at 14:43 BST after user sign-in: workspace HTTP 200, six medicines displayed, dark navy background and capsule illustration confirmed, and architecture/model/workflow details absent from the employee view.
Selecting Salbutamol updates the chart to 45 units, 15/day and a three-day illustrative stockout. The live availability panel was visually inspected.
The existing case remains version 5, simulated, with the same receipt as the pre-release baseline. No cases were created or changed.
API managed-identity roles were rechecked unchanged, and SCM basic publishing remains false.
No infrastructure, Functions, model or authentication configuration changes, and no hosted case mutations were performed.
The previous `.artifacts\api.zip` remains available for recovery. No commit or push was made.

---

# Synthetic supplier price-shock review case

Status: Validated

## 1. Project overview

Add a dedicated synthetic case scenario for a medicine with a published
forecasted shortfall within 90 days. Only one supplier will have stock, and
its scenario quote will be three times the usual unit price. Clearly label
the quote and supplier availability as scenario assumptions. Keep the case
pending human approval and do not change the shared Fabric source release.

## 2. Requirements and Azure context

Existing development proof-of-value; use the already deployed resources only.

- Subscription: `ME-MngEnvMCAP246494-sagoudie-1`
  (`837e8181-490b-4b26-88de-1e3a895924e0`).
- Region: Sweden Central.
- App Service: `app-supplyguard-dev-def4`, resource group
  `rg-supplyguard-dev-def4`.
- Endpoint: `https://app-supplyguard-dev-def4.azurewebsites.net/`.
- No infrastructure, identity, network, configuration, Fabric publication or
  Function App changes.
- One live investigation uses the existing Azure OpenAI workflow and may incur
  model charges. No approval or simulated purchase execution is included.

## 3. Components

Modify the existing .NET API and Core case-source workflow. The existing
frontend already renders server-provided case-source options and proposal
summaries; do not rebuild or replace frontend assets. The un-deployed
full-page chat changes and unrelated working-tree edits are explicitly out of
scope.

The synthetic case will use Warfarin (`MED-7029`), whose published outlook
first reaches negative net stock in 56 days. Its per-case source will have
only `SUP-01` stocked (7,080 units), with a scenario quote of £30 per unit
against its recorded £10 usual price. Other suppliers have zero available
units. The quote and availability are clearly labelled synthetic assumptions,
not actual supplier commitments or prices. A deterministic proposal reason
will state that the 3× price requires human review.

The case-specific source and evidence are append-only records in the existing
source/evidence stores. The shared Fabric release and its current pointer are
not modified. The case is to finish at `awaitingApproval` with approval
`pending`; it must not be approved, executed or communicated externally.

## 4. Recipe

`recipe.type: azcli`. Build and publish the existing API to a ZIP package and
deploy it to the existing App Service with the previously used Entra-
authenticated `az webapp deploy --type zip` route. Do not deploy the Function
App or provision infrastructure. Preserve the currently deployed frontend
assets exactly. Prepare and verify a recovery package before any deployment;
stop if the exact prior API package cannot be recovered.

## 5. Architecture

Keep the existing Linux App Service, .NET 8 API, Azure SQL case store, ADLS
Gen2 per-case source releases, Blob evidence store and Durable Functions
workflow. Add a Fabric-backed price-shock case source without changing the
shared Fabric dataset. The case will use existing source fingerprinting and
publication integrity checks. Investigation remains approval-gated.

## 6. Provisioning limits

No new resources or scaling; additional provisioning quota is not applicable.
The single existing Azure OpenAI investigation is the only expected metered
operation.

## 7. Execution checklist

- [x] Obtain approval of this exact release scope and investigation cost gate.
- [x] Implement and test a fingerprinted case-specific source and deterministic
  human-review summary; validate the 90-day forecast gate and zero stock for
  the four non-selected suppliers.
- [x] Verify the API build and focused tests; preserve current frontend assets
  and capture an exact rollback package.
- [x] Complete `azure-validate` successfully before deployment.
- [ ] Deploy only the API to the verified existing App Service; confirm
  liveness, authenticated workspace, and scenario availability.
- [ ] After deployment, create one Warfarin case and, only with explicit
  metered-investigation approval, run one hosted investigation.
- [ ] Confirm the case is pending human review, no other cases changed, and
  the shared Fabric release pointer is unchanged.

## All validation checks pass

- [x] 1. Core Validation (CLI, auth, build, validate, what-if) — all five
  checks passed against the approved subscription.
- [x] 2. Docker Build (not applicable; this is an App Service ZIP deployment).
- [x] 3. Azure Policy Validation — the deployed App Service has ten effective
  policy states and all are exempt; no policy denial applies to this code-only
  release.
- [x] Current API Release publish and focused Core tests.
- [x] Static role verification; no role or infrastructure changes are included.
- [x] Recheck the live target runtime and policy state after restoring access.

## 8. Validation proof

The Release API publish succeeded and the Core test suite passed (104 passed,
2 skipped). Validated 20 November 2026 at 17:49 UTC. The AZCLI validation helper passed
all five checks against subscription
`837e8181-490b-4b26-88de-1e3a895924e0`: CLI installed, authenticated,
Bicep compiled, subscription validation succeeded, and what-if succeeded.
Its textual summary reports 14 create, 71 modify and 84 delete lines. The
machine-readable full-resource what-if for the same isolated inputs returned
42 resource modifications, 21 no-change, 19 ignored and nine unsupported,
with zero resource creates or deletes. No infrastructure is included in this
release.

The Azure Policy MCP remains authenticated to the wrong tenant, so policy
state was checked through the authenticated Azure CLI. The deployed App
Service has ten effective policy states, all exempt (Audit/AuditIfNotExists);
no policy denial applies to this API package deployment. Sixty-five existing
Audit findings remain on the Key Vault; that resource and its configuration
are unchanged and outside this code-only release.

Static Bicep review confirmed existing API and Function role assignments are
scoped to the Key Vault, storage accounts and Foundry account; this API-only
release changes no identity or role. Azure CLI confirms the App Service is
running in Sweden Central with `DOTNETCORE|8.0`; `/` and `/healthz` return
HTTP 200. Node.js 26.13.0 is used only for local frontend tooling.

`dotnet test tests\SupplyGuard.Core.Tests\SupplyGuard.Core.Tests.csproj -c
Release --no-restore` passed (104 passed, 2 skipped), and the Release API
publish succeeded.

The Release ZIP SHA-256 is
`CECF4F04533CCE867B37E0131B79C6F549910B17B4812BD9E89F0A17BBEBF1E6`; the
rollback ZIP SHA-256 is
`150DCF5CB4EAD3304FC38484881F71850E400A3086E98582899CCD2551965950`.
Release package:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\price-shock-case-release-07ba4e3012cd4ddba48b79fecfca4059\api-release.zip`.
Rollback package:
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\price-shock-case-release-07ba4e3012cd4ddba48b79fecfca4059\api-rollback.zip`.
Both contain the current live index (`7B8988ED09429C1C24B8FF488680A815036D25B2DA7CE242E5EA762C88936D21`),
JavaScript (`06833BEFEAF1B0E84EEAEF33852A5D589ADA5FCF6DBEF0F01A9E7886819298CC`)
and CSS (`BA94E9385848DB3671CF45D42CCC76DD27951941F1530869EAA0993B0BF07E34`),
matching the 20 November release record. The original deployed API ZIP is retained at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\release-package-20261118-2019\api.zip`.
The API deployment, case creation and hosted investigation have not run.

## 9. Deployment and live verification

Pre-deployment checks completed 20 November 2026: the owner confirmed the
existing subscription and Sweden Central location; the resource group exists,
the App Service is running with `DOTNETCORE|8.0`, and `/healthz` returns 200.
The live index and both directly referenced assets still match the recorded
release hashes. Existing API and Function role assignments were captured at
`C:\Users\sagoudie\.copilot\session-state\c6472bba-852c-4460-ba93-694b18cc94fc\files\price-shock-case-release-07ba4e3012cd4ddba48b79fecfca4059\roles-before.json`.

The verified API ZIP was deployed with `az webapp deploy`, `--clean false`,
`--restart true` and synchronous completion. Deployment
`839a53a9-1407-43a9-8042-deee8744644e` completed as `RuntimeSuccessful` with
one successful instance and no failed instances. The post-deployment `/` and
`/healthz` endpoints return HTTP 200; `/` still matches the approved frontend
index hash. API and Function role assignments each still match their five-role
baseline. The authenticated workspace showed the existing Fabric dataset
release `sg-6f0205ada0c919ca62c86bc7`; no Fabric publication or investigation
was run.

On 23 November 2026, created and ran one approved hosted investigation for
Warfarin (`MED-7029`) using the synthetic 3x supplier price-shock scenario.
Case `fa764c41c6ea4e0eae35b63c947625eb` completed at version 3 with status
`awaitingApproval`; its approval status is `pending`. The investigation used
seven model calls and three read-only supplier-tool calls. It found SUP-01 was
the only eligible supplier, with synthetic stock of 7,080 units and a quote of
£30/unit versus its £10 usual price. The forecast shortfall is in 56 days.
The human-review reason explicitly calls out the 3x increase. The review
deadline shown by the app is 23 November 2026 at 14:51 UTC.

The live workspace still has eight cases, including the unintended open
Amoxicillin case `f30072d71f4848bc8488dce9dac97663` (version 1) created while
opening the form before the pause. It remains uninvolved in the Warfarin
investigation; no approval, simulated action or deletion was performed.
The current Fabric release remains `sg-6f0205ada0c919ca62c86bc7` with SHA-256
`1b1104c3f51ed8630d9614fe71bcadcd5079770683c3bf0334263239c1187b68`.
No Fabric publication, Functions deployment, configuration or infrastructure
change was made.
