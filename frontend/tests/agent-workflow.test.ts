import assert from 'node:assert/strict';
import test from 'node:test';
import { updateAgentWorkflow } from '../src/agent-workflow.ts';

test('hover previews another role without losing the pinned role', () => {
  const pinned = updateAgentWorkflow({ pinned: null, hovered: null }, { type: 'toggle', index: 0 });
  const preview = updateAgentWorkflow(pinned, { type: 'hover', index: 2 });
  assert.deepEqual(preview, { pinned: 0, hovered: 2 });
  assert.deepEqual(updateAgentWorkflow(preview, { type: 'leave' }), pinned);
});

test('selecting a role pins or unpins it and Escape clears all details', () => {
  const preview = { pinned: 0, hovered: 2 };
  const selected = updateAgentWorkflow(preview, { type: 'toggle', index: 2 });
  assert.deepEqual(selected, { pinned: 2, hovered: null });
  assert.deepEqual(updateAgentWorkflow(selected, { type: 'toggle', index: 2 }), { pinned: null, hovered: null });
  assert.deepEqual(updateAgentWorkflow(preview, { type: 'dismiss' }), { pinned: null, hovered: null });
});
