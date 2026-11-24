import assert from 'node:assert/strict';
import test from 'node:test';
import { clampChatPosition } from '../src/chat-position.ts';

test('chat position stays within all viewport edges', () => {
  const panel = { width: 540, height: 780 };
  const viewport = { width: 1440, height: 900 };
  assert.deepEqual(clampChatPosition({ x: -50, y: -20 }, panel, viewport), { x: 0, y: 0 });
  assert.deepEqual(clampChatPosition({ x: 1500, y: 500 }, panel, viewport), { x: 900, y: 120 });
  assert.deepEqual(clampChatPosition({ x: 100, y: 80 }, panel, viewport), { x: 100, y: 80 });
});

test('chat remains reachable if the viewport becomes smaller than the panel', () => {
  assert.deepEqual(clampChatPosition({ x: 100, y: 100 },
    { width: 540, height: 780 }, { width: 320, height: 600 }), { x: 0, y: 0 });
});
