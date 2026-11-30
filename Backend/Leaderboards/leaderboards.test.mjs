import { test } from 'node:test';
import assert from 'node:assert/strict';
import { compareScore, periodsAt, readScore, readStallName, zero } from './scoring.mjs';
import { LeaderboardService } from './service.mjs';
import { createLeaderboardHandler } from './http-handler.mjs';

function memoryStore() {
  const players = new Map();
  const ranked = () => [...players.entries()].filter(([, player]) => player.ranked)
    .map(([uid, { name, score }]) => ({ uid, name, score }));
  let tail = Promise.resolve();
  return {
    read(operation) { return operation(this); },
    transaction(operation) {
      const task = tail.then(() => operation({
        player: uid => players.get(uid),
        setPlayer: (uid, player) => players.set(uid, player),
      }));
      tail = task.catch(() => {});
      return task;
    },
    player: uid => players.get(uid),
    top: limit => ranked().sort((a, b) => compareScore(b.score, a.score)).slice(0, limit),
    countHigher: score => ranked().filter(e => compareScore(e.score, score) > 0).length,
  };
}

const membership = 'a'.repeat(32);
const rejoined = 'b'.repeat(32);
const read = board => ({ board, membership });
const earned = (mantissa, exponent = 0) => ({ mantissa, exponent });
const join = (score = zero, name = 'Festival Lane') => ({ name, score, membership });

test('score supports very large values and normalizes the Unity range edges', () => {
  assert.deepEqual(readScore(earned(10, 300)), earned(1, 301));
  assert(compareScore(earned(9, 90000), earned(1, 90001)) < 0);
  assert(compareScore(earned(1, -300), zero) > 0);
  for (const score of [null, earned(Infinity), earned(-1), earned(1, 1e6), earned(0, 1), earned(1, 0.5)])
    assert.equal(readScore(score), null);
  assert.equal(readStallName('  Café Raja  '), 'Café Raja');
  for (const name of ['!!!', 'Stall\n', 'Stall\u202eName', '🎆', 'x'.repeat(25)]) assert.equal(readStallName(name), null);
});

test('server clock rolls over at midnight IST, across weeks, months, and years', () => {
  const before = periodsAt(Date.parse('2026-11-30T18:29:59.999Z'));
  const after = periodsAt(Date.parse('2026-11-30T18:30:00.000Z'));
  assert.equal(before.monthly.current, 'm-2026-11');
  assert.equal(after.monthly.current, 'm-2026-12');
  assert.equal(after.monthly.previous, 'm-2026-11');
  assert.equal(before.weekly.current, after.weekly.current);
  const nextWeek = periodsAt(Date.parse('2026-12-06T18:30:00Z'));
  assert.equal(nextWeek.weekly.current, 'w-2026-12-07');
  assert.equal(nextWeek.weekly.previous, 'w-2026-11-30');
  assert.equal(periodsAt(Date.parse('2026-12-31T18:30:00Z')).monthly.previous, 'm-2026-12');
});

test('join imports only All-Time and transactions ignore retries, restores, and spent cash', async () => {
  const time = Date.parse('2026-11-28T12:00Z');
  const store = memoryStore();
  const service = new LeaderboardService(store, () => time);
  await service.join('stall', join(earned(1, 3)));
  assert.equal((await service.read('stall', read('weekly'))).own.rank, 0);
  assert.equal((await service.read('stall', read('monthly'))).own.rank, 0);
  assert.deepEqual((await service.read('stall', read('allTime'))).own.score, earned(1, 3));
  await service.join('stall', join(earned(3, 3)));
  const change = { membership, score: earned(2, 3) };
  await Promise.all([service.sync('stall', change), service.sync('stall', change)]);
  await service.sync('stall', { membership, score: earned(1, 3) });
  assert.deepEqual((await service.read('stall', read('allTime'))).own.score, earned(2, 3));
  assert.equal(store.top(50).length, 1);
  assert.deepEqual(store.player('stall').score, earned(2, 3));
});

test('legacy requests keep their response shape and skip retired entries', async () => {
  const time = Date.parse('2026-11-30T18:29:59Z');
  const store = memoryStore();
  const service = new LeaderboardService(store, () => time);
  await service.join('stall', join(earned(1, 3)));
  const periods = periodsAt(time);
  await store.transaction(async tx => {
    const player = tx.player('stall');
    tx.setPlayer('stall', { ...player, monthly: { best: earned(5) } });
  });
  await service.sync('stall', { membership, score: earned(2, 3) });
  store.top = store.countHigher = () => assert.fail('Retired board accessed Firestore rankings');
  for (const board of ['weekly', 'monthly']) {
    const result = await service.read('stall', read(board));
    assert.deepEqual(result, { board, serverNow: time, endsAt: periods[board].endsAt,
      rows: [], own: { own: true, rank: 0, name: 'Festival Lane', score: zero },
      bestWeekly: zero, bestMonthly: earned(5), previousLeaders: [] });
  }
});

