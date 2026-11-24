import assert from 'node:assert/strict';
import test from 'node:test';
import { buildOperationalSummary, warningWindows, sixMonthWarningWindows } from '../src/operational-summary.ts';
import type { MedicineAvailability, SupplyCase } from '../src/contracts.ts';

const now = Date.parse('2026-10-26T12:00:00Z');
const product = { code: 'MED-1', name: 'Medicine one', strength: '500 mg', formulation: 'capsule', route: 'oral' };
const stock = { onHand: 160, dailyDemand: 40, daysCover: 4, observedAt: new Date(now).toISOString() };

function medicine(id = 'MED-1', shortageWeek: number | null = 7): MedicineAvailability {
  return {
    id,
    product: { ...product, code: id, name: id === 'MED-1' ? 'Medicine one' : 'Medicine two' },
    stock: { ...stock },
    outlook: {
      method: 'Synthetic forecast',
      asOf: new Date(now).toISOString(),
      history: [],
      forecast: Array.from({ length: 26 }, (_, index) => ({
        week: index + 1,
        weekEnding: new Date(now + (index + 1) * 7 * 86400000).toISOString(),
        demand: 100, demandLow: 90, demandHigh: 110, plannedReceipts: 100,
        netStock: shortageWeek !== null && index + 1 >= shortageWeek ? -10 : 100,
        stockLow: 80, stockHigh: 120,
      })),
      backtests: [], weeklyTrend: 0, limitations: 'Synthetic snapshots only.',
    },
  };
}

function supplyCase(overrides: Partial<SupplyCase> = {}): SupplyCase {
  return {
    id: 'case-1', title: 'Supply case', product: { ...product }, scenario: 'normal-shortage',
    status: 'awaitingApproval', version: 3, createdAt: new Date(now).toISOString(),
    updatedAt: new Date(now).toISOString(), stock: { ...stock }, specialists: [], forecast: null,
    criticality: { score: 75, level: 'high', factors: ['Existing operational score.'] },
    candidates: [], allocation: [], communication: null,
    proposal: { version: 3, hash: 'hash', expiresAt: new Date(now + 3600000).toISOString(), summary: 'Review required.' },
    approval: { status: 'pending', by: '', at: '', note: '' },
    receipt: null, evidence: [], activity: [],
    metrics: { inputTokens: 0, outputTokens: 0, durationMs: 0, modelCalls: 0, toolCalls: 0 },
    error: null,
    ...overrides,
  };
}

test('old synthetic case evidence does not require refresh, but reopened cases need reassessment', () => {
  const old = supplyCase({ stock: { ...stock, observedAt: new Date(now - 90 * 86400000).toISOString() } });
  const summary = buildOperationalSummary({ medicines: [], cases: [old] }, now);
  assert.equal(summary.issues.find(issue => issue.id === 'case-case-1'), undefined);
  const reopened = supplyCase({ ...old, approval: { ...old.approval!, requiresReassessment: true } });
  const warning = buildOperationalSummary({ medicines: [], cases: [reopened] }, now)
    .issues.find(issue => issue.id === 'case-case-1');
  assert.match(warning!.detail, /reassessment using its existing evidence/);
});

test('normal portfolio reports one warning per medicine and the earliest shortfall', () => {
  const result = buildOperationalSummary({ medicines: [medicine('MED-2', 8), medicine('MED-1', 7)], cases: [] }, now);
  assert.equal(result.criticalCount, 0);
  assert.equal(result.warningCount, 2);
  assert.equal(result.shortageRisks.length, 2);
  assert.equal(result.earliestShortage?.medicineId, 'MED-1');
  assert.equal(result.earliestShortage?.week, 7);
  assert.equal(result.pendingCases.length, 0);
});

test('prevention distinguishes stock available with a future warning from an existing shortage and unknown coverage', () => {
  const future = medicine('MED-1', 7);
  const empty = medicine('MED-2', 1);
  empty.stock.onHand = 0;
  const unknown = medicine('MED-3', null);
  unknown.outlook.forecast = [];
  const stable = medicine('MED-4', null);
  const result = buildOperationalSummary({ medicines: [future, empty, unknown, stable], cases: [] }, now);
  assert.equal(result.existingShortages, 1);
  assert.equal(result.prospectiveWarnings, 1);
  assert.equal(result.earlyWarnings, 1);
  assert.equal(result.unknownForecasts, 1);
  assert.equal(result.preventionRows.find(r => r.medicineId === future.id)?.stock, 160);
  assert.equal(result.preventionRows.find(r => r.medicineId === stable.id)?.state, 'stable');
  assert.equal(result.preventionRows.find(r => r.medicineId === unknown.id)?.state, 'unknown');
});

