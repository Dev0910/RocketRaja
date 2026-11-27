namespace RocketRaja.Core
{
    public enum RocketCourierReward { Cash, KajuKatli }

    public sealed class RocketCourierQuote
    {
        internal string owner, session, run;
        internal int generation;
        public Amount Cash { get; internal set; }
        public bool Free { get; internal set; }
    }

    public sealed partial class RedesignEngine
    {
        public const int RocketCourierSalesSeconds = 30 * 60;
        public const int RocketCourierKajuKatli = 20;

        public bool CanOfferRocketCourier => MutationAllowed() && !State.HasPremium &&
            State.products[0] > 0 && !TutorialActive && !State.reveal.pending &&
            State.rocketCourierGrants < int.MaxValue;

        public RocketCourierQuote QuoteRocketCourier(bool free)
        {
            if (!CanOfferRocketCourier) return null;
            Amount cash = UntimedNormalIncome() * RocketCourierSalesSeconds;
            if (cash <= Amount.Zero) return null;
            return new RocketCourierQuote
            {
                owner = owner, session = SessionKey, run = State.runId,
                generation = State.rocketCourierGrants, Cash = cash, Free = free
            };
        }

        public bool GrantRocketCourier(RocketCourierQuote quote, RocketCourierReward reward, bool adCompleted)
        {
            if (quote == null || (!quote.Free && !adCompleted) ||
                !CanOfferRocketCourier || quote.owner != owner || quote.session != SessionKey ||
                quote.run != State.runId || quote.generation != State.rocketCourierGrants ||
                (reward != RocketCourierReward.Cash && reward != RocketCourierReward.KajuKatli))
                return false;

            return Commit(s =>
            {
                if (reward == RocketCourierReward.Cash) Earn(s, quote.Cash);
                else s.kajuKatli += (Natural)RocketCourierKajuKatli;
                s.rocketCourierGrants++;
                if (adCompleted) s.rewardedAdsCompleted++;
                return true;
            });
        }
    }
}
