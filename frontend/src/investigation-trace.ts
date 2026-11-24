import type { SupplyCase } from './contracts.ts';

type TraceCase = Pick<SupplyCase, 'status' | 'specialists'>;
export type InvestigationTraceState = 'running' | 'failed' | 'not-started' | 'live' | 'replay' | 'unrecorded';

export const aiCostReference = {
  deployment: 'gpt-5.4-mini',
  inputPerMillionNok: 7.6483,
  outputPerMillionNok: 45.89,
  retrieved: '19 November 2026',
} as const;

export const isInvestigationRunning = (item: Pick<SupplyCase, 'status'>) => /investigat|running|queued/i.test(item.status);

export function investigationTraceState(item: TraceCase): InvestigationTraceState {
  if (isInvestigationRunning(item)) return 'running';
  if (/^failed$/i.test(item.status)) return 'failed';
  if (/^open$/i.test(item.status)) return 'not-started';

  const expected = ['Prediction', 'Criticality', 'Sourcing', 'Allocation', 'Communication'];
  const complete = item.specialists.length === expected.length &&
    item.specialists.every((specialist, index) => specialist.name === expected[index] && specialist.status === 'completed');
  if (complete && item.specialists.every(specialist =>
    specialist.executionMode === 'Azure OpenAI' && !!specialist.model && (specialist.metrics?.modelCalls ?? 0) > 0)) return 'live';
  if (complete && item.specialists.every(specialist =>
    specialist.executionMode === 'Replay · rule-based' && !specialist.metrics && !specialist.toolsUsed)) return 'replay';
  return 'unrecorded';
}

export function estimateAiCostNok(item: TraceCase & Pick<SupplyCase, 'metrics'>): number | null {
  if (investigationTraceState(item) !== 'live' ||
      item.specialists.some(specialist => specialist.model !== aiCostReference.deployment)) return null;

  const validUsage = (metrics: SupplyCase['metrics']) =>
    [metrics.inputTokens, metrics.outputTokens, metrics.modelCalls].every(value =>
      Number.isSafeInteger(value) && value >= 0);
  if (!item.metrics || !validUsage(item.metrics)) return null;

  let input = 0, output = 0, calls = 0;
  for (const specialist of item.specialists) {
    if (!specialist.metrics || !validUsage(specialist.metrics)) return null;
    input += specialist.metrics.inputTokens;
    output += specialist.metrics.outputTokens;
    calls += specialist.metrics.modelCalls;
  }
  if (![input, output, calls].every(Number.isSafeInteger) ||
      input !== item.metrics.inputTokens || output !== item.metrics.outputTokens ||
      calls !== item.metrics.modelCalls || input + output === 0) return null;

  return (input * aiCostReference.inputPerMillionNok + output * aiCostReference.outputPerMillionNok) / 1_000_000;
}

export function formatAiCostNok(amount: number): string {
  return amount > 0 && amount < 0.01 ? 'Less than NOK 0.01' :
    new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'NOK' }).format(amount);
}
