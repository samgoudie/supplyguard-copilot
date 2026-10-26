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

The [use-case and regulatory assessment](regulatory-boundaries.md#us-fabric-trial-assessment---26-october-2026) found no explicit US-hosting prohibition in the original brief. However, the owner confirmed that the named regulatory frameworks are [mandatory acceptance requirements](regulatory-boundaries.md#mandatory-acceptance-requirements---26-october-2026). The US trial is **not cleared** against them; a synthetic-only label is not a waiver. The subsequent paid-capacity decision below chooses Sweden Central in the existing demo tenant, without treating geography alone as compliance. Capacity permissions and the regulatory gates remain unresolved; local notebook preparation need not move operational data.

### Approved paid-capacity scope - 26 October 2026

The owner explicitly approved **F2 pay-as-you-go in Sweden Central**, in the existing SupplyGuard subscription and demo tenant, with **autoscale billing off** and a **pause after initial validation**. The estimate presented was GBP 0.2868 per active hour / GBP 209.36 per continuous 730-hour month, excluding storage, networking and VAT. This supersedes the earlier absence of a capacity cost decision; it does not approve a larger SKU, extra paid services or use of US trial capacity.

Device-code authentication restored Azure CLI access to the documented tenant-native account. Initial read-only checks, before Fabric user enrolment, confirmed:

- The account still receives `UserNotLicensed` from the Fabric capacities API; its Graph assigned-licence query is empty.
- The tenant's subscribed-SKU query returns only Entra ID P2, not a Fabric/Power BI SKU. This is not proof that free Fabric enrolment is unavailable.
- `Microsoft.Fabric` is `NotRegistered`. Its capacity metadata lists Sweden Central, but that does not establish available regional quota.
- No capacity was provisioned or resource-provider registration changed during these checks.

Microsoft documents that a Free (Fabric) user licence is automatically assigned on first Fabric portal sign-in when Fabric is enabled in the tenant. The next user action is to sign in to the Fabric portal with the demo-tenant account and complete any free enrolment; do not start a capacity trial or buy Pro/PPU to resolve this Lakehouse prerequisite. If tenant settings block enrolment, resolve that specific restriction before creating billable capacity. Fabric Free plus F capacity supports Lakehouses and notebooks; collaborative Power BI authoring has separate licensing requirements.

The owner subsequently completed Fabric portal enrolment. Fresh Fabric API checks now succeed: no accessible capacities, and only the personal My workspace. The provider's Sweden Central usage API reports `CapacityQuota`, limit 512 CU, current usage 0 CU. This is positive regional quota evidence, not a promise of deployment success. No capacity or trial was activated.

Workspace-creation permissions, tenant settings/home region and the private storage authentication/network path still require verification. The documented way to obtain the tenant home region is Help > About Microsoft Fabric > Your data is stored in; it has not yet been supplied. Existing Azure private endpoints do not prove Fabric connectivity. No new infrastructure validation has passed, and no capacity purchase has occurred.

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

Power BI plus an explicitly created semantic model can provide richer analysis and evaluation dashboards. Neither Power BI nor a Fabric data agent is required simply to store synthetic data. The owner now intends to integrate Fabric data agents into the app, as described below; they are not the existing five logical specialist roles.

### Data agent integration direction - 26 October 2026

Treat a Fabric data agent as a read-only analytical specialist over curated, permission-controlled data. It can help staff investigate demand, deliveries and supplier performance, but it must not replace statistical forecasting, deterministic compatibility/allocation checks or the SQL proposal/approval ledger. Start with one bounded agent; add others only for distinct datasets or permission boundaries.

The proposed external-app route is a published data agent exposed through its Model Context Protocol (MCP) endpoint, called by the SupplyGuard backend using a supported MCP client. This is a protocol connection with initialization and tool discovery, not an arbitrary REST chat request. Keep authentication tokens out of the frontend. Select and validate delegated-user access for staff queries; a shared elevated identity must not bypass underlying data permissions. Surface freshness, source context and failures, and capture reproducible evidence before using an answer in a case.

The owner approved local UI/backend implementation before Fabric provisioning. The local Ask SupplyGuard panel now has clickable prompts, selected-medicine context, follow-ups, cancellation and source details. Development + Replay uses bounded, rule-based queries over the actual synthetic dashboard dataset; it is labelled and does not call Fabric or a model. Hosted Live returns an explicit not-connected state. The MCP transport, published agent, downstream delegated-token acquisition/consent and live-data queries are not implemented or deployed by this local phase.

Paid F2 meets the documented entry-capacity prerequisite; this does not establish throughput, latency or production suitability. The agent and its data sources should use the same capacity region. Validate data-agent availability, tenant Copilot/AI settings and the complete app-to-agent and agent-to-data network paths independently of the existing app's storage endpoints.

Fabric selects its own data-agent model; the application's existing EU Data Zone inference deployment does not constrain that model or its processing. In the EU data boundary, the documented out-of-geography processing/storage switches are not required solely to enable this feature. Do not enable them as a shortcut. Responses consumed by an external MCP client are also subject to that client's processing/storage boundaries. Map both sides to the mandatory regulatory requirements before real-data use.

Do not implement the old external Python Assistants client. Microsoft directs external integrations to MCP. The legacy Foundry Fabric data-agent tool is scheduled for deprecation on 6 November 2026; if a Foundry Agent Service route is later chosen, assess its Fabric IQ replacement instead. No new Foundry agent, integration, broader tenant setting or extra paid service is authorised by this design note.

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
- [Find the Fabric tenant home region](https://learn.microsoft.com/en-us/fabric/admin/find-fabric-home-region)
- [Data agent MCP endpoint and authentication](https://learn.microsoft.com/en-us/fabric/data-science/data-agent-mcp-server)
- [Data agent tenant settings and processing boundaries](https://learn.microsoft.com/en-us/fabric/data-science/data-agent-tenant-settings)
- [Legacy Foundry Fabric tool deprecation and replacement](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/tools/fabric)
- [Fabric pricing](https://azure.microsoft.com/en-gb/pricing/details/microsoft-fabric/) and [Azure Retail Prices API](https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices)
- [Capacity pause/resume and outstanding usage](https://learn.microsoft.com/en-us/fabric/enterprise/pause-resume)
- [Original ADLS-first trade-off](decisions.md#adls-first-fabric-optional)
