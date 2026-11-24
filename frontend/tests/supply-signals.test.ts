import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import React from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import react from '@vitejs/plugin-react';
import { createServer, type ViteDevServer } from 'vite';
import type { NewsState } from '../src/NewsPage.tsx';

let server: ViteDevServer;
let SupplySignals: React.ComponentType<{ state: NewsState; motionPaused: boolean; onNews: () => void }>;
before(async () => {
  server = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)), configFile: false,
    plugins: [react()], server: { middlewareMode: true }, appType: 'custom', logLevel: 'silent',
  });
  ({ default: SupplySignals } = await server.ssrLoadModule('/src/SupplySignals.tsx'));
});
after(async () => { await server?.close(); });

const config = { available: true, notice: '', topics: [{ id: 'transport', label: 'Transport' }] };
const item = {
  id: 'one', heading: 'Port delays', summary: 'A reported delay', relevance: '', topic: 'transport',
  source: { publisher: 'Example News', url: 'https://example.test', navigationUrl: 'https://example.test',
    clickPingUrl: null, updatedAt: '2026-11-24T00:00:00Z', thumbnailUrl: null },
};
const briefing = {
  retrievedAt: '2026-11-24T10:00:00Z', topic: 'all', days: 7,
  items: [item, { ...item, id: 'two' }], undatedExcluded: 0, olderExcluded: 0, otherExcluded: 0, notice: '',
};
const render = (state: NewsState) => renderToStaticMarkup(React.createElement(SupplySignals, { state, motionPaused: false, onNews() {} }));

test('displays cited briefing context and accessible rotation controls', () => {
  const html = render({ briefing, configuration: config, busy: false, error: null });
  assert.match(html, /Port delays/);
  assert.match(html, /Example News/);
  assert.match(html, /Read original at Example News/);
  assert.match(html, /Potential supply-chain relevance/);
  assert.match(html, /not a confirmed shortage/);
  assert.match(html, /Signal 1 of 2/);
  assert.match(html, /Previous signal/);
  assert.match(html, /Pause rotating signals/);
  assert.match(html, /Next signal/);
});

test('distinguishes loading, unavailable and failed retrieval while preserving an older briefing', () => {
  assert.match(render({ briefing: null, configuration: null, busy: true, error: null }), /Preparing the latest/);
  assert.match(render({ briefing: null, configuration: { ...config, available: false }, busy: false, error: null }), /not connected/);
  const html = render({ briefing, configuration: config, busy: false, error: 'Request failed' });
  assert.match(html, /Request failed.*Showing the previous briefing/);
  assert.match(html, /Port delays/);
});