test('review deadlines are source-relative and only known receipt/notice evidence is displayed', () => {
  const item = medicine('MED-1', 7);
  const asOf = item.outlook.asOf;
  item.planning = {
    mitigationLeadDays: 28, mitigationLeadTimeBasis: 'Illustrative allowance.',
    signals: [
      { id: 'hidden', kind: 'notice', summary: 'Not known at the origin', knownAt: new Date(now + 86400000).toISOString(),
        effectiveFrom: asOf, effectiveUntil: new Date(now + 90 * 86400000).toISOString(), receiptFactor: 0, demandMultiplier: 1 },
      { id: 'known', kind: 'notice', summary: 'Known manufacturer notice', knownAt: asOf,
        effectiveFrom: asOf, effectiveUntil: new Date(now + 90 * 86400000).toISOString(), receiptFactor: 0, demandMultiplier: 1 },
    ],
    receipts: [
      { id: 'confirmed', expectedAt: new Date(now + 7 * 86400000).toISOString(), units: 70, status: 'confirmed', knownAt: asOf },
      { id: 'assumed', expectedAt: new Date(now + 14 * 86400000).toISOString(), units: 50, status: 'assumed', knownAt: asOf },
      { id: 'unknown', expectedAt: new Date(now + 7 * 86400000).toISOString(), units: 999, status: 'confirmed', knownAt: new Date(now + 86400000).toISOString() },
    ],
  };
  const [row] = buildOperationalSummary({ medicines: [item], cases: [] }, now).preventionRows;
  assert.equal(row.decisionBy, new Date(now + 21 * 86400000).toISOString());
  assert.equal(row.driver, 'Known manufacturer notice');
  assert.equal(row.confirmedReceipts, 70);
  assert.equal(row.assumedReceipts, 50);
  assert.equal(row.decisionUrgent, false);
  const urgent = medicine('MED-2', 2);
  urgent.planning = item.planning;
  assert.equal(buildOperationalSummary({ medicines: [urgent], cases: [] }, now).preventionRows[0].decisionUrgent, true);
});

test('missing forecast evidence never hides a recorded zero-stock shortage', () => {
  const item = medicine();
  item.stock.onHand = 0;
  item.outlook.forecast = [];
  const result = buildOperationalSummary({ medicines: [item], cases: [] }, now);
  assert.equal(result.existingShortages, 1);
  assert.equal(result.unknownForecasts, 1);
  assert.equal(result.preventionRows[0].state, 'shortage');
  assert.equal(result.preventionRows[0].forecastComplete, false);
});

test('eight-week warning threshold is inclusive; week nine remains a later outlook', () => {
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', 8), medicine('MED-2', 9)], cases: [] }, now);
  assert.equal(result.warningCount, 1);
  assert.equal(result.shortageRisks[0].week, 8);
  const later = buildOperationalSummary({ medicines: [medicine('MED-1', 9)], cases: [] }, now);
  assert.equal(later.warningCount, 0);
  assert.equal(later.earliestShortage?.week, 9);
});

test('warning timeline counts only complete future shortfalls in each snapshot-relative window', () => {
  const shortage = medicine('MED-0', 2);
  shortage.stock.onHand = 0;
  const missing = medicine('MED-9', null);
  missing.outlook.forecast = [];
  const result = buildOperationalSummary({ medicines: [
    shortage, medicine('MED-1', 1), medicine('MED-2', 3), medicine('MED-3', 4),
    medicine('MED-4', 5), medicine('MED-5', 6), medicine('MED-6', 8),
    medicine('MED-7', 9), medicine('MED-8', null), missing,
  ], cases: [] }, now);
  assert.deepEqual(warningWindows(result.preventionRows), { near: 2, middle: 2, early: 2 });
  assert.equal(result.prospectiveWarnings, 6);
});

test('six-month timeline counts the first shortfall at each window boundary, excluding incomplete and current shortages', () => {
  const outOfStock = medicine('empty', 1);
  outOfStock.stock.onHand = 0;
  const incomplete = medicine('incomplete', 12);
  incomplete.outlook.forecast.pop();
  const result = buildOperationalSummary({ medicines: [
    outOfStock, incomplete, medicine('stable', null), ...[1, 8, 9, 17, 18, 26].map(week => medicine(`week-${week}`, week)),
  ], cases: [] }, now);
  assert.deepEqual(sixMonthWarningWindows(result.preventionRows), { weeks1To8: 2, weeks9To17: 2, weeks18To26: 2 });
  assert.equal(result.unknownForecasts, 1);
});

