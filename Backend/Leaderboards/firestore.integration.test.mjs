import { test } from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { initializeApp, deleteApp } from 'firebase-admin/app';
import { getFirestore } from 'firebase-admin/firestore';
import { LeaderboardService } from './service.mjs';
import { FirestoreLeaderboardStore } from './firestore-store.mjs';

test('emulator ranks two stalls, deduplicates a concurrent sync, and removes live and previous entries', async () => {
  assert.match(process.env.FIRESTORE_EMULATOR_HOST ?? '', /^(127\.0\.0\.1|localhost):\d+$/);
  assert.match(process.env.GCLOUD_PROJECT ?? '', /^demo-/);
  const app = initializeApp({ projectId: process.env.GCLOUD_PROJECT }, 'leaderboards-' + randomUUID());
  try {
    const store = new FirestoreLeaderboardStore(getFirestore(app));
    let now = Date.parse('2026-11-29T18:29:59Z');
    const service = new LeaderboardService(store, () => now);
    const first = randomUUID(), second = randomUUID(), membership = randomUUID().replaceAll('-', '');
    const amount = mantissa => ({ mantissa, exponent: 300 });
    await service.join(first, { membership, name: 'Spark Bazaar', score: amount(1) });
    await service.join(second, { membership, name: 'Lantern House', score: amount(2) });
    assert.equal((await service.read(first, { membership, board: 'allTime' })).own.rank, 2);
    await Promise.all([
      service.sync(first, { membership, score: amount(3) }),
      service.sync(first, { membership, score: amount(3) }),
    ]);
    await service.sync(second, { membership, score: amount(4) });
    const ranked = await service.read(first, { membership, board: 'weekly' });
    assert.deepEqual(ranked.rows.map(row => row.rank), [1, 1]);
    assert.deepEqual(ranked.own.score, amount(2));
    assert.equal(ranked.own.own, true);
    now = Date.parse('2026-11-29T18:30:00Z');
    await service.sync(first, { membership, score: amount(4) });
    const newWeek = await service.read(second, { membership, board: 'weekly' });
    assert.equal(newWeek.previousLeaders.length, 2);
    assert.equal(newWeek.own.rank, 0);
    await service.leave(first, { membership });
    const afterLeave = await service.read(second, { membership, board: 'weekly' });
    assert.deepEqual(afterLeave.rows, []);
    assert.deepEqual(afterLeave.previousLeaders.map(row => row.name), ['Lantern House']);
    assert.equal(await store.allow(second, 'test', 1, now), true);
    assert.equal(await store.allow(second, 'test', 1, now), false);
    assert.equal(await store.allow(second, 'test', 1, now + 60000), true);
  } finally {
    await deleteApp(app);
  }
});
