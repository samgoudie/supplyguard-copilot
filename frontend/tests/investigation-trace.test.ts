import assert from 'node:assert/strict';
import test from 'node:test';
import type { SupplyCase } from '../src/contracts.ts';
import { estimateAiCostNok, formatAiCostNok, investigationTraceState } from '../src/investigation-trace.ts';

type Specialist = SupplyCase['specialists'][number];
const names = ['Prediction', 'Criticality', 'Sourcing', 'Allocation', 'Communication'];
const metrics = { inputTokens: 10, outputTokens: 2, durationMs: 30, modelCalls: 1, toolCalls: 0 };
const live = (): Specialist[] => names.map(name => ({
  name, status: 'completed', summary: 'Recorded output', executionMode: 'Azure OpenAI', model: 'deployment', metrics,
}));

test('only completed, individually recorded model runs are presented as AI evidence', () => {
  assert.equal(investigationTraceState({ status: 'awaitingApproval', specialists: live() }), 'live');
  assert.equal(investigationTraceState({ status: 'awaitingApproval', specialists: live().slice(0, 4) }), 'unrecorded');
  assert.equal(investigationTraceState({
    status: 'awaitingApproval', specialists: live().map(item => ({ ...item, metrics: undefined })),
  }), 'unrecorded');
});

test('Replay and older cases are not labelled as model evidence', () => {
  const replay = names.map(name => ({ name, status: 'completed', summary: 'Rule-based', executionMode: 'Replay · rule-based' }));
  assert.equal(investigationTraceState({ status: 'escalated', specialists: replay }), 'replay');
  assert.equal(investigationTraceState({
    status: 'awaitingApproval', specialists: replay.map(({ name, status, summary }) => ({ name, status, summary })),
  }), 'unrecorded');
});

test('a running, failed or reset investigation never displays a previous run as current', () => {
  for (const [status, expected] of [['investigating', 'running'], ['failed', 'failed'], ['open', 'not-started']] as const) {
    assert.equal(investigationTraceState({ status, specialists: live() }), expected);
  }
});

test('estimates model cost from recorded input and output tokens at the dated NOK rates', () => {
  const tokens = [[954, 96, 1], [920, 221, 1], [7306, 400, 3], [920, 346, 1], [1102, 579, 1]];
  const specialists = live().map((specialist, index) => ({
    ...specialist, model: 'gpt-5.4-mini',
    metrics: { ...metrics, inputTokens: tokens[index][0], outputTokens: tokens[index][1], modelCalls: tokens[index][2] },
  }));
  const item = { status: 'awaitingApproval', specialists,
    metrics: { ...metrics, inputTokens: 11202, outputTokens: 1642, modelCalls: 7 } };
  const cost = estimateAiCostNok(item);
  assert.ok(cost !== null);
  assert.ok(Math.abs(cost - 0.1610276366) < 1e-10);
  assert.match(formatAiCostNok(cost), /^NOK\s0\.16$/);
  assert.equal(formatAiCostNok(0.001), 'Less than NOK 0.01');
});

test('does not price incomplete, mixed-model or inconsistent traces', () => {
  const specialists = live().map(specialist => ({ ...specialist, model: 'gpt-5.4-mini' }));
  const item = { status: 'awaitingApproval', specialists,
    metrics: { ...metrics, inputTokens: 50, outputTokens: 10, modelCalls: 5 } };
  assert.notEqual(estimateAiCostNok(item), null);
  assert.equal(estimateAiCostNok({ ...item, status: 'investigating' }), null);
  assert.equal(estimateAiCostNok({ ...item, specialists: specialists.slice(0, 4) }), null);
  assert.equal(estimateAiCostNok({ ...item, specialists: specialists.map((specialist, index) =>
    index === 0 ? { ...specialist, model: 'another-deployment' } : specialist) }), null);
  assert.equal(estimateAiCostNok({ ...item, metrics: { ...item.metrics, outputTokens: 9 } }), null);
  assert.equal(estimateAiCostNok({ ...item, metrics: { ...item.metrics, inputTokens: Number.NaN } }), null);
  assert.equal(estimateAiCostNok({ ...item, specialists: specialists.map((specialist, index) =>
    index === 0 ? { ...specialist, metrics: { ...metrics, inputTokens: -1 } } : specialist) }), null);
  const replay = names.map(name => ({ name, status: 'completed', summary: 'Rule-based', executionMode: 'Replay · rule-based' }));
  assert.equal(estimateAiCostNok({ ...item, specialists: replay }), null);
});
