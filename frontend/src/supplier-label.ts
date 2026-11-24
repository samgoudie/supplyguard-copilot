const demoSupplierNames = new Map([
  ['01', 'Fjordhaven Medical'],
  ['02', 'Nordmere Pharma'],
  ['03', 'Auroravale Supply'],
  ['04', 'Lindevik Health'],
  ['05', 'Skarnfell Logistics'],
]);

export function supplierDisplayName(supplier: string): string {
  const number = /^Fictional supplier (\d{2})$/i.exec(supplier)?.[1];
  if (!number) return supplier;
  const name = demoSupplierNames.get(number);
  return name ? `Supplier ${number} (${name})` : supplier;
}
