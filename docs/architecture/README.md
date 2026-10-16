# Architecture assets

- `supplyguard-architecture.png`: presentation-friendly raster drawing.
- `supplyguard-architecture.svg`: scalable drawing with embedded official Azure icons.
- `supplyguard-architecture.excalidraw`: editable semantic layout and flows; icons remain in SVG/PNG.

The status label is authoritative: infrastructure has been deployed, but hosted user-journey verification remains pending. Five specialists are logical capabilities inside the workflow application, not five Foundry hosted agents. Supporting Durable storage, hosting, Key Vault, nine private endpoints and seven DNS zones are explicitly called out.

The arrows match the implementation: App Service accesses SQL, source releases and evidence. Durable Functions calls the model and sends authenticated callbacks to the API; it does not access SQL/lake/evidence directly.

The resource-group boundary is logical; the diagram does not imply that PaaS compute is deployed inside the virtual network or that EU Data Zone model processing stays in Sweden. No multi-region or zone redundancy is claimed.

Regenerate the SVG/editable layout using `scripts\Render-Architecture.ps1 -IconDirectory <extracted-official-icon-directory>`. Use a browser or an SVG-aware presentation editor for PNG export. Preserve the editable source.

Azure icons are used under Microsoft's architecture/training/documentation permission. They are not the SupplyGuard product logo. [Official icon pack and terms](https://learn.microsoft.com/en-us/azure/architecture/icons/).
