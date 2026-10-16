# SupplyGuard long-range forecast release

Status: Deployed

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