test('recorded zero stock is critical and is not also counted as a forecast warning', () => {
  const item = medicine();
  item.stock.onHand = 0;
  const result = buildOperationalSummary({ medicines: [item], cases: [] }, now);
  assert.equal(result.criticalCount, 1);
  assert.equal(result.warningCount, 0);
  assert.equal(result.shortageRisks.length, 1);
  assert.equal(result.issues[0].medicineId, item.id);
});

test('short stock cover alone does not invent a critical assessment', () => {
  const item = medicine('MED-1', null);
  item.stock = { ...stock, onHand: 40, daysCover: 1 };
  assert.equal(buildOperationalSummary({ medicines: [item], cases: [] }, now).criticalCount, 0);
});

test('existing unresolved critical assessment links to its case and takes priority', () => {
  const item = supplyCase({ criticality: { score: 85, level: 'critical', factors: ['Existing policy.'] } });
  const result = buildOperationalSummary({ medicines: [medicine()], cases: [item] }, now);
  assert.equal(result.criticalCount, 1);
  assert.equal(result.warningCount, 0);
  assert.equal(result.issues[0].caseId, item.id);
  assert.equal(result.pendingCases.length, 1);
});

test('critical signals for the same medicine are not duplicated', () => {
  const item = medicine();
  item.stock.onHand = 0;
  const criticality = { score: 85, level: 'critical', factors: [] };
  const result = buildOperationalSummary({
    medicines: [item],
    cases: [supplyCase({ criticality }), supplyCase({ id: 'case-2', criticality })],
  }, now);
  assert.equal(result.criticalCount, 1);
  assert.equal(result.alerts.length, 1);
  assert.equal(result.alerts[0].issues.length, 4);
});

test('completed, AI-handled and rejected cases do not remain critical or pending', () => {
  const criticality = { score: 85, level: 'critical', factors: [] };
  const completed = supplyCase({
    criticality, status: 'simulated', receipt: { id: 'sim-1', at: new Date(now).toISOString(), simulated: true },
  });
  const rejected = supplyCase({ id: 'case-2', criticality, status: 'rejected' });
  const aiHandled = supplyCase({ id: 'ai', criticality, status: 'aiHandled' });
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases: [completed, rejected, aiHandled] }, now);
  assert.equal(result.criticalCount, 0);
  assert.equal(result.warningCount, 0);
  assert.equal(result.pendingCases.length, 0);
  assert.equal(result.attentionCases.length, 0);
});

test('receipt prevents stale case status from appearing as unfinished work', () => {
  const item = supplyCase({
    status: 'failed', error: 'Historical error',
    receipt: { id: 'sim-1', at: new Date(now).toISOString(), simulated: true },
  });
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases: [item] }, now);
  assert.equal(result.warningCount, 0);
  assert.equal(result.pendingCases.length, 0);
});

test('failed, escalated and invalidated cases are separately actionable', () => {
  const cases = [
    supplyCase({ id: 'failed', status: 'failed', error: 'Investigation failed' }),
    supplyCase({ id: 'escalated', status: 'escalated', proposal: null, approval: null }),
    supplyCase({ id: 'invalidated', status: 'open', proposal: null, approval: null,
      activity: [{ at: new Date(now).toISOString(), specialist: 'Authorised user', kind: 'evidence', message: 'Evidence changed.' }] }),
  ];
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases }, now);
  assert.equal(result.warningCount, 1);
  assert.equal(result.alerts.length, 1);
  assert.equal(result.alerts[0].issues.length, 3);
  assert.equal(result.attentionCases.length, 3);
  assert.equal(result.pendingCases.length, 0);
  assert.deepEqual(result.humanReviewCases.map(item => item.id), ['failed', 'escalated']);
  assert.deepEqual(result.issues.map(issue => issue.caseId), ['failed', 'escalated', 'invalidated']);
});

test('pending reviews remain visible regardless of an old or absent deadline', () => {
  for (const expiresAt of [null, new Date(now).toISOString(), new Date(now - 1).toISOString()]) {
    const item = supplyCase({ proposal: { version: 3, hash: 'hash', expiresAt, summary: 'Old proposal.' } });
    const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases: [item] }, now);
    assert.equal(result.pendingCases.length, 1);
    assert.equal(result.humanReviewCases.length, 1);
  }
});

test('a reopened review stays visible but calls for reassessment', () => {
  const item = supplyCase({ approval: { status: 'pending', by: null, at: null, note: null, requiresReassessment: true } });
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases: [item] }, now);
  assert.equal(result.humanReviewCases.length, 1);
  assert.match(result.issues[0].detail, /reassessment using its existing evidence/);
});

