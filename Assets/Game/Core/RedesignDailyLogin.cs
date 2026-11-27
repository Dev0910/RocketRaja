using System;

namespace RocketRaja.Core
{
    public enum DailyLoginDayState { Upcoming, Today, Missed, Collected }
    public enum DailyLoginMode { Free, Double, Recover }
    public enum DailyLoginRewardKind { KajuKatli, CashBoost, Cash, TalentPulls }

    public readonly struct DailyLoginReward
    {
        public readonly DailyLoginRewardKind Kind;
        public readonly int Quantity;
        public readonly Amount Cash;

        internal DailyLoginReward(DailyLoginRewardKind kind, int quantity, Amount cash = default)
        { Kind = kind; Quantity = quantity; Cash = cash; }
    }

    public sealed class DailyLoginQuote
    {
        internal string owner, session, run;
        internal int today;
        internal bool patron;
        public int Week { get; internal set; }
        public int Day { get; internal set; }
        public DailyLoginMode Mode { get; internal set; }
        public DailyLoginReward Reward { get; internal set; }
    }

    public sealed partial class RedesignEngine
    {
        public const int DailyLoginDays = 7;
        const int Saturday = 5, AllLoginDays = (1 << DailyLoginDays) - 1;
        static readonly (DailyLoginRewardKind Kind, int Amount)[] LoginSchedule =
        {
            (DailyLoginRewardKind.KajuKatli, 5),
            (DailyLoginRewardKind.CashBoost, 1),
            (DailyLoginRewardKind.KajuKatli, 10),
            (DailyLoginRewardKind.CashBoost, 1),
            (DailyLoginRewardKind.KajuKatli, 15),
            (DailyLoginRewardKind.Cash, 4),
            (DailyLoginRewardKind.TalentPulls, 1)
        };

        // The Unix epoch was a Thursday. DailyAdDay is one-based.
        public int DailyLoginToday => (DailyAdDay + 2) % DailyLoginDays;
        public int DailyLoginWeek => LoginWeekOf(DailyAdDay);
        static int LoginWeekOf(int day) => (day + 2) / DailyLoginDays + 1;
        public bool DailyLoginCashActive => State.dailyLoginCashUntil > State.now;
        public bool CanUseDailyLogin => MutationAllowed() && !State.HasPremium;

        public DailyLoginDayState DailyLoginStatus(int day)
        {
            if (day < 0 || day >= DailyLoginDays) throw new ArgumentOutOfRangeException(nameof(day));
            if (day > DailyLoginToday) return DailyLoginDayState.Upcoming;
            if (State.dailyLoginWeek == DailyLoginWeek && (State.dailyLoginClaims & (1 << day)) != 0)
                return DailyLoginDayState.Collected;
            return day == DailyLoginToday ? DailyLoginDayState.Today : DailyLoginDayState.Missed;
        }

        static bool PatronEligible(DailyLoginRewardKind kind) => kind == DailyLoginRewardKind.KajuKatli ||
            kind == DailyLoginRewardKind.TalentPulls;

        public DailyLoginReward PreviewDailyLogin(int day, bool doubled = false)
        {
            bool collected = DailyLoginStatus(day) == DailyLoginDayState.Collected;
            var (kind, amount) = LoginSchedule[day];
            int bit = 1 << day;
            bool patron = collected ? (State.dailyLoginPatronClaims & bit) != 0
                : PatronEligible(kind) && BazaarPatronActive;
            if (collected) doubled = (State.dailyLoginDoubledClaims & bit) != 0;
            int quantity = amount * (patron ? 2 : 1) * (doubled ? 2 : 1);
            Amount cash = kind != DailyLoginRewardKind.Cash ? Amount.Zero :
                collected ? State.dailyLoginCashPaid : UntimedNormalIncome() * (quantity * 3600);
            return new DailyLoginReward(kind, quantity, cash);
        }

