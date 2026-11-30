export class FirestoreLeaderboardStore {
  constructor(db, get = reference => reference.get()) {
    this.db = db;
    this.get = get;
  }

  players() { return this.db.collection('leaderboardPlayers'); }
  ranked() { return this.players().where('ranked', '==', true); }

  transaction(operation) {
    return this.db.runTransaction(tx => operation({
      player: async uid => (await tx.get(this.players().doc(uid))).data(),
      setPlayer: (uid, player) => tx.set(this.players().doc(uid), player),
    }));
  }

  read(operation) {
    return this.db.runTransaction(tx => operation(new FirestoreLeaderboardStore(this.db, reference => tx.get(reference))),
      { readOnly: true });
  }

  async player(uid) { return (await this.get(this.players().doc(uid))).data(); }

  async top(limit) {
    const query = this.ranked().orderBy('score.exponent', 'desc').orderBy('score.mantissa', 'desc').limit(limit);
    const result = await this.get(query);
    return result.docs.map(snapshot => ({ uid: snapshot.id, name: snapshot.get('name'), score: snapshot.get('score') }));
  }

  async countHigher(score) {
    const entries = this.ranked();
    const [higherExponent, sameExponent] = await Promise.all([
      this.get(entries.where('score.exponent', '>', score.exponent)
        .orderBy('score.exponent', 'desc').orderBy('score.mantissa', 'desc').count()),
      this.get(entries.where('score.exponent', '==', score.exponent).where('score.mantissa', '>', score.mantissa)
        .orderBy('score.mantissa', 'desc').count()),
    ]);
    return higherExponent.data().count + sameExponent.data().count;
  }

  allow(uid, route, limit, now = Date.now()) {
    const ref = this.players().doc(uid);
    const window = Math.floor(now / 60000);
    return this.db.runTransaction(async tx => {
      const previous = (await tx.get(ref)).data()?.rates?.[route];
      if (previous?.window > window) return false;
      const count = previous?.window === window ? previous.count : 0;
      if (count >= limit) return false;
      tx.set(ref, { rates: { [route]: { window, count: count + 1 } } }, { merge: true });
      return true;
    });
  }
}
