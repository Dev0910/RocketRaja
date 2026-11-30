import { addScore, compareScore, periodKeys, periodsAt, readScore, readStallName, scoreGain, zero } from './scoring.mjs';

const membershipId = /^[a-f0-9]{32}$/;
const validBoards = new Set(['weekly', 'monthly', 'allTime']);

export class LeaderboardError extends Error {
  constructor(code, status) {
    super(code);
    this.status = status;
  }
}

const invalid = () => new LeaderboardError('invalid-request', 400);
const inactive = () => new LeaderboardError('membership-inactive', 409);

export class LeaderboardService {
  constructor(store, now = Date.now) {
    this.store = store;
    this.now = now;
  }

  join(uid, body) {
    const score = readScore(body.score);
    const name = readStallName(body.name);
    if (!score || !name || !validMembership(body.membership)) throw invalid();
    const receivedAt = this.now();
    return this.store.transaction(async tx => {
      const player = await tx.player(uid);
      if (player && !player.left) {
        if (player.membership !== body.membership) throw new LeaderboardError('already-joined', 409);
        return { joined: true };
      }
      if (player?.membership === body.membership) throw inactive();
      const next = { membership: body.membership, name, score, receivedAt,
        weekly: { key: '', score: zero, best: zero }, monthly: { key: '', score: zero, best: zero } };
      tx.setPlayer(uid, next);
      if (score.mantissa) tx.setEntry('all-time', uid, name, score);
      return { joined: true };
    });
  }

  sync(uid, body) {
    const submitted = readScore(body.score);
    if (!submitted || !validMembership(body.membership)) throw invalid();
    const receivedAt = this.now();
    return this.store.transaction(async tx => {
      const player = await tx.player(uid);
      if (!active(player, body.membership)) throw inactive();
      const delta = scoreGain(submitted, player.score);
      if (!delta.mantissa) return { synced: true };
      const acceptedAt = Math.max(receivedAt, player.receivedAt);
      const periods = periodsAt(acceptedAt);
      const next = { ...player, receivedAt: acceptedAt, score: submitted };
      tx.setEntry('all-time', uid, player.name, submitted);
      for (const board of ['weekly', 'monthly']) {
        const key = periods[board].current;
        const previous = player[board];
        const total = addScore(previous.key === key ? previous.score : zero, delta);
        next[board] = { key, score: total, best: compareScore(total, previous.best) > 0 ? total : previous.best };
        tx.setEntry(key, uid, player.name, total);
      }
      tx.setPlayer(uid, next);
      return { synced: true };
    });
  }

  async read(uid, body) {
    if (!validMembership(body.membership) || !validBoards.has(body.board)) throw invalid();
    const timestamp = this.now();
    const period = periodsAt(timestamp)[body.board];
    return this.store.read(async store => {
      const player = await store.player(uid);
      if (!active(player, body.membership)) throw inactive();
      const [entries, own, previous] = await Promise.all([
        store.top(period.current, 50),
        store.entry(period.current, uid),
        period.previous ? store.top(period.previous, 1) : [],
      ]);
      const rank = own ? 1 + await store.countHigher(period.current, own.score) : 0;
      const leaders = previous.length ? await store.leaders(period.previous, previous[0].score, 50) : [];
      return { board: body.board, serverNow: timestamp, endsAt: period.endsAt,
        rows: rankedRows(entries, uid),
        own: publicRow(own ?? { name: player.name, score: zero }, rank, true),
        bestWeekly: player.weekly.best, bestMonthly: player.monthly.best,
        previousLeaders: leaders.map(entry => publicRow(entry, 1, entry.uid === uid)) };
    });
  }

  leave(uid, body) {
    if (!validMembership(body.membership)) throw invalid();
    const receivedAt = this.now();
    return this.store.transaction(async tx => {
      const player = await tx.player(uid);
      if (!player || player.left && player.membership === body.membership) return { left: true };
      if (!active(player, body.membership)) throw inactive();
      for (const key of periodKeys(periodsAt(Math.max(receivedAt, player.receivedAt)))) tx.deleteEntry(key, uid);
      tx.setPlayer(uid, { left: true, membership: player.membership });
      return { left: true };
    });
  }
}

function validMembership(value) {
  return typeof value === 'string' && membershipId.test(value);
}

function active(player, membership) {
  return player && !player.left && player.membership === membership;
}

function publicRow(entry, rank, own) {
  return { rank, name: entry.name, score: entry.score, own };
}

function rankedRows(entries, uid) {
  let rank = 0;
  return entries.map((entry, index) => {
    if (index === 0 || compareScore(entry.score, entries[index - 1].score) !== 0) rank = index + 1;
    return publicRow(entry, rank, entry.uid === uid);
  });
}