        public DailyLoginQuote QuoteDailyLogin(int day, DailyLoginMode mode)
        {
            if (!CanUseDailyLogin || State.dailyLoginWeek > DailyLoginWeek || day < 0 || day >= DailyLoginDays)
                return null;
            var status = DailyLoginStatus(day);
            if (!(status == DailyLoginDayState.Today && (mode == DailyLoginMode.Free || mode == DailyLoginMode.Double) ||
                status == DailyLoginDayState.Missed && mode == DailyLoginMode.Recover)) return null;
            var reward = PreviewDailyLogin(day, mode == DailyLoginMode.Double);
            if (reward.Kind == DailyLoginRewardKind.Cash && reward.Cash <= Amount.Zero) return null;
            return new DailyLoginQuote
            {
                owner = owner, session = SessionKey, run = State.runId, today = DailyLoginToday,
                Week = DailyLoginWeek, Day = day, Mode = mode, Reward = reward,
                patron = PatronEligible(reward.Kind) && BazaarPatronActive
            };
        }

        // The caller must have a verified completion for ad quotes. A quote expires at week rollover.
        public bool ClaimDailyLogin(DailyLoginQuote quote, bool adCompleted = false)
        {
            if (quote == null || !CanUseDailyLogin || quote.owner != owner || quote.session != SessionKey ||
                quote.run != State.runId || quote.Week != DailyLoginWeek || State.dailyLoginWeek > quote.Week ||
                quote.today > DailyLoginToday || DailyLoginStatus(quote.Day) == DailyLoginDayState.Collected ||
                (quote.Mode == DailyLoginMode.Free ? quote.today != DailyLoginToday : !adCompleted))
                return false;

            var reward = quote.Reward;
            double expiry = Math.Max(State.now, State.dailyLoginCashUntil) + reward.Quantity * 3600;
            if (reward.Kind == DailyLoginRewardKind.CashBoost && expiry >= 1e12) return false;
            return Commit(s =>
            {
                if (s.dailyLoginWeek != quote.Week)
                {
                    s.dailyLoginWeek = quote.Week;
                    s.dailyLoginClaims = s.dailyLoginDoubledClaims = s.dailyLoginPatronClaims = 0;
                    s.dailyLoginCashPaid = Amount.Zero;
                }
                int bit = 1 << quote.Day;
                s.dailyLoginClaims |= bit;
                s.dailyLoginRewardsCollected++;
                if (quote.Mode != DailyLoginMode.Free) s.rewardedAdsCompleted++;
                if (quote.Mode == DailyLoginMode.Double) s.dailyLoginDoubledClaims |= bit;
                if (quote.patron) s.dailyLoginPatronClaims |= bit;
                switch (reward.Kind)
                {
                    case DailyLoginRewardKind.KajuKatli: s.kajuKatli += (Natural)reward.Quantity; break;
                    case DailyLoginRewardKind.TalentPulls: s.freeCredits += (Natural)reward.Quantity; break;
                    case DailyLoginRewardKind.CashBoost: s.dailyLoginCashUntil = expiry; break;
                    case DailyLoginRewardKind.Cash: Earn(s, reward.Cash); s.dailyLoginCashPaid = reward.Cash; break;
                }
                return true;
            });
        }

        internal static bool ValidDailyLogin(RedesignState state)
        {
            const int patronDays = (1 << 0) | (1 << 2) | (1 << 4) | (1 << 6);
            return state.dailyLoginWeek >= 0 && state.dailyLoginWeek <= LoginWeekOf(AdDay(1e12)) &&
                (state.dailyLoginClaims & ~AllLoginDays) == 0 &&
                (state.dailyLoginWeek != 0 || state.dailyLoginClaims == 0) &&
                (state.dailyLoginDoubledClaims & ~state.dailyLoginClaims) == 0 &&
                (state.dailyLoginPatronClaims & ~(state.dailyLoginClaims & patronDays)) == 0 &&
                state.dailyLoginCashPaid.Valid &&
                ((state.dailyLoginClaims & (1 << Saturday)) != 0) == (state.dailyLoginCashPaid > Amount.Zero);
        }
    }
}
