using RocketRaja.Core;

static partial class Program
{
    static void LeaderboardEarningsChecks(RedesignCatalog catalog)
    {
        var state = RedesignState.Fresh(100);
        state.cash = 1000000;
        state.eligibleEarnings = state.lifetimeEarnings = 1000;
        RedesignState saved = null;
        var engine = new RedesignEngine(catalog, state, next => saved = Clone(next));

        Check(engine.BuyLevels(0, 1) && engine.BuyUpgrade(RedesignEngine.TutorialUpgrade) &&
            saved.lifetimeEarnings.CompareTo(state.lifetimeEarnings) == 0, "Purchases preserve the saved earnings score");
        Check(engine.SkipTutorial(), "Leaderboard earnings fixture has finished onboarding");
        var beforeTap = engine.State.lifetimeEarnings;
        Check(engine.Tap() && engine.Save() && saved.lifetimeEarnings > beforeTap, "Saved earnings include taps");
        var beforeReward = engine.State.lifetimeEarnings;
        var courier = engine.QuoteRocketCourier(true);
        Check(courier != null && engine.GrantRocketCourier(courier, RocketCourierReward.Cash, adCompleted: false) &&
            saved.lifetimeEarnings.CompareTo(beforeReward + courier.Cash) == 0, "Saved earnings include direct cash rewards");

        var beforeOffline = saved.lifetimeEarnings;
        var offlineUtc = engine.State.now + 600;
        Check(engine.ResolveOffline(offlineUtc) && saved.lifetimeEarnings > beforeOffline,
            "Saved earnings include settled offline income");
        var settled = saved.lifetimeEarnings;
        engine.ResolveOffline(offlineUtc);
        Check(saved.lifetimeEarnings.CompareTo(settled) == 0, "Reusing the offline anchor adds no duplicate earnings");

        // The first Prestige target is too large for early tap increments to remain representable.
        state = RedesignState.Fresh(100);
        state.cash = state.eligibleEarnings = state.lifetimeEarnings = state.target * 2;
        engine = new RedesignEngine(catalog, state, next => saved = Clone(next));
        Check(engine.Prestige(engine.PreviewPrestige()) && saved.lifetimeEarnings.CompareTo(state.lifetimeEarnings) == 0,
            "Prestige preserves lifetime earnings and its starting grant adds no earnings");
    }
}
