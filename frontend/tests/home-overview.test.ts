import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import React from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import react from '@vitejs/plugin-react';
import { createServer, type ViteDevServer } from 'vite';
import type { SupplyCase } from '../src/contracts.ts';
import { buildOperationalSummary, cumulativeForecastRisks, type OperationalSummary, type PreventionRow } from '../src/operational-summary.ts';

const pendingCase: SupplyCase = {
  id: 'case-1', title: 'Review', scenario: 'normal-shortage', status: 'awaitingApproval', version: 1,
  product: { code: 'MED-1', name: 'Medicine', strength: '3 mg', formulation: 'tablet', route: 'oral' },
  createdAt: '2026-01-01T00:00:00Z', updatedAt: '2026-01-01T00:00:00Z',
  stock: { onHand: 1, dailyDemand: 1, daysCover: 1, observedAt: '2026-01-01T00:00:00Z' },
  specialists: [], forecast: null, criticality: null, candidates: [], allocation: [], communication: null,
  proposal: { version: 1, hash: 'hash', expiresAt: '2027-01-01T00:00:00Z', summary: 'Review required' },
  approval: { status: 'pending', by: '', at: '', note: '' }, receipt: null, evidence: [], activity: [],
  metrics: { inputTokens: 0, outputTokens: 0, durationMs: 0, modelCalls: 0, toolCalls: 0 }, error: null,
};

type OverviewProps = {
  summary: OperationalSummary;
  stale: boolean;
  onWatchlist: () => void;
  onCases: () => void;
  onForecast: (id: string) => void;
};

let server: ViteDevServer;
let HomeOverview: React.ComponentType<OverviewProps>;

before(async () => {
  server = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    configFile: false,
    plugins: [react()],
    server: { middlewareMode: true },
    appType: 'custom',
    logLevel: 'silent',
  });
  ({ default: HomeOverview } = await server.ssrLoadModule('/src/HomeOverview.tsx'));
});

after(async () => {
  await server?.close();
});

function render(pendingCount: number, incompleteCount: number, stale = false, medicineCount = 1, overrides: Partial<OperationalSummary> = {}) {
  const summary = {
    ...buildOperationalSummary({ medicines: [], cases: [] }),
    medicineCount,
    humanReviewCases: Array.from({ length: pendingCount }, () => pendingCase),
    unknownForecasts: incompleteCount,
    ...overrides,
  };
  return renderToStaticMarkup(React.createElement(HomeOverview, {
    summary, stale, onWatchlist() {}, onCases() {}, onForecast() {},
  }));
}

function card(html: string, name: 'shortage' | 'cases') {
  const match = html.match(new RegExp(`<button class="home-metric home-metric--${name} [^"]+"[^>]*>.*?</button>`));
  assert.ok(match, `${name} card was not rendered`);
  return match[0];
}

test('recorded shortages are green at zero and red when medicines are out of stock', () => {
  const clear = card(render(0, 0), 'shortage');
  assert.match(clear, /home-metric--clear/);
  assert.match(clear, /No medicines out of stock/);
  const critical = card(render(0, 0, false, 1, { existingShortages: 1 }), 'shortage');
  assert.match(critical, /home-metric--critical/);
  assert.match(critical, /Medicines with no stock/);
});

test('human review is red for one or more approvals and green for none', () => {
  for (const count of [1, 2]) {
    const review = card(render(count, 0), 'cases');
    assert.match(review, /home-metric--critical/);
    assert.match(review, new RegExp(`<strong>${count}</strong>`));
    assert.match(review, /Cases requiring human review/);
  }
  const clear = card(render(0, 0), 'cases');
  assert.match(clear, /home-metric--clear/);
  assert.match(clear, /No cases requiring human review/);
});

test('incomplete forecast details remain available without a separate metric card', () => {
  for (const count of [0, 1]) {
    const html = render(0, count);
    assert.doesNotMatch(html, /home-metric--incomplete/);
    assert.equal((html.match(/class="home-metric home-metric--/g) ?? []).length, 3);
    if (count) assert.match(html, /1 medicines have incomplete forecasts/);
  }
});

test('unavailable or empty source data does not show a false green status', () => {
  const stale = render(1, 0, true);
  assert.match(card(stale, 'shortage'), /home-metric--unavailable.*Shortage status unavailable/);
  assert.match(card(stale, 'cases'), /home-metric--unavailable.*Review status unavailable/);
  const empty = render(0, 0, false, 0);
  assert.match(card(empty, 'shortage'), /home-metric--unavailable.*No stock data available/);
});

test('forecast shortfalls through week eight are marked sooner, and later weeks are not', () => {
  const rows: PreventionRow[] = [1, 8, 9, 26].map(week => ({
    medicineId: `MED-${week}`, name: `Medicine ${week}`, formulation: 'tablet',
    stock: 100, daysCover: 10, state: 'forecast', forecastComplete: true, week,
    shortfallAt: null, decisionBy: null, decisionUrgent: false, driver: '',
    confirmedReceipts: null, assumedReceipts: null,
  }));
  const html = render(0, 0, false, rows.length, { preventionRows: rows });
  const priorityButtons = [...html.matchAll(/<button class="home-priority home-priority--forecast([^"]*)"[^>]*>.*?<\/button>/g)];
  for (const week of [1, 8, 9, 26]) {
    const row = priorityButtons.find(button => button[0].includes(`Shortfall · week ${week}</strong>`));
    assert.ok(row, `week ${week} priority was not rendered`);
    assert.equal(row[1].includes('home-priority--sooner'), week <= 8);
  }
});

test('forecast chart counts first shortfalls cumulatively and excludes incomplete and existing shortages', () => {
  const row = (week: number, overrides: Partial<PreventionRow> = {}): PreventionRow => ({
    medicineId: `MED-${week}`, name: 'Medicine', formulation: 'tablet', stock: 100, daysCover: 10,
    state: 'forecast', forecastComplete: true, week, shortfallAt: null, decisionBy: null,
    decisionUrgent: false, driver: '', confirmedReceipts: null, assumedReceipts: null, ...overrides,
  });
  const rows = [row(1), row(8), row(26), row(4, { forecastComplete: false }), row(3, { state: 'shortage' }), row(27)];
  const values = cumulativeForecastRisks(rows);
  assert.equal(values.length, 27);
  assert.deepEqual([values[0], values[1], values[7], values[8], values[25], values[26]], [0, 1, 1, 2, 2, 3]);
  const html = render(0, 0, false, rows.length, { preventionRows: rows });
  assert.match(html, /week 8: 2/);
  assert.doesNotMatch(html, /example/i);
  assert.match(html, /class="home-chart-labels"><span>Medicines<\/span><span>Weeks<\/span>/);
  assert.match(html, /class="home-chart-labels"><span>Cases<\/span><span>Weeks<\/span>/);
});

test('charts are suppressed when the source is stale or no complete forecast is available', () => {
  assert.doesNotMatch(render(1, 0, true), /home-metric-chart/);
  assert.doesNotMatch(render(0, 0, false, 0), /Cumulative first shortfalls/);
});
