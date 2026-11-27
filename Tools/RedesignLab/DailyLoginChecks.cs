using System.IO;
using RocketRaja.Core;

static partial class Program
{
    static void DailyLoginChecks(RedesignCatalog catalog)
    {
        const int Day = 86400, Monday = 4 * Day;
        var state = RedesignState.Fresh(Monday + 2 * Day);
        state.tutorial.skipped = true;
        state.products[0] = 10;
        var engine = new RedesignEngine(catalog, state, _ => { });
        Check(engine.DailyLoginToday == 2 && engine.DailyLoginStatus(0) == DailyLoginDayState.Missed &&
            engine.DailyLoginStatus(2) == DailyLoginDayState.Today && engine.DailyLoginStatus(3) == DailyLoginDayState.Upcoming,
            "UTC week identifies today's free and past recovery slots");
        Check(engine.QuoteDailyLogin(0, DailyLoginMode.Free) == null &&
            engine.QuoteDailyLogin(3, DailyLoginMode.Double) == null &&
            engine.QuoteDailyLogin(2, DailyLoginMode.Recover) == null,
            "Past free, future and invalid recovery modes are rejected");
        var ad = engine.QuoteDailyLogin(2, DailyLoginMode.Double);
        var free = engine.QuoteDailyLogin(2, DailyLoginMode.Free);
        Check(ad.Reward.Quantity == 20 && !engine.ClaimDailyLogin(ad) &&
            engine.ClaimDailyLogin(ad, true) && !engine.ClaimDailyLogin(free) && !engine.ClaimDailyLogin(ad, true) &&
            engine.State.kajuKatli.Value == 20 && engine.PreviewDailyLogin(2).Quantity == 20,
            "Provider completion grants one doubled receipt and consumes both Wednesday options");
        Amount ordinary = engine.NormalIncome();
        var missed = engine.QuoteDailyLogin(1, DailyLoginMode.Recover);
        Check(missed.Reward.Quantity == 1 && engine.ClaimDailyLogin(missed, true) &&
            engine.State.dailyLoginCashUntil - engine.State.now == 3600,
            "Missed Tuesday recovery grants one hour of double cash");
        Check(engine.GrantBazaarPatron(0) && Near(engine.NormalIncome(), ordinary * 2),
            "Calendar and Patron cash boosts share a 2× cap");
        engine.Advance(Day);
        var thursday = engine.QuoteDailyLogin(3, DailyLoginMode.Double);
        Check(thursday.Reward.Quantity == 2 && engine.ClaimDailyLogin(thursday, true) &&
            engine.State.dailyLoginCashUntil - engine.State.now == 7200,
            "Thursday ad doubles the duration while the earnings multiplier stays 2×");

        engine.Advance(2 * Day);
        engine.State.shopProfitUntil = engine.State.now + 7200;
        var saturday = engine.QuoteDailyLogin(5, DailyLoginMode.Double);
        var before = engine.State.cash;
        Check(saturday.Reward.Quantity == 8 && Near(saturday.Reward.Cash, ordinary * (8 * 3600)) &&
            engine.ClaimDailyLogin(saturday, true) && Near(engine.State.cash - before, saturday.Reward.Cash) &&
            Near(engine.PreviewDailyLogin(5).Cash, saturday.Reward.Cash),
            "Saturday ad settles and remembers eight hours of unboosted sales");
        engine.Advance(Day);
        var sunday = engine.QuoteDailyLogin(6, DailyLoginMode.Double);
        Check(engine.ClaimDailyLogin(sunday, true) && engine.State.freeCredits.Value == 2,
            "Sunday ad adds two stored Talent credits");
        var stale = engine.QuoteDailyLogin(0, DailyLoginMode.Recover);
        var loaded = new RedesignEngine(catalog, Clone(engine.State), _ => { });
        Check(loaded.DailyLoginStatus(6) == DailyLoginDayState.Collected &&
            loaded.DailyLoginStatus(5) == DailyLoginDayState.Collected,
            "Claimed rewards survive a save round-trip");
        engine.Advance(Day);
        Check(engine.DailyLoginToday == 0 && engine.DailyLoginStatus(0) == DailyLoginDayState.Today &&
            !engine.ClaimDailyLogin(stale, true) && engine.State.freeCredits.Value == 2,
            "Monday expires the previous-week offer and preserves earned credits");
        Check(engine.ClaimDailyLogin(engine.QuoteDailyLogin(0, DailyLoginMode.Free)) &&
            engine.State.dailyLoginClaims == 1 && engine.State.dailyLoginCashPaid.CompareTo(Amount.Zero) == 0,
            "New-week claim starts a new ledger");
        Check(engine.State.dailyLoginRewardsCollected == 6 && engine.State.rewardedAdsCompleted == 6 &&
            loaded.State.dailyLoginRewardsCollected == 5 && loaded.State.rewardedAdsCompleted == 6,
            "Weekly reset keeps lifetime progress. A regular claim counts as a login reward and a verified ad counts once.");

        var blocked = RedesignState.Fresh(Monday + 5 * Day);
        var empty = new RedesignEngine(catalog, blocked, _ => { });
        Check(empty.QuoteDailyLogin(5, DailyLoginMode.Free) == null, "An empty shop cannot claim a zero-cash payout");
        var failed = new RedesignEngine(catalog, state, _ => throw new IOException("failed save"));
        try { failed.ClaimDailyLogin(failed.QuoteDailyLogin(2, DailyLoginMode.Double), true); }
        catch (IOException) { }
        Check(failed.State.dailyLoginClaims == 0 && failed.State.kajuKatli.IsZero,
            "Failed save publishes neither the receipt nor the reward");
    }
}
