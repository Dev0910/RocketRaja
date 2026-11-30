import { createHash } from 'node:crypto';

export class FirestoreLeaderboardStore {
  constructor(db, get = reference => reference.get()) {
    this.db = db;
    this.get = get;
  }

  players() { return this.db.collection('leaderboardPlayers'); }
  entries(period) { return this.db.collection('leaderboardPeriods').doc(period).collection('leaderboardEntries'); }

  transaction(operation) {
    return this.db.runTransaction(tx => operation({
      player: async uid => (await tx.get(this.players().doc(uid))).data(),
      setPlayer: (uid, player) => tx.set(this.players().doc(uid), player),
      setEntry: (period, uid, name, score) => tx.set(this.entries(period).doc(uid), { name, ...score }),
      deleteEntry: (period, uid) => tx.delete(this.entries(period).doc(uid)),
    }));
  }

  read(operation) {
    return this.db.runTransaction(tx => operation(new FirestoreLeaderboardStore(this.db, reference => tx.get(reference))),
      { readOnly: true });
  }

  async player(uid) { return (await this.get(this.players().doc(uid))).data(); }
  async entry(period, uid) { return toEntry(await this.get(this.entries(period).doc(uid))); }

  async top(period, limit) {
    const query = this.entries(period).orderBy('exponent', 'desc').orderBy('mantissa', 'desc').limit(limit);
    const result = await this.get(query);
    return result.docs.map(toEntry);
  }

  async leaders(period, score, limit) {
    const query = this.entries(period).where('exponent', '==', score.exponent)
      .where('mantissa', '==', score.mantissa).limit(limit);
    const result = await this.get(query);
    return result.docs.map(toEntry);
  }

  async countHigher(period, score) {
    const entries = this.entries(period);
    const [higherExponent, sameExponent] = await Promise.all([
      this.get(entries.where('exponent', '>', score.exponent).count()),
      this.get(entries.where('exponent', '==', score.exponent).where('mantissa', '>', score.mantissa)
        .orderBy('mantissa', 'desc').count()),
    ]);
    return higherExponent.data().count + sameExponent.data().count;
  }

  allow(uid, route, limit, now = Date.now()) {
    const key = createHash('sha256').update(uid + '\0' + route).digest('hex');
    const ref = this.db.collection('leaderboardRates').doc(key);
    const window = Math.floor(now / 60000);
    return this.db.runTransaction(async tx => {
      const previous = (await tx.get(ref)).data();
      if (previous?.window > window) return false;
      const count = previous?.window === window ? previous.count : 0;
      if (count >= limit) return false;
      tx.set(ref, { window, count: count + 1 });
      return true;
    });
  }
}

function toEntry(snapshot) {
  if (!snapshot.exists) return null;
  const { name, mantissa, exponent } = snapshot.data();
  return { uid: snapshot.id, name, score: { mantissa, exponent } };
}
