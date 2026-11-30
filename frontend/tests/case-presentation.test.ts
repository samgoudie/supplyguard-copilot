import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import React from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import react from '@vitejs/plugin-react';
import { createServer, type ViteDevServer } from 'vite';
import type { SupplyCase } from '../src/contracts.ts';

const item: SupplyCase = {
  id: 'case-1', title: 'Review', scenario: 'normal-shortage', status: 'aiHandled', version: 1,
  product: { code: 'MED-1', name: 'Medicine', strength: '3 mg', formulation: 'tablet', route: 'oral' },
  createdAt: '2026-01-01T00:00:00Z', updatedAt: '2026-01-01T00:00:00Z',
  stock: { onHand: 1000, dailyDemand: 100, daysCover: 10, observedAt: '2026-01-01T00:00:00Z' },
  specialists: [], forecast: { daysUntilStockout: null, risk: 'low', method: 'fixture' },
  criticality: { score: 65, level: 'high', factors: [] },
  candidates: [{
    id: 'SUP-01', supplier: 'SUP-01', productCode: 'MED-1', strength: '3 mg', formulation: 'tablet', route: 'oral',
    availableUnits: 700, leadDays: 7, eligible: true, reason: 'Matching product', observedAt: '2026-01-01T00:00:00Z',
  }],
  allocation: [], communication: null,
  proposal: { version: 1, hash: 'hash', expiresAt: null, summary: 'Review required' },
  approval: { status: 'pending', by: null, at: null, note: null }, receipt: null, evidence: [], activity: [],
  metrics: { inputTokens: 0, outputTokens: 0, durationMs: 0, modelCalls: 0, toolCalls: 0 }, error: null,
};

type CaseWorkspaceProps = {
  item: SupplyCase;
  busy: boolean;
  sourceBlocked: boolean;
  note: string;
  setNote: (value: string) => void;
  act: (operation: () => Promise<unknown>) => Promise<void>;
};

let server: ViteDevServer;
let CaseWorkspace: React.ComponentType<CaseWorkspaceProps>;
let groupCasesForDisplay: (allCases: SupplyCase[], currentCases: SupplyCase[]) => { active: SupplyCase[]; past: SupplyCase[] };

before(async () => {
  server = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    configFile: false,
    plugins: [react()],
    server: { middlewareMode: true },
    appType: 'custom',
    logLevel: 'silent',
  });
  ({ CaseWorkspace, groupCasesForDisplay } = await server.ssrLoadModule('/src/App.tsx'));
});

after(async () => {
  await server?.close();
});

function render(changes: Partial<SupplyCase> = {}) {
  return renderToStaticMarkup(React.createElement(CaseWorkspace, {
    item: { ...item, ...changes }, busy: false, sourceBlocked: false, note: '',
    setNote() {}, async act() {},
  }));
}

test('exposes normalized outlook and priority levels while keeping their labels', () => {
  const html = render({
    forecast: { daysUntilStockout: null, risk: ' LOW ', method: 'fixture' },
    criticality: { score: 65, level: 'High', factors: [] },
  });
  assert.match(html, /data-severity="low"><span>Shortage outlook<\/span><strong> LOW <\/strong>/);
  assert.match(html, /data-severity="high"><span>Priority<\/span><strong>High<\/strong>/);

  const moderate = render({
    forecast: { daysUntilStockout: 30, risk: 'moderate', method: 'fixture' },
    criticality: { score: 90, level: 'critical', factors: [] },
  });
  assert.match(moderate, /data-severity="moderate"/);
  assert.match(moderate, /data-severity="critical"/);
});

test('leaves unassessed findings neutral', () => {
  const html = render({ forecast: null, criticality: null });
  assert.doesNotMatch(html, /data-severity=/);
  assert.equal((html.match(/Not assessed/g) ?? []).length, 2);
});

test('explains zero projected regional shortfall instead of showing 0 / 0', () => {
  const html = render({
    allocation: [
      { region: 'North', demand: 0, allocated: 0 },
      { region: 'South', demand: 0, allocated: 0 },
    ],
  });
  assert.match(html, /No projected regional shortfall in the published forecast/);
  assert.doesNotMatch(html, /0 \/ 0 units/);

  const shortfall = render({ allocation: [{ region: 'North', demand: 12, allocated: 8 }] });
  assert.match(shortfall, /8 \/ 12 units of projected shortfall/);
});

test('shows failed cases in past without changing current-case data or order', () => {
  const failed = { ...item, id: 'failed', status: 'failed' };
  const active = { ...item, id: 'active', status: 'awaitingApproval' };
  const historical = { ...item, id: 'past', status: 'rejected' };
  const current = [failed, active];
  const groups = groupCasesForDisplay([failed, active, historical], current);
  assert.deepEqual(groups.active, [active]);
  assert.deepEqual(groups.past, [failed, historical]);
  assert.deepEqual(current, [failed, active]);
  assert.equal(failed.status, 'failed');
});

test('removes the highlighted historical notice without hiding current or late-supplier warnings', () => {
  const historical = render();
  assert.match(historical, /Historical comparison/);
  assert.match(historical, /Historical leader/);
  assert.doesNotMatch(historical, /No usable shortfall deadline was recorded for this comparison/);
  assert.doesNotMatch(historical, /Not a current recommendation/);

  const current = render({ status: 'awaitingApproval' });
  assert.match(current, /No usable shortfall deadline was recorded for this comparison/);
  assert.match(current, /Verify terms and availability before acting/);

  const late = render({ forecast: { daysUntilStockout: 5, risk: 'high', method: 'fixture' } });
  assert.match(late, /This fallback would not prevent the projected gap/);
  assert.match(late, /Not a current recommendation/);
});
