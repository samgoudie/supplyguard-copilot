# Azure deployment record

Recorded **16 October 2026**. **Infrastructure provisioned; application release verification remains partial.** Do not present this as a completed authenticated cloud demonstration or a compliance certification.

## Deployment identity

| Setting | Value |
|---|---|
| Subscription | ME-MngEnvMCAP246494-sagoudie-1 |
| Subscription ID | `837e8181-490b-4b26-88de-1e3a895924e0` |
| Directory | `b1687307-eff6-4c06-98a5-b11dd5b1c503` |
| Resource group | `rg-supplyguard-dev-def4` |
| Hosting region | Sweden Central |
| Application | https://app-supplyguard-dev-def4.azurewebsites.net |
| Authorised user | `sagoudie@MngEnvMCAP246494.onmicrosoft.com` |

[Resource group in Azure](https://portal.azure.com/#@/resource/subscriptions/837e8181-490b-4b26-88de-1e3a895924e0/resourceGroups/rg-supplyguard-dev-def4/overview)

## What exists

| Service | Actual deployment |
|---|---|
| Web/API | `app-supplyguard-dev-def4`, Linux App Service B1 |
| Durable workflow | `func-supplyguard-dev-def4`, Flex Consumption, 2,048 MB, no always-ready instances |
| SQL | `sql-supplyguard-dev-def4`, `SupplyGuard`, Standard S0, Entra-only |
| Source lake | `stsglakedevdef4`, Data Lake Storage Gen2 |
| Evidence | `stsgevidencedevdef4`, separate Blob Storage account |
| Durable backing | `stsgworkflowdevdef4`, separate Blob/Queue/Table storage |
| Inference | `ai-supplyguard-dev-def4`, primary `gpt-5.4-mini` / `2026-03-17`; comparator `gpt-5-mini` / `2025-08-07` |
| Secrets | `kv-supplyguard-dev-def4`, private endpoint and Entra role-based access |
| Monitoring | `log-supplyguard-dev-def4`, `appi-supplyguard-dev-def4` |
| Networking | `vnet-supplyguard-dev-def4`, nine private endpoints, seven private DNS zones |

Both model deployments are **DataZoneStandard**, capacity 50, pay-per-token rather than reserved throughput. EU Data Zone inference may process within the EU outside Sweden; there is no Global inference fallback. Flex's maximum of 40 instances is a scaling limit, not 40 continuously billed instances.

The [simple architecture drawing](architecture/supplyguard-architecture.png) shows six logical components, not the total billable resource count. API-owned SQL/lake/evidence access and authenticated workflow callbacks are distinguished. The editable SVG and Excalidraw sources are beside the PNG.

## Observed checks and remaining blocker

The API returns HTTP 200 liveness. Unauthenticated workspace/readiness calls and the Function gateway return HTTP 401. Static assets render, and the login link reaches the correct tenant's authorisation-code flow with Proof Key for Code Exchange (PKCE). The Key Vault credential reference reports `Resolved`.

The API successfully initialised SQL, evidence and lake dependencies after restoring the human SQL administrator. Temporary managed-identity administrator access and the startup probe are both disabled. Storage shared-key access is disabled, and SQL/OpenAI/Key Vault/storage public network access remains disabled. SCM/FTP basic publishing is disabled on both compute apps; packages were published using Entra authentication.

Both real models passed one normal-shortage probe, including strict numeric, source-evidence and bilingual-output validation. Primary: 4,398 input / 657 output tokens, four model calls and four tools, 8.284 seconds. Comparator: 5,037 / 1,651 tokens, four calls and four tools, 14.072 seconds. These are individual observations, not a benchmark or clinical evidence.

**Remaining blocker:** the user was unavailable for interactive Entra sign-in. The callback, allowed-user decision, complete hosted Durable investigation, approval, simulation and cloud idempotency/source-change journey are therefore **not verified**. No identity was impersonated and authentication was not bypassed. Function bindings are present, but that alone is not full workflow proof.

Local regression remains separate: 12 domain tests and 30 Replay journey assertions passed. See [build evidence](build-status.md).

## Costs

Allow **£85-£150/month before VAT and unresolved incremental Defender charges**, assuming continuous hosting and small demonstration usage. App Service, SQL, nine private endpoints and seven DNS zones contribute approximately **£72.96/month** before variable compute, storage, logs, inference and traffic. Private networking/DNS alone is approximately **£51.92/month**.

The accepted primary-model probe equates to approximately **0.52p** at the retrieved uncached token rates, excluding earlier failed attempts. It is not an Azure invoice or a reliable per-case average. Existing Defender protections were not disabled; scanning and post-trial security charges need an actual price-sheet/billing review. See [the dated cost model](cost-model.md).

## Redeploy code

These commands target this specific capstone. Use the isolated Azure CLI profile; a fresh workstation must authenticate to the stated directory/subscription first. The identity bootstrap scripts also deliberately target this environment and require their own Graph permissions.

```powershell
$env:AZURE_CONFIG_DIR = 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\.azure-capstone-auth'
$repo = 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\supplyguard-copilot'
Set-Location $repo
& "$repo\scripts\Build.ps1"
dotnet publish "$repo\src\SupplyGuard.Api\SupplyGuard.Api.csproj" -c Release -o "$repo\.artifacts\api"
dotnet publish "$repo\src\SupplyGuard.Functions\SupplyGuard.Functions.csproj" -c Release -o "$repo\.artifacts\functions"
foreach ($name in @('api', 'functions')) {
    $zip = "$repo\.artifacts\$name.zip"
    if (Test-Path $zip) { Remove-Item -LiteralPath $zip }
    [IO.Compression.ZipFile]::CreateFromDirectory("$repo\.artifacts\$name", $zip)
}
```

Package the **contents** of each publish directory at the ZIP root; replace the two named ZIP files rather than nesting the publish directories. Then use the same successful publishing commands:

```powershell
az webapp deploy --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -g rg-supplyguard-dev-def4 -n app-supplyguard-dev-def4 --src-path "$repo\.artifacts\api.zip" --type zip --async true --track-status false --enable-kudu-warmup false
az functionapp deployment source config-zip --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -g rg-supplyguard-dev-def4 -n func-supplyguard-dev-def4 --src "$repo\.artifacts\functions.zip" --build-remote false --timeout 300
```

An asynchronous upload is not a health check: inspect package completion, liveness, authentication and the real application journey afterwards. Keep `bootstrapSql=false` and `runDeploymentProbe=false` outside a controlled diagnostic/bootstrap window.

## Post-deploy recommendations

1. **Finish the hosted demonstration**: sign in as the authorised user, create a synthetic case, investigate, approve and simulate; then check duplicate execution and source-change invalidation.
2. **Upgrade the supported .NET baseline before end of support** (medium effort; App Service and Functions): .NET 8 support ends in November 2026. Validate the later isolated Functions runtime before production.
3. **Complete clinical and security assurance** (high effort): obtain genuine practitioner feedback and resolve legal classification, clinical acceptance and operating responsibilities. Synthetic capstone evidence is not certification.
4. **Resolve operational limits**: rotate the three-month Entra credential before expiry, review Defender costs, separate schema migrations from the runtime identity, and choose production deletion/recovery controls. The vault currently has seven-day soft delete but no enabled purge protection; there is no multi-region failover.

Optional follow-on assessments: `azure-compliance` for a deployed compliance scan, `azure-resource-visualizer` for a resource-level diagram, and `azure-upgrade` for runtime planning. These have not been run as production assurance. The current diagram and threat model do not replace those checks.

## Cleanup commands — operator-only, not executed

Deleting the resource group destroys the application's data and resources. Check the subscription and resource group before running anything. Stopping only the web app does not stop its App Service plan charges.

```powershell
az group delete --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -n rg-supplyguard-dev-def4 --yes --no-wait
```

Review matching groups first; the second command removes **every group** tagged to this onboarding session:

```powershell
az group list --subscription 837e8181-490b-4b26-88de-1e3a895924e0 --tag app-onboard-session-id=def425ab-4ce0-4230-8d4f-4ce6801b751d --query "[].name" -o tsv
az group list --subscription 837e8181-490b-4b26-88de-1e3a895924e0 --tag app-onboard-session-id=def425ab-4ce0-4230-8d4f-4ce6801b751d --query "[].name" -o tsv | ForEach-Object { az group delete --subscription 837e8181-490b-4b26-88de-1e3a895924e0 -n $_ --yes --no-wait }
```

No orphan resource groups were retained. Entra application registrations and their credentials are directory objects outside the resource group; resource-group deletion does not remove them. Review those separately rather than deleting unrelated tenant objects.

## Official references

- [Deploy ZIP packages to App Service](https://learn.microsoft.com/en-us/azure/app-service/deploy-zip)
- [Durable Functions](https://learn.microsoft.com/en-us/azure/azure-functions/durable/durable-functions-overview)
- [Reasoning-model request parameters](https://learn.microsoft.com/en-us/azure/foundry/openai/how-to/reasoning)
- [CREATE USER and external identities](https://learn.microsoft.com/en-us/sql/t-sql/statements/create-user-transact-sql)
- [Key Vault soft delete and purge protection](https://learn.microsoft.com/en-us/azure/key-vault/general/soft-delete-overview)