test('ties share placement and self appears outside the first 50 without public IDs', async () => {
  const service = new LeaderboardService(memoryStore(), () => Date.parse('2026-11-28T12:00Z'));
  for (let index = 0; index < 52; index++) await service.join(`user-${index}`, join(earned(9, 81), 'Spark Market'));
  await service.join('self', join(earned(1, 80)));
  const board = await service.read('self', read('allTime'));
  assert.equal(board.rows.length, 50);
  assert(board.rows.every(row => row.rank === 1 && !row.own && !Object.hasOwn(row, 'uid')));
  assert.equal(board.own.rank, 53);
});

test('synced stalls with equal lifetime totals share a rank', async () => {
  const service = new LeaderboardService(memoryStore(), () => Date.parse('2026-11-28T12:00Z'));
  await service.join('established', join(earned(1, 3)));
  await service.join('new', join(zero, 'Spark Market'));
  await service.sync('established', { membership, score: earned(1.2, 3) });
  await service.sync('new', { membership, score: earned(1.2, 3) });
  const board = await service.read('new', read('allTime'));
  assert.deepEqual(board.rows.map(row => row.rank), [1, 1]);
  assert.deepEqual(board.own.score, earned(1.2, 3));
});

test('leave removes displayed records and rejects stale requests after opting in again', async () => {
  let time = Date.parse('2026-11-29T18:20Z');
  const store = memoryStore();
  const service = new LeaderboardService(store, () => time);
  await service.join('stall', join(earned(1, 3)));
  await service.join('reader', join(earned(2, 3), 'Other Market'));
  await service.sync('stall', { membership, score: earned(2, 3) });
  time = Date.parse('2026-11-29T18:30Z');
  await service.sync('stall', { membership, score: earned(3, 3) });
  await service.leave('stall', { membership });
  await service.leave('stall', { membership });
  await assert.rejects(service.read('stall', read('weekly')), /membership-inactive/);
  const other = await service.read('reader', read('allTime'));
  assert.deepEqual(other.rows.map(row => row.name), ['Other Market']);
  assert.equal(store.player('stall').ranked, undefined);
  await assert.rejects(service.join('stall', join()), /membership-inactive/);
  await service.join('stall', { ...join(earned(3, 3)), membership: rejoined });
  await assert.rejects(service.sync('stall', { membership, score: earned(4, 3) }), /membership-inactive/);
  assert.equal((await service.read('stall', { board: 'allTime', membership: rejoined })).own.rank, 1);
});

test('HTTP uses authenticated UID and rejects invalid tokens, app IDs, fields, and rate limits', async () => {
  let provider = 'anonymous', appId = 'android-app', allowed = true;
  const service = new LeaderboardService(memoryStore());
  const handler = createLeaderboardHandler({
    service, allowedAppId: 'android-app',
    verifyIdToken: async token => {
      if (token !== 'id-token') throw Error('token');
      return { uid: 'server-trusted-user', firebase: { sign_in_provider: provider } };
    },
    verifyAppCheck: async () => ({ appId }), allow: async () => allowed,
    report() { assert.fail('unexpected error'); },
  });
  async function request(body, authorization = 'Bearer id-token') {
    const result = {};
    const response = { set() {}, status(code) { result.code = code; return this; }, json(value) { result.body = value; } };
    await handler({
      method: 'POST', path: '/join', body, is: () => true,
      get: key => key === 'Authorization' ? authorization : 'attestation',
    }, response);
    return result;
  }
  assert.equal((await request(join(), 'Bearer invalid')).code, 401);
  provider = 'google.com';
  assert.equal((await request(join())).code, 403);
  provider = 'anonymous';
  appId = 'other-app';
  assert.equal((await request(join())).code, 403);
  appId = 'android-app';
  assert.equal((await request({ ...join(), uid: 'client-chosen' })).code, 400);
  allowed = false;
  assert.equal((await request(join())).code, 429);
  allowed = true;
  assert.deepEqual(await request(join()), { code: 200, body: { joined: true } });
  assert.equal((await service.read('server-trusted-user', read('allTime'))).own.name, 'Festival Lane');
});
