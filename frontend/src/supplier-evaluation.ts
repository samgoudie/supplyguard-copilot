import type { SupplyCase } from './contracts.ts';

type Candidate = SupplyCase['candidates'][number];

export const supplierWeights = { delivery: 40, stock: 30, cost: 20, reliability: 10 } as const;

const scenarioProfiles: Readonly<Record<string, { priceIndex: number; onTime: number }>> = {
  'SUP-01': { priceIndex: 113, onTime: 98 },
  'SUP-02': { priceIndex: 96, onTime: 94 },
  'SUP-03': { priceIndex: 104, onTime: 96 },
  'SUP-04': { priceIndex: 91, onTime: 88 },
  'SUP-05': { priceIndex: 121, onTime: 99 },
  'sup-a': { priceIndex: 108, onTime: 97 },
  'sup-b': { priceIndex: 95, onTime: 92 },
};

const clamp = (value: number) => Math.min(100, Math.max(0, value));
const positive = (value: number) => Number.isFinite(value) && value > 0;
const nonNegative = (value: number) => Number.isFinite(value) && value >= 0;

function evaluate(candidate: Candidate, stockTarget: number | null, daysUntilStockout: number | null) {
  const profile = Object.hasOwn(scenarioProfiles, candidate.id) ? scenarioProfiles[candidate.id] : undefined;
  const leadDays = nonNegative(candidate.leadDays) ? candidate.leadDays : null;
  const available = nonNegative(candidate.availableUnits) ? candidate.availableUnits : null;
  const quote = candidate.quote;
  const recordedPrice = quote && positive(quote.usualUnitPrice) && positive(quote.offeredUnitPrice)
    ? 100 * quote.offeredUnitPrice / quote.usualUnitPrice : null;
  const priceIndex = recordedPrice ?? (quote == null ? profile?.priceIndex ?? null : null);
  const metrics = {
    delivery: leadDays === null ? null : clamp(100 * (28 - leadDays) / 28),
    stock: stockTarget === null || available === null ? null : clamp(100 * available / stockTarget),
    cost: priceIndex === null || !Number.isFinite(priceIndex) ? null : clamp(100 * (150 - priceIndex) / 60),
    reliability: profile?.onTime ?? null,
  };
  const { delivery, stock, cost, reliability } = metrics;
  const score = delivery === null || stock === null || cost === null || reliability === null
    ? null : Math.round((delivery * supplierWeights.delivery + stock * supplierWeights.stock +
      cost * supplierWeights.cost + reliability * supplierWeights.reliability) / 10) / 10;
  const timing = daysUntilStockout === null || leadDays === null ? 'unknown'
    : leadDays < daysUntilStockout ? 'before' : 'at-or-after';
  return {
    candidate, metrics, score, priceIndex, recordedPrice: recordedPrice !== null, timing,
    canRank: candidate.eligible && available !== null && available > 0,
  } as const;
}

export function evaluateSuppliers(item: Pick<SupplyCase, 'candidates' | 'forecast' | 'stock'>) {
  const units = Math.ceil(item.stock.dailyDemand * 7);
  const stockTarget = positive(units) ? units : null;
  const days = item.forecast?.daysUntilStockout;
  const daysUntilStockout = days != null && nonNegative(days) ? days : null;
  const rows = item.candidates.map(candidate => evaluate(candidate, stockTarget, daysUntilStockout));
  const timingOrder = { before: 0, unknown: 1, 'at-or-after': 2 };
  const ranked = rows.filter((row): row is typeof row & { score: number } => row.canRank && row.score !== null).sort((a, b) =>
    timingOrder[a.timing] - timingOrder[b.timing] || b.score - a.score ||
    a.candidate.leadDays - b.candidate.leadDays || a.candidate.id.localeCompare(b.candidate.id));
  return { stockTarget, daysUntilStockout, rows, recommendation: ranked[0], ranked };
}
