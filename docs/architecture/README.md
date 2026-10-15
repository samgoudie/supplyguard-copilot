# Architecture assets

- `supplyguard-architecture.png`: presentation-friendly raster drawing.
- `supplyguard-architecture.svg`: scalable drawing with embedded official Azure icons.
- `supplyguard-architecture.excalidraw`: editable semantic layout and flows; icons remain in SVG/PNG.

The status label is authoritative: the reference design is not a claim that resources have been deployed or verified. Five specialists are logical capabilities inside the workflow application. Supporting Durable storage, hosting and controls are explicitly shown.

The resource-group boundary is logical; the diagram does not imply that PaaS compute is deployed inside the virtual network or that EU Data Zone model processing stays in Sweden. No multi-region or zone redundancy is claimed.

Regenerate the SVG/editable layout using `scripts\Render-Architecture.ps1 -IconDirectory <extracted-official-icon-directory>`. Use a browser or an SVG-aware presentation editor for PNG export. Preserve the editable source.

Azure icons are used under Microsoft's architecture/training/documentation permission. They are not the SupplyGuard product logo. [Official icon pack and terms](https://learn.microsoft.com/en-us/azure/architecture/icons/).
