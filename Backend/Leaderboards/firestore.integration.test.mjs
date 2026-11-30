import { test } from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { initializeApp, deleteApp } from 'firebase-admin/app';
import { getFirestore } from 'firebase-admin/firestore';
import { LeaderboardService } from './service.mjs';
import { FirestoreLeaderboardStore } from './firestore-store.mjs';
import { zero } from './scoring.mjs';

test('emulator ranks and rate-limits player documents in one collection', async () => {
  assert.match(process.env.FIRESTORE_EMULATOR_HOST ?? '', /^(127\.0\.0\.1|localhost):\d+$/);
  assert.match(process.env.GCLOUD_PROJECT ?? '', /^demo-/);
  const app = initializeApp({ projectId: process.env.GCLOUD_PROJECT }, 'leaderboards-' + randomUUID());
  try {
    const db = getFirestore(app);
    const store = new FirestoreLeaderboardStore(db);
    let now = Date.parse('2026-11-29T18:29:59Z');
    const service = new LeaderboardService(store, () => now);
    const first = randomUUID(), second = randomUUID(), unranked = randomUUID();
    const membership = randomUUID().replaceAll('-', '');
    const amount = mantissa => ({ mantissa, exponent: 300 });
    assert.equal(await store.allow(first, 'join', 1, now), true);
    await service.join(first, { membership, name: 'Spark Bazaar', score: amount(1) });
    assert.equal(await store.allow(first, 'join', 1, now), false);
    await service.join(second, { membership, name: 'Lantern House', score: amount(2) });
    await service.join(unranked, { membership, name: 'New Stall', score: zero });
    const view = await service.read(unranked, { membership, board: 'allTime' });
    assert.equal(view.own.rank, 0);
    assert.equal(view.rows.length, 2);
    assert.equal((await service.read(first, { membership, board: 'allTime' })).own.rank, 2);
    await Promise.all([
      service.sync(first, { membership, score: amount(3) }),
      service.sync(first, { membership, score: amount(3) }),
      store.allow(first, 'read', 1, now),
    ]);
    await service.sync(second, { membership, score: amount(3) });
    const ranked = await service.read(first, { membership, board: 'allTime' });
    assert.deepEqual(ranked.rows.map(row => row.rank), [1, 1]);
    assert.deepEqual(ranked.own.score, amount(3));
    assert.equal(ranked.own.own, true);
    assert.deepEqual(Object.keys(ranked.own).sort(), ['name', 'own', 'rank', 'score']);
    assert.equal(await store.allow(first, 'join', 1, now), false);
    assert.equal(await store.allow(first, 'read', 1, now), false);
    now = Date.parse('2026-11-29T18:30:00Z');
    await service.sync(first, { membership, score: amount(4) });
    const newWeek = await service.read(second, { membership, board: 'weekly' });
    assert.deepEqual(newWeek.previousLeaders, []);
    assert.equal(newWeek.own.rank, 0);
    assert.equal(await store.allow(first, 'read', 1, now), true);
    await service.leave(first, { membership });
    const afterLeave = await service.read(second, { membership, board: 'allTime' });
    assert.deepEqual(afterLeave.rows.map(row => row.name), ['Lantern House']);
    assert.equal(await store.allow(first, 'read', 1, now), false);
    assert.equal(await store.allow(first, 'read', 1, now + 60000), true);
    assert.deepEqual((await db.listCollections()).map(collection => collection.id), ['leaderboardPlayers']);
  } finally {
    await deleteApp(app);
  }
});
