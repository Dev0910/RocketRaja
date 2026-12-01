namespace RocketRaja.Core
{
    public enum RocketCourierReward { Cash, KajuKatli }

    public sealed class RocketCourierQuote
    {
        internal readonly string owner, session, run;
        internal readonly int generation;
        public RocketCourierReward Reward { get; }
        public Amount Cash { get; }
        public int KajuKatli { get; }
        public bool Free { get; }

        internal RocketCourierQuote(string owner, string session, string run, int generation, bool free,
            RocketCourierReward reward, Amount cash, int kajuKatli)
        {
            this.owner = owner;
            this.session = session;
            this.run = run;
            this.generation = generation;
            Free = free;
            Reward = reward;
            Cash = cash;
            KajuKatli = kajuKatli;
        }
    }

    public sealed partial class RedesignEngine
    {
        public const int RocketCourierSalesSeconds = 30 * 60;
        public const int RocketCourierMinKajuKatli = 5;
        public const int RocketCourierMaxKajuKatli = 35;

        public bool CanOfferRocketCourier => MutationAllowed() && !State.HasPremium &&
            State.products[0] > 0 && !TutorialActive && !State.reveal.pending &&
            State.rocketCourierGrants < int.MaxValue;

        public RocketCourierQuote QuoteRocketCourier()
        {
            if (!CanOfferRocketCourier) return null;
            bool free = random.Next(2) == 0;
            bool isCash = random.Next(2) == 0;
            Amount cash = isCash ? UntimedNormalIncome() * RocketCourierSalesSeconds : Amount.Zero;
            if (isCash && cash <= Amount.Zero) return null;
            int kajuKatli = isCash ? 0 : RocketCourierMinKajuKatli +
                random.Next(RocketCourierMaxKajuKatli - RocketCourierMinKajuKatli + 1);
            return new RocketCourierQuote(owner, SessionKey, State.runId, State.rocketCourierGrants, free,
                isCash ? RocketCourierReward.Cash : RocketCourierReward.KajuKatli, cash, kajuKatli);
        }

        public bool GrantRocketCourier(RocketCourierQuote quote, bool adCompleted)
        {
            if (quote == null || (!quote.Free && !adCompleted) ||
                !CanOfferRocketCourier || quote.owner != owner || quote.session != SessionKey ||
                quote.run != State.runId || quote.generation != State.rocketCourierGrants)
                return false;

            return Commit(s =>
            {
                if (quote.Reward == RocketCourierReward.Cash) Earn(s, quote.Cash);
                else s.kajuKatli += (Natural)quote.KajuKatli;
                s.rocketCourierGrants++;
                if (!quote.Free) s.rewardedAdsCompleted++;
                return true;
            });
        }
    }
}
