import assert from 'node:assert/strict';
import test from 'node:test';
import type { SupplyCase } from '../src/contracts.ts';
import { evaluateSuppliers } from '../src/supplier-evaluation.ts';

type Candidate = SupplyCase['candidates'][number];
const candidate = (id: string, changes: Partial<Candidate> = {}): Candidate => ({
  id, supplier: id, productCode: 'MED-1234', strength: '5 mg', formulation: 'tablet', route: 'oral',
  availableUnits: 700, leadDays: 7, eligible: true, reason: 'Matching product',
  observedAt: '2026-11-20T00:00:00Z', ...changes,
});
const evaluate = (candidates: Candidate[], daysUntilStockout: number | null = 10, dailyDemand = 100) => evaluateSuppliers({
  stock: { dailyDemand, daysCover: 10, onHand: 1000, observedAt: '2026-11-20T00:00:00Z' },
  forecast: { daysUntilStockout, risk: 'high', method: 'fixture' }, candidates,
});

test('scores identical recorded offers differently using the labelled supplier assumptions', () => {
  const ids = ['SUP-01', 'SUP-02', 'SUP-03', 'SUP-04', 'SUP-05'];
  const result = evaluate(ids.map(id => candidate(id)));
  assert.equal(result.stockTarget, 700);
  assert.deepEqual(result.rows.map(row => row.score), [82.1, 87.4, 84.9, 88.5, 79.6]);
  assert.equal(result.recommendation?.candidate.id, 'SUP-04');
});

test('a scored supplier arriving before stockout outranks a better-scoring late or same-day offer', () => {
  const result = evaluate([
    candidate('SUP-01', { leadDays: 4, availableUnits: 10 }),
    candidate('SUP-02', { leadDays: 5 }),
    candidate('SUP-04', { leadDays: 8 }),
  ], 5);
  assert.ok(result.rows[1].score! > result.rows[0].score!);
  assert.equal(result.recommendation?.candidate.id, 'SUP-01');
  assert.equal(result.rows[1].timing, 'at-or-after');
  assert.equal(evaluate([candidate('SUP-02')], 0).recommendation?.timing, 'at-or-after');
  assert.equal(evaluate([candidate('SUP-02')], null).recommendation?.timing, 'unknown');
});

test('preserves recorded prices, leaves unrecognised suppliers unscored and never ranks rejected or empty offers', () => {
  const result = evaluate([
    candidate('SUP-01', { quote: { currency: 'GBP', usualUnitPrice: 10, offeredUnitPrice: 15 } }),
    candidate('SUP-04', { eligible: false }),
    candidate('sup-a', { availableUnits: 0 }),
    candidate('unrecognised'),
    candidate('SUP-03', { quote: { currency: 'GBP', usualUnitPrice: 0, offeredUnitPrice: 10 } }),
  ]);
  assert.equal(result.rows[0].recordedPrice, true);
  assert.equal(result.rows[0].metrics.cost, 0);
  assert.equal(result.rows[3].score, null);
  assert.equal(result.rows[4].score, null);
  assert.deepEqual(result.ranked.map(row => row.candidate.id), ['SUP-01']);
  assert.equal(evaluate([candidate('sup-b')], 10, 0).recommendation, undefined);
});

