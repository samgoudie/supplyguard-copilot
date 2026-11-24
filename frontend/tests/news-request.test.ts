import assert from 'node:assert/strict';
import { test } from 'node:test';
import { createNewsBriefing, RequestError } from '../src/api.ts';

test('preserves transient HTTP status and server detail for news requests', async () => {
  const original = globalThis.fetch;
  try {
    globalThis.fetch = async () => new Response(JSON.stringify({ detail: 'Please retry later.' }), {
      status: 503,
      headers: { 'Content-Type': 'application/problem+json' },
    });
    await assert.rejects(createNewsBriefing({ topic: 'all', days: 7 }), error =>
      error instanceof RequestError && error.status === 503 && error.message === 'Please retry later.');
  } finally {
    globalThis.fetch = original;
  }
});
