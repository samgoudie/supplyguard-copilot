import assert from 'node:assert/strict';
import test from 'node:test';
import { scenarioShortfallBand } from '../src/scenario-shortfall.ts';

test('classifies the first-shortfall boundaries inclusively', () => {
  for (const [day, expected] of [[0, 'red'], [7, 'red'], [8, 'yellow'], [29, 'yellow'], [30, 'green']] as const) {
    assert.equal(scenarioShortfallBand(null, day, 182), expected);
  }
});

test('uses the earliest baseline or scenario shortfall, including an already-empty baseline', () => {
  assert.equal(scenarioShortfallBand(0, 30, 182), 'red');
  assert.equal(scenarioShortfallBand(4, 30, 182), 'red');
  assert.equal(scenarioShortfallBand(45, 7, 182), 'red');
  assert.equal(scenarioShortfallBand(29, null, 182), 'yellow');
  assert.equal(scenarioShortfallBand(null, 30, 182), 'green');
});

test('does not infer a 30-day outlook from a shorter forecast without a shortfall', () => {
  assert.equal(scenarioShortfallBand(null, null, 182), 'green');
  assert.equal(scenarioShortfallBand(null, null, 29), 'green');
  assert.equal(scenarioShortfallBand(null, null, 28), 'unknown');
});