test('only a valid pending proposal in awaitingApproval is counted for human review', () => {
  const cases = [supplyCase(), supplyCase({ id: 'no-proposal', proposal: null }),
    supplyCase({ id: 'approved', status: 'approved', approval: { status: 'approved', by: 'reviewer', at: '', note: '' } })];
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases }, now);
  assert.deepEqual(result.pendingCases.map(item => item.id), ['case-1']);
  assert.equal(result.attentionCases.length, 3);
});

test('forecast and every related case warning share one expandable medicine alert', () => {
  const cases = [supplyCase({ status: 'escalated', proposal: null }),
    supplyCase({ id: 'case-2', status: 'failed', error: 'Failed assessment' })];
  const result = buildOperationalSummary({ medicines: [medicine()], cases }, now);
  assert.equal(result.warningCount, 1);
  assert.equal(result.alerts.length, 1);
  assert.equal(result.alerts[0].primary.id, 'shortage-MED-1');
  assert.deepEqual(result.alerts[0].issues.map(issue => issue.id), ['shortage-MED-1', 'case-case-1', 'case-case-2']);
  assert.deepEqual(result.attentionCases.map(item => item.id), ['case-1', 'case-2']);
});

test('critical headline retains forecast and failed-case details without double counting', () => {
  const item = supplyCase({ criticality: { score: 85, level: 'critical', factors: [] }, status: 'failed', error: 'Assessment failed' });
  const result = buildOperationalSummary({ medicines: [medicine()], cases: [item] }, now);
  assert.equal(result.criticalCount, 1);
  assert.equal(result.warningCount, 0);
  assert.equal(result.alerts[0].severity, 'critical');
  assert.deepEqual(result.alerts[0].issues.map(issue => issue.id), ['critical-case-1', 'shortage-MED-1', 'case-case-1']);
});

test('different medicine identifiers never merge even when their names match', () => {
  const first = medicine('MED-1');
  const second = medicine('MED-2');
  second.product.name = first.product.name;
  const result = buildOperationalSummary({ medicines: [first, second], cases: [] }, now);
  assert.equal(result.warningCount, 2);
  assert.equal(result.alerts.length, 2);
});

test('open and approved unresolved cases need attention even without an approval-ready proposal', () => {
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases: [
    supplyCase({ id: 'open', status: 'open', proposal: null, approval: null }),
    supplyCase({ id: 'approved', status: 'approved', approval: { status: 'approved', by: 'reviewer', at: '', note: '' } }),
  ] }, now);
  assert.equal(result.attentionCases.length, 2);
  assert.equal(result.pendingCases.length, 0);
});

test('empty and missing forecasts cannot be reported as complete coverage', () => {
  const empty = buildOperationalSummary({ medicines: [], cases: [] }, now);
  assert.equal(empty.hasCompleteForecasts, false);
  assert.equal(empty.medicineCount, 0);
  const item = medicine();
  item.outlook.forecast = [];
  const missing = buildOperationalSummary({ medicines: [item], cases: [] }, now);
  assert.equal(missing.hasCompleteForecasts, false);
  assert.equal(missing.warningCount, 1);
  assert.match(missing.issues[0].title, /forecast incomplete or unavailable/);
});

test('partial, duplicated and non-finite weeks cannot imply complete 26-week coverage', () => {
  const partial = medicine('MED-1', null);
  partial.outlook.forecast = partial.outlook.forecast.slice(0, 1);
  const duplicate = medicine('MED-2', null);
  duplicate.outlook.forecast[25].week = 1;
  const invalid = medicine('MED-3', null);
  invalid.outlook.forecast[0].netStock = Number.NaN;
  for (const item of [partial, duplicate, invalid]) {
    const result = buildOperationalSummary({ medicines: [item], cases: [] }, now);
    assert.equal(result.hasCompleteForecasts, false);
    assert.equal(result.warningCount, 1);
    assert.equal(result.alerts[0].primary.id, `missing-${item.id}`);
  }
});

test('a complete no-shortfall snapshot has no manufactured supply warnings', () => {
  const result = buildOperationalSummary({ medicines: [medicine('MED-1', null)], cases: [] }, now);
  assert.equal(result.hasCompleteForecasts, true);
  assert.equal(result.earliestShortage, null);
  assert.equal(result.criticalCount, 0);
  assert.equal(result.warningCount, 0);
});

test('summary does not mutate snapshots, case records or forecast ordering', () => {
  const input = { medicines: [medicine('MED-2', 8), medicine('MED-1', 7)], cases: [supplyCase()] };
  input.medicines[0].outlook.forecast.reverse();
  const before = structuredClone(input);
  const result = buildOperationalSummary(input, now);
  assert.equal(result.earliestShortage?.week, 7);
  assert.deepEqual(input, before);
});
