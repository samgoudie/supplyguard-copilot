# Fabric option for synthetic data

## Decision for Monday, 19 October 2026

On 16 October the project owner chose to adopt Fabric when work resumes on Monday. Start with a Lakehouse and a repeatable synthetic-data generation/forecast notebook; assess available tenant capacity, licensing, workspace region, permissions and private connectivity before provisioning. Keep SQL as the operational approval ledger. This is approval of the direction, not confirmation that Fabric is already deployed or approval of an unspecified capacity purchase. Preserve weekend mode until resume is requested.

## Was Fabric in the plan?

Yes, as an optional extension: [the original decision](decisions.md#adls-first-fabric-optional) chose Azure Data Lake Storage (ADLS) Gen2 first to minimise demonstrator cost and integration work. No Fabric workspace, Lakehouse, capacity or Fabric data agent has been provisioned by this project. Tenant-wide Fabric availability has not been assessed.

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

The new diagram uses solid blue for deployed capabilities and dashed green for proposed additions. It does not claim the Azure PaaS services live inside a virtual network, that EU Data Zone inference stays in Sweden, or that an undeployed Fabric workload is part of the operational system. Resources remain in weekend mode; this design work changes no cloud resources.

## Official references

- [Fabric Lakehouse overview and read-only SQL analytics endpoint](https://learn.microsoft.com/en-us/fabric/data-engineering/lakehouse-overview)
- [OneLake shortcuts, file/table formats and connection identities](https://learn.microsoft.com/en-us/fabric/onelake/onelake-shortcuts)
- [Fabric security overview](https://learn.microsoft.com/en-us/fabric/security/security-overview)
- [Original ADLS-first trade-off](decisions.md#adls-first-fabric-optional)
