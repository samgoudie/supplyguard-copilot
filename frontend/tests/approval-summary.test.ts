import assert from 'node:assert/strict';
import test from 'node:test';
import type { SupplyCase } from '../src/contracts.ts';
import { approvalSummary } from '../src/approval-summary.ts';

type Candidate = SupplyCase['candidates'][number];
const candidate = (changes: Partial<Candidate> = {}): Candidate => ({
  id: 'one', supplier: 'Supplier', productCode: 'MED-1', strength: '5 mg', formulation: 'tablet',
  route: 'oral', availableUnits: 100, leadDays: 5, observedAt: '2026-11-20T00:00:00Z',
  eligible: true, reason: 'Compatible', ...changes,
});
const proposal = (summary: string) => ({ version: 1, hash: 'test', expiresAt: '2026-11-24T00:00:00Z', summary });

test('preserves the recorded price-shock reason and its synthetic-data warning', () => {
  const reason = 'Human review required: Fictional supplier 01 is the only supplier with available stock and its synthetic quote is £30 per unit, three times its usual price of £10. Availability and pricing are scenario assumptions, not supplier commitments or purchase authorisation.';
  const result = approvalSummary({ proposal: proposal(reason), forecast: { daysUntilStockout: 56, risk: 'moderate', method: 'forecast' }, candidates: [candidate()] });
  assert.equal(result.reason, reason);
  assert.equal(result.trigger, 'The price increase requires human review.');
  assert.deepEqual(result.context, ['A shortfall was projected in 56 days at assessment.']);
  assert.equal(result.detail, null);
});

test('does not describe unrelated explicit review reasons as a price issue', () => {
  const reason = 'Human review required: The delivery date needs confirmation.';
  const result = approvalSummary({ proposal: proposal(reason), forecast: null, candidates: [] });
  assert.equal(result.reason, reason);
  assert.equal(result.trigger, null);
});

test('highlights a recorded threefold price increase even when other suppliers exist', () => {
  const reason = "Human review required: Supplier's recorded synthetic quote is £30 per unit, at least three times its usual price of £10.";
  const result = approvalSummary({ proposal: proposal(reason), forecast: null, candidates: [candidate()] });
  assert.equal(result.trigger, 'The price increase requires human review.');
  assert.equal(result.reason, reason);
});

test('describes an expired review in the past tense without changing its recorded reason', () => {
  const reason = 'Human review required: Fictional supplier 01 is the only supplier with available stock and its synthetic quote is £30 per unit, three times its usual price of £10.';
  const result = approvalSummary({ proposal: proposal(reason), forecast: null, candidates: [] }, true);
  assert.equal(result.trigger, 'The price increase required human review.');
  assert.equal(result.reason, reason);
  const generic = approvalSummary({ proposal: proposal('Review the comparison.'), forecast: null, candidates: [] }, true);
  assert.match(generic.reason, /was required/);
  assert.equal(generic.trigger, null);
  const otherReason = 'Human review required: The delivery date needs confirmation.';
  const other = approvalSummary({ proposal: proposal(otherReason), forecast: null, candidates: [] }, true);
  assert.equal(other.reason, otherReason);
  assert.equal(other.trigger, null);
});

test('summarises recorded case facts without inventing a special reason or counting rejected stock', () => {
  const result = approvalSummary({ proposal: proposal('Review the supplier comparison before making a decision.'),
    forecast: { daysUntilStockout: 10, risk: 'high', method: 'forecast' },
    candidates: [candidate(), candidate({ id: 'two', eligible: false }), candidate({ id: 'three', availableUnits: 0 })] });
  assert.match(result.reason, /reviewer must approve/i);
  assert.equal(result.trigger, null);
  assert.deepEqual(result.context, ['A shortfall was projected in 10 days at assessment.', '1 eligible supplier had available stock at assessment.']);
  assert.equal(result.detail, 'Review the supplier comparison before making a decision.');
});

test('does not invent a forecast or supplier evidence when unavailable', () => {
  const missing = approvalSummary({ proposal: proposal(''), forecast: null, candidates: [] });
  assert.deepEqual(missing.context, []);
  assert.equal(missing.detail, null);
  const noGap = approvalSummary({ proposal: null, forecast: { daysUntilStockout: null, risk: 'low', method: 'forecast' }, candidates: [candidate({ availableUnits: 0 })] });
  assert.deepEqual(noGap.context, ['No shortfall was projected within the assessed horizon.', '0 eligible suppliers had available stock at assessment.']);
});
