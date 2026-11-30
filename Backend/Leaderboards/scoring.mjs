const maxExponent = 999999;
const day = 86400000;
const indiaOffset = 330 * 60000;
export const zero = Object.freeze({ mantissa: 0, exponent: 0 });

function normalize(mantissa, exponent) {
  if (mantissa === 0) return zero;
  const shift = Math.floor(Math.log10(mantissa));
  // Match the economy's approximate precision so equivalent gains share a rank.
  mantissa = Number((mantissa / 10 ** shift).toPrecision(15));
  exponent += shift;
  if (mantissa >= 10) return { mantissa: mantissa / 10, exponent: exponent + 1 };
  if (mantissa < 1) return { mantissa: mantissa * 10, exponent: exponent - 1 };
  return { mantissa, exponent };
}

export function readScore(score) {
  if (!score || Object.keys(score).length !== 2 ||
      !Number.isFinite(score.mantissa) || !Number.isInteger(score.exponent) ||
      Math.abs(score.exponent) > maxExponent) return null;
  if (score.mantissa === 0) return score.exponent === 0 ? zero : null;
  // Unity tolerates small rounding deviations at the edges of its mantissa range.
  if (score.mantissa < 0.999999999999 || score.mantissa >= 10.000000000001) return null;
  const normalized = normalize(score.mantissa, score.exponent);
  if (Math.abs(normalized.exponent) > maxExponent) return null;
  return normalized;
}

export function compareScore(left, right) {
  if (!left.mantissa || !right.mantissa) return Math.sign(left.mantissa - right.mantissa);
  return Math.sign(left.exponent - right.exponent || left.mantissa - right.mantissa);
}

export function scoreGain(current, previous) {
  if (compareScore(current, previous) <= 0) return zero;
  if (!previous.mantissa || current.exponent - previous.exponent > 17) return current;
  return normalize(current.mantissa - previous.mantissa * 10 ** (previous.exponent - current.exponent),
    current.exponent);
}

export function addScore(left, right) {
  if (!right.mantissa) return left;
  if (!left.mantissa) return right;
  if (right.exponent > left.exponent) [left, right] = [right, left];
  if (left.exponent - right.exponent > 17) return left;
  return normalize(left.mantissa + right.mantissa * 10 ** (right.exponent - left.exponent), left.exponent);
}

export function periodsAt(timestamp) {
  const india = new Date(timestamp + indiaOffset);
  const dayStart = Math.floor(india.getTime() / day) * day;
  const weekStart = dayStart - ((india.getUTCDay() + 6) % 7) * day;
  const monthStart = Date.UTC(india.getUTCFullYear(), india.getUTCMonth(), 1);
  const nextMonth = Date.UTC(india.getUTCFullYear(), india.getUTCMonth() + 1, 1);
  const key = (prefix, time, length) => prefix + new Date(time).toISOString().slice(0, length);
  return {
    weekly: { current: key('w-', weekStart, 10), previous: key('w-', weekStart - 7 * day, 10),
      endsAt: weekStart + 7 * day - indiaOffset },
    monthly: { current: key('m-', monthStart, 7), previous: key('m-', monthStart - day, 7),
      endsAt: nextMonth - indiaOffset },
    allTime: { current: 'all-time', previous: null, endsAt: 0 },
  };
}

export function periodKeys(periods) {
  return ['all-time', periods.weekly.current, periods.weekly.previous,
    periods.monthly.current, periods.monthly.previous];
}

export function readStallName(input) {
  if (typeof input !== 'string' || input.length > 96) return null;
  const name = input.replace(/^ +| +$/g, '').normalize('NFC');
  // Mirror GameState.TryStoreName so the board can render every accepted name.
  return /^[\u0020-\u007e\u00a1-\u00ac\u00ae-\u00ff\u0100-\u0132\u0134-\u017e\u2010\u2013\u2014\u2018\u2019\u201c\u201d\u2026\u20b9]{1,24}$/u.test(name) &&
    /[\p{L}\p{Nd}]/u.test(name) ? name : null;
}
