import assert from 'node:assert/strict';
import test from 'node:test';
import { supplierDisplayName } from '../src/supplier-label.ts';

test('preserves the supplier number and adds the demo name to stored catalogue labels', () => {
  const labels = ['01', '02', '03', '04', '05'].map(number => supplierDisplayName(`Fictional supplier ${number}`));
  assert.deepEqual(labels, [
    'Supplier 01 (Fjordhaven Medical)',
    'Supplier 02 (Nordmere Pharma)',
    'Supplier 03 (Auroravale Supply)',
    'Supplier 04 (Lindevik Health)',
    'Supplier 05 (Skarnfell Logistics)',
  ]);
});

test('leaves vendor names and unmapped supplier numbers unchanged', () => {
  for (const name of ['Regional distributor', 'Fictional supplier 06', 'Fictional supplier 01 archive']) {
    assert.equal(supplierDisplayName(name), name);
  }
});
