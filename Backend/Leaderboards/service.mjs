import { compareScore, periodsAt, readScore, readStallName, zero } from './scoring.mjs';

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
      if (player?.membership && !player.left) {
        if (player.membership !== body.membership) throw new LeaderboardError('already-joined', 409);
        return { joined: true };
      }
      if (player?.membership === body.membership) throw inactive();
      tx.setPlayer(uid, { membership: body.membership, name, score, receivedAt,
        ranked: score.mantissa > 0, rates: player?.rates ?? {} });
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
      if (compareScore(submitted, player.score) <= 0) return { synced: true };
      tx.setPlayer(uid, { ...player, receivedAt: Math.max(receivedAt, player.receivedAt), score: submitted, ranked: true });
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
      const details = { board: body.board, serverNow: timestamp, endsAt: period.endsAt,
        bestWeekly: player.weekly?.best ?? zero, bestMonthly: player.monthly?.best ?? zero,
        previousLeaders: [] };
      const unranked = { name: player.name, score: zero };
      // Older Android builds still request these tabs. Keep their response
      // shape and return an empty board without querying the retired data.
      if (body.board !== 'allTime') return { ...details, rows: [], own: publicRow(unranked, 0, true) };
      const own = player.ranked ? player : unranked;
      const [entries, higher] = await Promise.all([
        store.top(50),
        player.ranked ? store.countHigher(player.score) : 0,
      ]);
      return { ...details,
        rows: rankedRows(entries, uid),
        own: publicRow(own, player.ranked ? higher + 1 : 0, true) };
    });
  }

  leave(uid, body) {
    if (!validMembership(body.membership)) throw invalid();
    return this.store.transaction(async tx => {
      const player = await tx.player(uid);
      if (!player?.membership || player.left && player.membership === body.membership) return { left: true };
      if (!active(player, body.membership)) throw inactive();
      tx.setPlayer(uid, { left: true, membership: player.membership, rates: player.rates ?? {} });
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
