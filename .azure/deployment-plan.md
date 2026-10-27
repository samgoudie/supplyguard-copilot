# SupplyGuard executive dashboard and Fabric scenario planning

Status: Validated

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

The currently deployed Fabric backend is newer than this branch. Bring only the necessary
existing Fabric reader/contracts/tooling into this implementation branch without editing,
resetting or deleting the other session's worktree. Preserve its uncommitted source intact.
Retain baseline freshness enforcement and all existing case-release bindings.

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
