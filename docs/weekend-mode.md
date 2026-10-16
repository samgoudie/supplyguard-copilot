# Weekend cost control - 16 to 19 October 2026

Scope: SupplyGuard only, subscription `837e8181-490b-4b26-88de-1e3a895924e0`, resource group `rg-supplyguard-dev-def4`, Sweden Central.

## Reversible changes

Stop `app-supplyguard-dev-def4` and `func-supplyguard-dev-def4`. Temporarily scale the `SupplyGuard` database on `sql-supplyguard-dev-def4` from Standard S0 (10 DTUs, 250 GB maximum) to Basic (5 DTUs, 2 GB maximum). Recent six-hour maximum used storage was 23,134,208 bytes, well below 2 GB. Reducing the maximum does not delete records. Geo-redundant backups, identities, access controls and private networking are unchanged.

The application will be unavailable while stopped. This is a manual weekend mode, not an automatic Monday wake-up.

## Charges that continue

The B1 App Service plan is billed even when its app is stopped. It is retained because moving below Basic would jeopardise virtual-network integration. Nine private endpoints, seven private DNS zones, storage, backups and any subscription-level security charges also remain. SQL Basic still has a charge; this is a reduction, not a complete shutdown.

The Function app already uses Flex Consumption with no always-ready configuration observed. Both inference deployments are DataZoneStandard, not provisioned throughput. Stopping the callers prevents application-driven activity but does not remove these resources. No security service is disabled and no data or networking resources are deleted for marginal weekend savings.

## Resume on Monday

Run PowerShell 7:

```powershell
& 'C:\Users\sagoudie\.copilot\chats\2026-10-15\verbose-disco-0e8c2c33\supplyguard-copilot\scripts\Resume-AfterWeekend.ps1'
```

The script uses the original isolated Azure CLI profile and exact subscription, restores SQL S0 and its original 250 GB maximum, verifies Online status, starts the workflow then web app, checks liveness and confirms anonymous workspace access is still denied. If the CLI session has expired, sign back into the original directory/profile and rerun. Finally sign into the public application and inspect saved cases; liveness alone does not verify authenticated dependencies or model execution.

## References

- [SQL DTU tier limits](https://learn.microsoft.com/azure/azure-sql/database/resource-limits-dtu-single-databases?view=azuresql)
- [Scale an Azure SQL database](https://learn.microsoft.com/azure/azure-sql/database/single-database-scale?view=azuresql)
- [App Service plan charging](https://learn.microsoft.com/azure/app-service/overview-hosting-plans)

## Execution record

Applied on 16 October 2026 at 15:55 BST. Azure confirmed both application resources are `Stopped`, and SQL is `Online`, service objective `Basic`, capacity 5, maximum size 2,147,483,648 bytes, backup redundancy `Geo`.

The resume script passes PowerShell syntax parsing. It has deliberately not been executed, because doing so would undo weekend mode. Restoring S0 is a service-tier change, not restoration from a backup; the existing database is retained throughout.
