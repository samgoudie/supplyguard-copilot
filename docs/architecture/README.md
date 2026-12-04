# Architecture assets

## Current reference diagrams

- `supplyguard-overview.svg` (and full-screen zoom viewer `supplyguard-overview.html`):
  current Azure and Microsoft Fabric reference architecture (embedded in the root
  [README](../../README.md)), with official Microsoft Azure, Microsoft Foundry,
  Microsoft Fabric, and Microsoft Entra icons plus Microsoft Fabric IQ and
  Microsoft Web IQ.
- `bounded-autonomy-flow.svg`: five-stage bounded-autonomy decision contract
  and fail-closed guarantees (embedded in
  [Bounded autonomy for medicine-shortage decisions](../bounded-autonomy.md)),
  with official Microsoft Azure and Microsoft Entra icons.

## Historical October 2026 baseline diagrams

> **Historical baseline note:** The older static diagrams below capture the
> October 2026 six-medicine Azure foundation and proposed Microsoft Fabric
> extension, preserved for traceability. For the current architecture,
> bounded-autonomy control flow and 50-medicine Fabric integration, see
> `supplyguard-overview.svg`, `bounded-autonomy-flow.svg`, the
> [README](../../README.md),
> [Bounded autonomy for medicine-shortage decisions](../bounded-autonomy.md) and
> [Fabric scope and trade-offs](../fabric-extension.md).

### Fabric target-state option (historical)

- `supplyguard-fabric-target.svg`: presentation-style four-lane diagram with embedded Azure icons, matching the supplied visual reference.
- `supplyguard-fabric-target.excalidraw`: editable layout alongside the scalable source.
- `supplyguard-fabric-target.png`: presentation export when rendered locally.

Blue is deployed capability; dashed green is proposed Fabric work, not provisioned infrastructure. The dashboard's historical synthetic points are currently generated in code, distinct from ADLS case-source releases. See [Fabric scope and trade-offs](../fabric-extension.md).

Regenerate with `scripts\Render-FabricArchitecture.ps1 -IconDirectory <extracted-official-icon-directory>`. Diagram creation does not resume weekend-stopped services.

## Original deployed-foundation diagram

- `supplyguard-architecture.png`: presentation-friendly raster drawing.
- `supplyguard-architecture.svg`: scalable drawing with embedded official Azure icons.
- `supplyguard-architecture.excalidraw`: editable semantic layout and flows; icons remain in SVG/PNG.

This original diagram retains historical status text from before hosted user-journey verification. The hosted synthetic journey was subsequently exercised, including human approval and simulated execution; see the dated [deployment record](../azure-deployment.md) for current state, including weekend shutdown. Five specialists are logical capabilities inside the workflow application, not five Foundry hosted agents. Supporting Durable storage, hosting, Key Vault, nine private endpoints and seven DNS zones are explicitly called out.

The arrows match the implementation: App Service accesses SQL, source releases and evidence. Durable Functions calls the model and sends authenticated callbacks to the API; it does not access SQL/lake/evidence directly.

The resource-group boundary is logical; the diagram does not imply that PaaS compute is deployed inside the virtual network or that EU Data Zone model processing stays in Sweden. No multi-region or zone redundancy is claimed.

Regenerate the SVG/editable layout using `scripts\Render-Architecture.ps1 -IconDirectory <extracted-official-icon-directory>`. Use a browser or an SVG-aware presentation editor for PNG export. Preserve the editable source.

Azure icons are used under Microsoft's architecture/training/documentation permission. They are not the SupplyGuard product logo. [Official icon pack and terms](https://learn.microsoft.com/en-us/azure/architecture/icons/).
