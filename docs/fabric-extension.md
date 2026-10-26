# Fabric option for synthetic data

## Decision for Monday, 19 October 2026

On 16 October the project owner chose to adopt Fabric when work resumes on Monday. Start with a Lakehouse and a repeatable synthetic-data generation/forecast notebook; assess available tenant capacity, licensing, workspace region, permissions and private connectivity before provisioning. Keep SQL as the operational approval ledger. This is approval of the direction, not confirmation that Fabric is already deployed or approval of an unspecified capacity purchase. Preserve weekend mode until resume is requested.

## Preflight - 26 October 2026

Azure resume and authenticated saved-case verification are complete. Fabric remains unprovisioned.

- **Demo tenant:** the documented application account's Fabric capacities/workspaces requests return `UserNotLicensed`; its assigned-licence query is empty. No `Microsoft.Fabric/capacities` resource exists in the SupplyGuard subscription.
- **External Microsoft account:** Fabric API access succeeds. The capacity API returns active trial capacities (including an F64-class `FTL64` trial) and a Premium Per User pool, all in **West Central US**. It returns capacities accessible as administrator or contributor, not proof of ownership or remaining trial days. No SupplyGuard workspace was found among the accessible workspaces. Premium Per User alone does not provide Lakehouse/Spark capacity.
- **Region and tenancy:** using those trials would put analytical data outside the current Sweden/EU design and in a different tenant from the application. Obtain an explicit region/tenant decision before creating a workspace; do not assume a later cross-region workspace move is supported.
- **Private connectivity:** the existing ADLS account still has public network access disabled, shared keys disabled, and approved Blob/DFS private endpoints for the Azure application. These do not establish a Fabric network path. Spark needs its own approved managed private endpoints for the subresources it uses, supported Data Engineering regions and explicit data-plane permissions. Managed private endpoints support trial capacities, but inbound Fabric Private Link is a separate feature and is not supported on trials. OneLake ADLS shortcuts cannot use those managed private endpoints. Workspace identity does not support cross-tenant scenarios, so it is not an assumed solution for the external-account deployment.
- **Unverified gates:** workspace-creation permissions/tenant settings, chosen trial owner and expiry, approved geography, notebook-to-storage authentication and an actual private read/write probe. No trial was activated, capacity purchased/resumed, workspace created, permission added or storage firewall relaxed.

The lowest-change trial demonstration would generate synthetic history directly in OneLake without accessing the application's ADLS or SQL. This still requires approval of the US/cross-tenant placement and a specific eligible capacity. It would not prove the planned private forecast-publication integration. Keep SQL and the current application unchanged.

