using System;

namespace RocketRaja.Core
{
    public enum DailyAdReward { Parcel, Talent }

    public sealed class DailyAdQuote
    {
        internal string owner, session, run, operationId;
        internal int selectedCard = -1;
        public int Day { get; internal set; }
        public DailyAdReward Reward { get; internal set; }
        public Amount Cash { get; internal set; }
    }

    public sealed partial class RedesignEngine
    {
        const int SecondsPerDay = 86400;
        public const int DailyParcelSalesSeconds = 15 * 60;
        internal const string DailyAdPayment = "daily-ad";

        public int DailyAdDay => AdDay(State.now);
        static int AdDay(double seconds) => 1 + (int)(seconds / SecondsPerDay);
        internal static bool ValidDailyAdDay(int day) => day >= 0 && day <= AdDay(1e12);
        public Amount DailyParcelCash => UntimedNormalIncome() * DailyParcelSalesSeconds;
        int ClaimedAdDay(DailyAdReward reward) => reward == DailyAdReward.Parcel ? State.dailyParcelDay : State.dailyTalentDay;
        public bool DailyAdClaimed(DailyAdReward reward) => ClaimedAdDay(reward) >= DailyAdDay;
        public bool DailyTalentAdUnlocked => !State.HasPremium &&
            (!State.completedPrestiges.IsZero || State.HasPaidTalentDraw);

        bool CanSettleDailyAd(DailyAdReward reward) => MutationAllowed() && !State.HasPremium &&
            !State.reveal.pending && (reward == DailyAdReward.Parcel ||
            reward == DailyAdReward.Talent && DailyTalentAdUnlocked && !State.requiresDrawReconciliation);

        public bool CanWatchDailyAd(DailyAdReward reward) => !DailyAdClaimed(reward) && CanSettleDailyAd(reward) &&
            (reward != DailyAdReward.Parcel || State.products[0] > 0);

        public DailyAdQuote QuoteDailyAd(DailyAdReward reward)
        {
            if (!CanWatchDailyAd(reward)) return null;
            Amount cash = reward == DailyAdReward.Parcel ? DailyParcelCash : Amount.Zero;
            if (reward == DailyAdReward.Parcel && cash <= Amount.Zero) return null;
            return new DailyAdQuote
            {
                owner = owner, session = SessionKey, run = State.runId, Day = DailyAdDay,
                Reward = reward, Cash = cash, operationId = Guid.NewGuid().ToString("N")
            };
        }

        // The claim belongs to the UTC day on which the confirmed ad began.
        public bool GrantDailyAd(DailyAdQuote quote)
        {
            if (quote == null || quote.owner != owner || quote.session != SessionKey || quote.run != State.runId ||
                !CanSettleDailyAd(quote.Reward) || quote.Day > DailyAdDay || ClaimedAdDay(quote.Reward) >= quote.Day)
                return false;

            if (quote.Reward == DailyAdReward.Talent && quote.selectedCard < 0)
                quote.selectedCard = TalentDrawPool.Select(Data, random);
            return Commit(s =>
            {
                if (quote.Reward == DailyAdReward.Parcel)
                {
                    s.dailyParcelDay = quote.Day;
                    Earn(s, quote.Cash);
                }
                else
                {
                    s.dailyTalentDay = quote.Day;
                    RecordSingleTalentDraw(s, quote.selectedCard, quote.operationId, DailyAdPayment);
                }
                s.rewardedAdsCompleted++;
                return true;
            });
        }
    }
}
