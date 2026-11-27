using System;

namespace RocketRaja.Core
{
    public sealed partial class RedesignEngine
    {
        public const double BazaarPatronSeconds = 2 * 60 * 60;

        public bool BazaarPatronActive => State.bazaarPatronUntil > State.now;
        public int BazaarPatronRewardMultiplier => BazaarPatronActive ? 2 : 1;
        public bool CanStartBazaarPatron => MutationAllowed() && !State.HasPremium &&
            State.products[0] > 0 && !TutorialActive && !ShopProfitActive && !BazaarPatronActive &&
            State.bazaarPatronGrants < int.MaxValue && State.now + BazaarPatronSeconds < 1e12;

        public bool GrantBazaarPatron(int expectedGeneration) => GrantBazaarPatron(expectedGeneration, adCompleted: true);
        public bool ClaimFreeBazaarPatron(int expectedGeneration) => GrantBazaarPatron(expectedGeneration, adCompleted: false);

        // The presenter checks the offer type. The saved generation rejects duplicate grants.
        bool GrantBazaarPatron(int expectedGeneration, bool adCompleted)
        {
            if (!CanStartBazaarPatron || State.bazaarPatronGrants != expectedGeneration) return false;
            return Commit(s =>
            {
                s.bazaarPatronUntil = s.now + BazaarPatronSeconds;
                s.bazaarPatronGrants++;
                if (adCompleted) s.rewardedAdsCompleted++;
                return true;
            });
        }

        static double NonPatronCashUntil(RedesignState state) => Math.Max(state.shopProfitUntil, state.dailyLoginCashUntil);
        static double TimedCashUntil(RedesignState state) => Math.Max(NonPatronCashUntil(state), state.bazaarPatronUntil);
        static double TimedCashMultiplier(RedesignState state) => TimedCashUntil(state) > state.now ? 2 : 1;
    }
}
