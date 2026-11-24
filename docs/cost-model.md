# Dated cost model

Reference date: **15 October 2026**. GBP retail list prices, excluding VAT and negotiated discounts. This is not an Azure invoice, guaranteed ceiling or production operating-cost assessment.

**16 October deployment revision:** the deployed design has nine private endpoints and seven private DNS zones. Public access remains disabled for SQL, OpenAI, Key Vault and all three storage accounts. Using the retrieved Global Standard Private Endpoint meter (£0.0075/hour) gives `9 x 730 x £0.0075 = £49.28/month`. Seven Private Zones at £0.3774 each add **£2.64/month**, before queries and private-link traffic. Combined with the original workload assumptions, use **£85-£150/month before VAT and unresolved Defender charges**, not the earlier £35-£90 baseline. Inference remains pay-per-token, not reserved throughput.

These are list-price estimates for running the environment continuously, not measured charges. For only a few demonstration sessions, inference should be small, but hosting, SQL and endpoint hourly charges continue.

## Baseline assumptions

One small synthetic environment, 1-5 concurrent users, 500 investigations/month, 10 GB of source/evidence, modest redacted logs. No provisioned model throughput. Every estimate must be reconciled to actual deployed SKUs.

| Item | Retrieved basis / allowance | Monthly GBP |
|---|---|---:|
| App Service Linux B1 | £0.0136/hour x 730 | 9.93 |
| SQL Standard S0 | £0.3652/day x 30.4375 | 11.11 |
| Functions on-demand | Usage allowance, not fixed quote | 1-5 |
| Three storage accounts | Small data volume and request allowance | 1-3 |
| Monitoring | Bounded ingestion allowance; no free-credit assumption | 0-5 |
| Nine private endpoints | £0.0075/hour x 730 x 9 | 49.28 |
| Seven private DNS zones | £0.3774/month x 7; queries extra | 2.64 |
| Inference | Depends on measured model, token and retry totals | 10-50 |
| **Revised rounded envelope** | **Before unresolved security-plan charges** | **85-150** |

App Service plan charges continue when the web application is stopped. Three storage accounts do not imply three fixed storage subscription fees; data, operations and optional protections are billed.

## Current model illustration

Once deployed, the investigation trace displays a **dated Norwegian-krone estimate**
for complete runs of the `gpt-5.4-mini` deployment. The 19 November 2026
Azure Retail Prices API snapshot for Sweden Central Data Zone returned
NOK 7.6483 per million uncached input tokens and NOK 45.89 per million output
tokens. The estimate uses the recorded input and output counts and assumes
uncached input; cached tokens are not recorded separately. It is not a bill
and excludes tax, Fabric, hosting and other Azure services. Non-USD retail
prices are reference estimates, and pricing, discounts and currency rates
may change. Unknown deployments, incomplete traces and inconsistent token
counts are not priced.

Sweden Central EU Data Zone GPT-5.4 mini retail meters returned **£0.6227 per million uncached input tokens** and **£3.736 per million output tokens**. At 30,000 input + 10,000 output tokens per investigation, that is:

`0.03 x 0.6227 + 0.01 x 3.736 = £0.056041`, about **5.6p** per case and **£28.02** for 500.

This token volume is an assumption across all specialist calls, not a measurement. Count reasoning/output tokens, retries and failed cases. Primary/comparator selection remains subject to actual tests and availability. A deployed model's capacity setting is not provisioned-throughput billing when using pay-per-token DataZoneStandard.

The current adapter uses a 16,000-reported-token guard and a 3,000-completion-token limit per call (including reasoning). The 40,000-token illustration is a sensitivity example for a larger workflow, not the configured case budget. A post-response usage guard cannot undo consumed tokens.

The accepted 16 October primary-model probe reported **4,398 input and 657 output tokens** across four calls: at the retrieved uncached rates, approximately **£0.00519 (0.52p)** for that probe. This is token-based list-price arithmetic, not a reconciled Azure bill or a representative average. Failed earlier probes and retries also consumed tokens. Live billed charges have not been measured.

## Existing Defender settings

Subscription inspection found Standard plans enabled for App Service, SQL, Storage V2, AI, Cloud Posture and Resource Manager, among others, with approximately 28 days remaining on several trials at inspection. No plan was disabled.

Storage on-upload malware scanning and sensitive-data discovery are enabled. The configured scanning cap was 10,000 GB/month/account: that is not a safe application spending cap. Official pricing states malware scanning can bill from day one, despite the broader plan trial.

The retail API exposed generic Defender workload-unit meters without an established resource-to-unit conversion in this investigation. **Do not multiply a generic meter by resource count and present it as a verified quote.** The steady-state incremental Defender charge is unresolved. Existing subscription-wide charges are distinct from incremental application charges.

The earlier £100 planning budget was not a guaranteed all-in envelope. Update this file after deployment using actual protected resources and the subscription's applicable price sheet.

## Unit economics

`variable cost per completed case = inference/tool/compute spend on ALL attempts / successful completed cases`

Report fixed allocated platform/security cost separately using a declared monthly volume. Failed attempts stay in the numerator. Separate synthetic list-price estimates from actual billed cost. Evaluate quality alongside cost; no patient-outcome claim.

Budgets notify; they do not stop resources automatically. Enforce model token/round/time limits in the application, constrain concurrency and review Azure costs after testing.

## Sources

- [Azure Retail Prices API](https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices)
- [App Service billing](https://learn.microsoft.com/en-us/azure/app-service/overview-hosting-plans)
- [Defender pricing and trial footnotes](https://azure.microsoft.com/en-gb/pricing/details/defender-for-cloud/)
- [Cost budgets are alerts](https://learn.microsoft.com/en-us/azure/cost-management-billing/costs/tutorial-acm-create-budgets)
