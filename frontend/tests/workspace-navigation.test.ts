import assert from 'node:assert/strict';
import test from 'node:test';
import { readWorkspaceLocation, scenarioRunHref, scenarioRunId, shouldHandleNavigation, workspacePageHref } from '../src/workspace-navigation.ts';

test('home opens the executive overview; each workspace page has its own path', () => {
  for (const [path, page] of [['/', 'overview'], ['/outlook', 'outlook'], ['/cases', 'cases'], ['/cases/', 'cases'], ['/agents', 'agents'], ['/simulations', 'simulations'], ['/news', 'news'], ['/ask', 'chat']]) {
    assert.equal(readWorkspaceLocation(new URL(path, 'https://supplyguard.example')).page, page);
  }
});

test('old worklist bookmarks open Medicine outlook and retain the selected medicine', () => {
  assert.deepEqual(readWorkspaceLocation(new URL('https://supplyguard.example/worklist/?medicine=MED-1')), {
    page: 'outlook', medicineId: 'MED-1', caseId: null,
  });
});

test('old section bookmarks open the corresponding separate workspace page', () => {
  for (const [hash, page] of [['#overview', 'overview'], ['#availability-title', 'outlook'], ['#case-review', 'cases']]) {
    assert.equal(readWorkspaceLocation(new URL(`https://supplyguard.example/${hash}`)).page, page);
  }
});

test('unrecognised paths produce an explicit not-found page', () => {
  assert.equal(readWorkspaceLocation(new URL('https://supplyguard.example/missing#case-review')).page, 'not-found');
});

test('medicine and case selection round-trip through directly accessible page URLs', () => {
  const href = workspacePageHref('cases', 'MED & 1', 'case/?=2');
  assert.equal(href, '/cases?medicine=MED+%26+1&case=case%2F%3F%3D2');
  assert.deepEqual(readWorkspaceLocation(new URL(href, 'https://supplyguard.example')), {
    page: 'cases', medicineId: 'MED & 1', caseId: 'case/?=2',
  });
  assert.equal(workspacePageHref('overview'), '/');
  assert.equal(workspacePageHref('outlook', 'MED-1'), '/outlook?medicine=MED-1');
  for (const page of ['overview', 'outlook', 'cases', 'agents', 'simulations', 'news', 'chat'] as const) {
    assert.deepEqual(readWorkspaceLocation(new URL(workspacePageHref(page, 'MED-1', 'case-1'), 'https://supplyguard.example')), {
      page, medicineId: 'MED-1', caseId: 'case-1',
    });
  }
});

test('only unmodified primary clicks use in-app navigation', () => {
  const click = { button: 0, defaultPrevented: false, ctrlKey: false, metaKey: false, shiftKey: false, altKey: false };
  assert.equal(shouldHandleNavigation(click), true);
  for (const modifier of ['ctrlKey', 'metaKey', 'shiftKey', 'altKey', 'defaultPrevented'] as const) {
    assert.equal(shouldHandleNavigation({ ...click, [modifier]: true }), false);
  }
  assert.equal(shouldHandleNavigation({ ...click, button: 1 }), false);
  assert.equal(shouldHandleNavigation({ ...click, button: 2 }), false);
});

test('scenario result links preserve workspace context and round-trip the run ID', () => {
  const location = new URL('https://supplyguard.example/simulations?medicine=MED-1&case=case-1#history');
  const href = scenarioRunHref(location, 'run / 1');
  assert.equal(href, '/simulations?medicine=MED-1&case=case-1&scenarioRun=run+%2F+1#history');
  const resultLocation = new URL(href, location);
  assert.equal(scenarioRunId(resultLocation), 'run / 1');
  assert.equal(scenarioRunHref(resultLocation, null), '/simulations?medicine=MED-1&case=case-1#history');
  assert.equal(scenarioRunId(new URL('https://supplyguard.example/news?scenarioRun=run-1')), null);
  assert.equal(scenarioRunId(new URL('https://supplyguard.example/simulations?scenarioRun=')), null);
});
