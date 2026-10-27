import assert from 'node:assert/strict';
import test from 'node:test';
import { buildOperationalSummary } from '../src/operational-summary.ts';
import { readWorkspaceLocation, workspacePageHref } from '../src/workspace-navigation.ts';
import type { MedicineAvailability, SupplyCase } from '../src/contracts.ts';

const now = Date.parse('2026-10-27T16:00:00Z');
function medicine(id: string, stock = 100, shortfall = 0): MedicineAvailability {
  return {
    id, product: { code: id, name: id, strength: 'test units', formulation: 'test', route: 'test' },
    stock: { onHand: stock, dailyDemand: 10, daysCover: stock / 10, observedAt: new Date(now).toISOString() },
    outlook: { asOf: new Date(now).toISOString(), method: 'test fixture', history: [], backtests: [], weeklyTrend: 0, limitations: 'test',
      forecast: Array.from({ length: 26 }, (_, index) => ({ week: index + 1, weekEnding: new Date(now + (index + 1) * 604800000).toISOString(),
        demand: 70, demandLow: 60, demandHigh: 80, plannedReceipts: 70,
        netStock: shortfall && index + 1 >= shortfall ? -10 : stock, stockLow: 0, stockHigh: 100 })),
    },
  };
}
function caseItem(id: string, product: MedicineAvailability['product']): SupplyCase {
  return { id, title: id, product, scenario: 'test', status: 'awaitingApproval', version: 1,
    createdAt: new Date(now).toISOString(), updatedAt: new Date(now).toISOString(),
    stock: { onHand: 100, dailyDemand: 10, daysCover: 10, observedAt: new Date(now).toISOString() },
    specialists: [], forecast: null, criticality: null, candidates: [], allocation: [], communication: null,
    proposal: { version: 1, hash: 'test', expiresAt: new Date(now + 3600000).toISOString(), summary: 'test' },
    approval: { status: 'pending', by: '', at: '', note: '' }, receipt: null, evidence: [], activity: [],
    metrics: { inputTokens: 0, outputTokens: 0, durationMs: 0, modelCalls: 0, toolCalls: 0 }, error: null };
}

test('urgent stock outranks amber shortfall for the same medicine without double-counting', () => {
  const a = medicine('A', 0, 1), b = medicine('B', 100, 8), c = medicine('C');
  const summary = buildOperationalSummary({ medicines: [a, b, c], cases: [] }, now);
  assert.equal(summary.criticalCount, 1);
  assert.equal(summary.warningCount, 1);
  assert.equal(summary.shortageRisks.length, 2);
  assert.equal(summary.alerts[0].issues.length, 2);
  assert.equal(summary.alerts[0].primary.id, 'stock-A');
});
test('critical case takes priority and pending review excludes expired proposals and completed receipts', () => {
  const a = medicine('A');
  const critical = { ...caseItem('critical', a.product), criticality: { score: 100, level: 'critical', factors: ['test'] } };
  const expired = { ...caseItem('expired', a.product), status: 'expired', proposal: { ...critical.proposal!, expiresAt: new Date(now - 1).toISOString() } };
  const completed = { ...caseItem('complete', a.product), status: 'simulated', receipt: { id: 'receipt', at: new Date(now).toISOString(), simulated: true } };
  const summary = buildOperationalSummary({ medicines: [a], cases: [critical, expired, completed] }, now);
  assert.equal(summary.criticalCount, 1);
  assert.equal(summary.warningCount, 0);
  assert.equal(summary.attentionCases.length, 2);
  assert.equal(summary.pendingCases.length, 1);
  assert.ok(summary.alerts[0].issues.some(issue => issue.caseId === 'expired'));
});
test('missing forecast or empty workspace never represents complete coverage', () => {
  const a = medicine('A');
  a.outlook.forecast = [];
  assert.equal(buildOperationalSummary({ medicines: [a], cases: [] }, now).hasCompleteForecasts, false);
  assert.equal(buildOperationalSummary({ medicines: [a], cases: [] }, now).warningCount, 1);
  assert.equal(buildOperationalSummary({ medicines: [], cases: [] }, now).hasCompleteForecasts, false);
  const partial = medicine('partial');
  partial.outlook.forecast = partial.outlook.forecast.slice(0, 1);
  assert.equal(buildOperationalSummary({ medicines: [partial], cases: [] }, now).hasCompleteForecasts, false);
  const duplicate = medicine('duplicate');
  duplicate.outlook.forecast[25].week = 1;
  assert.equal(buildOperationalSummary({ medicines: [duplicate], cases: [] }, now).hasCompleteForecasts, false);
});
test('all four page routes retain medicine/case context and unknown paths are not silently redirected', () => {
  for (const page of ['overview', 'outlook', 'cases', 'simulations'] as const) {
    const url = new URL(workspacePageHref(page, 'MED-A', 'case-id'), 'https://example.test');
    assert.deepEqual(readWorkspaceLocation(url), { page, medicineId: 'MED-A', caseId: 'case-id' });
  }
  assert.equal(readWorkspaceLocation(new URL('https://example.test/missing')).page, 'not-found');
});