The [use-case and regulatory assessment](regulatory-boundaries.md#us-fabric-trial-assessment---26-october-2026) found no explicit US-hosting prohibition in the original brief. However, the owner confirmed that the named regulatory frameworks are [mandatory acceptance requirements](regulatory-boundaries.md#mandatory-acceptance-requirements---26-october-2026). The US trial is **not cleared** against them; a synthetic-only label is not a waiver. Prefer EU/EEA capacity aligned with the existing design, without treating geography alone as compliance. Capacity permissions/costs and the regulatory gates remain unresolved; local notebook preparation need not move operational data.

### Indicative incremental costs

Public Azure Retail Prices API rates retrieved on 26 October 2026 for Sweden Central in GBP: compute pool capacity usage **GBP 0.1434 per capacity-unit hour** and OneLake hot storage **GBP 0.0174/GB-month**.

| Option | Compute per active hour | Eight active hours | Continuous 730-hour month |
|---|---:|---:|---:|
| Eligible existing trial | GBP 0 during the remaining trial | GBP 0 | Subject to trial expiry |
| New F2 (2 capacity units) | GBP 0.2868 | GBP 2.29 | GBP 209.36 |
| New F4 (4 capacity units) | GBP 0.5736 | GBP 4.59 | GBP 418.73 |

These are estimates, not negotiated subscription prices, and exclude VAT, paid storage, networking and any overage/optional autoscale charges. A qualifying trial includes up to 1 TB of OneLake storage; its remaining duration has not been verified. Paid storage can continue when compute is paused. Pausing can settle outstanding smoothed usage/overages, so eight active hours is an illustrative compute calculation, not a spending cap. Do not purchase a capacity, enable autoscale billing or convert a trial without an explicit cost decision.

## Was Fabric in the plan?

Yes, as an optional extension: [the original decision](decisions.md#adls-first-fabric-optional) chose Azure Data Lake Storage (ADLS) Gen2 first to minimise demonstrator cost and integration work. No Fabric workspace, Lakehouse, capacity or Fabric data agent has been provisioned by this project. The account-scoped availability checks above are not a tenant-wide inventory or approval to use another owner's capacity.

The existing ADLS account stores versioned synthetic **case-source releases**. The dashboard's 26 historical weekly observations and future scenarios are generated in application code; they are **not currently persisted historical datasets**. That distinction matters in both the diagram and assessment presentation.

## Recommended Fabric design

Use **a Fabric Lakehouse backed by OneLake** for analytical synthetic history. Generate repeatable, seeded demand, stock movements, purchase orders, deliveries and supplier records in a notebook, then persist them as versioned Delta tables. Keep synthetic scenario labels separate from training features to prevent leakage.

Use a simple raw / validated / curated pattern: raw generated files, validated typed tables, then curated weekly features and forecast outputs. A scheduled pipeline can validate and refresh data, run rolling-origin demand and shortage-warning evaluation, and publish a versioned forecast release for the application to consume. Persist model version, input dataset version, forecast origin, horizon and error metrics.

Keep Azure SQL for transactional cases, proposal versions, approvals and simulated receipts. Do not replace that approval ledger with a Lakehouse SQL analytics endpoint: that endpoint is read-only over Delta tables. Fabric is an analytical extension, not a reason to rewrite the working staff application.

Power BI plus an explicitly created semantic model can provide richer analysis and evaluation dashboards. Neither Power BI nor a Fabric data agent is required simply to store synthetic data. A Fabric data agent would be a separate conversational analytics extension; it is not one of the existing five logical specialist roles.

## Options and trade-offs

| Option | Benefit | Trade-off |
|---|---|---|
| Keep ADLS only | Least change and lowest additional platform overhead | Persist dashboard history and build analytics/evaluation tooling ourselves |
| Lakehouse owns analytical history | Clear Fabric demonstration, notebooks, Delta tables and integrated reporting | Capacity/licensing, access design and a new forecast publication integration |
| ADLS landing + OneLake shortcut | Reuse existing source files without an ingestion copy | Does not convert JSON into Delta; private storage connectivity and connection identity need specific validation |

For the capstone, a small Lakehouse and one notebook/pipeline are a useful, bounded next phase **if Fabric capability is part of the scoring story and suitable capacity is available**. A Warehouse, SQL mirroring, ontology layer and conversational data agent would add scope without being necessary for this use case.

Do not assume a shortcut bypasses the existing storage firewall or uses the current Azure private endpoints. Assess Fabric's supported connection/authentication and private networking path for each workload, tenant and region before implementation. Keep the existing storage public-network restrictions intact.

## Presentation boundary

The new diagram uses solid blue for deployed capabilities and dashed green for proposed additions. It does not claim the Azure PaaS services live inside a virtual network, that EU Data Zone inference stays in Sweden, or that an undeployed Fabric workload is part of the operational system. Azure resources resumed on 26 October; Fabric remains proposed and unprovisioned.

## Official references

- [Fabric Lakehouse overview and read-only SQL analytics endpoint](https://learn.microsoft.com/en-us/fabric/data-engineering/lakehouse-overview)
- [OneLake shortcuts, file/table formats and connection identities](https://learn.microsoft.com/en-us/fabric/onelake/onelake-shortcuts)
- [Fabric security overview](https://learn.microsoft.com/en-us/fabric/security/security-overview)
- [Accessible capacities API](https://learn.microsoft.com/en-us/rest/api/fabric/core/capacities/list-capacities)
- [Fabric licensing and capacity](https://learn.microsoft.com/en-us/fabric/enterprise/licenses)
- [Trial capacity and expiry](https://learn.microsoft.com/en-us/fabric/fundamentals/fabric-trial)
- [Managed private endpoints and shortcut limitations](https://learn.microsoft.com/en-us/fabric/security/security-managed-private-endpoints-overview)
- [Workspace identity limitations](https://learn.microsoft.com/en-us/fabric/security/workspace-identity#considerations-and-limitations)
- [Fabric pricing](https://azure.microsoft.com/en-gb/pricing/details/microsoft-fabric/) and [Azure Retail Prices API](https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices)
- [Capacity pause/resume and outstanding usage](https://learn.microsoft.com/en-us/fabric/enterprise/pause-resume)
- [Original ADLS-first trade-off](decisions.md#adls-first-fabric-optional)
