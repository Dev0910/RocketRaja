using System.Text.Json;
using System.Text.Json.Nodes;
using RocketRaja.Core;

static partial class Program
{
    static void RocketCourierChecks(RedesignCatalog catalog)
    {
        var state = RedesignState.Fresh(1000);
        Check(new RedesignEngine(catalog, state, _ => { }).QuoteRocketCourier(true) == null,
            "Rocket Courier waits for a stocked shop");
        state.products[0] = 10;
        Check(new RedesignEngine(catalog, state, _ => { }).QuoteRocketCourier(true) == null,
            "Rocket Courier waits until onboarding ends");
        state.tutorial.skipped = true;
        RedesignState saved = null;
        bool failSave = false;
        var engine = new RedesignEngine(catalog, state, payload =>
        {
            if (failSave) throw new IOException("Courier save fixture");
            saved = Clone(payload);
        });

        Amount earnings = engine.NormalIncome();
        Check(engine.GrantBazaarPatron(0), "Cash boost fixture is active");
        var paid = engine.QuoteRocketCourier(false);
        var duplicate = engine.QuoteRocketCourier(true);
        Check(paid != null && !paid.Free && Near(paid.Cash, earnings * 1800),
            "Courier cash equals 30 minutes of ordinary sales during a timed boost");
        Check(!engine.GrantRocketCourier(paid, RocketCourierReward.Cash, adCompleted: false) &&
            !engine.GrantRocketCourier(paid, (RocketCourierReward)99, adCompleted: true),
            "A paid offer needs an earned ad and a valid reward choice");

        Amount cash = engine.State.cash;
        failSave = true;
        try { engine.GrantRocketCourier(paid, RocketCourierReward.Cash, adCompleted: true); }
        catch (IOException) { }
        Check(Near(engine.State.cash, cash) && engine.State.rocketCourierGrants == 0 &&
            engine.State.rewardedAdsCompleted == 1, "A failed parcel save publishes no reward or receipt");
        failSave = false;
        Check(engine.GrantRocketCourier(paid, RocketCourierReward.Cash, adCompleted: true) &&
            Near(engine.State.cash, cash + paid.Cash) && engine.State.kajuKatli.IsZero &&
            engine.State.rewardedAdsCompleted == 2 && engine.State.rocketCourierGrants == 1 &&
            !engine.GrantRocketCourier(duplicate, RocketCourierReward.KajuKatli, adCompleted: false),
            "Retry awards only quoted cash, counts one ad and retires all quotes for the visit");

        var reloaded = new RedesignEngine(catalog, saved, _ => { });
        var free = reloaded.QuoteRocketCourier(true);
        Check(free != null && free.Free && !reloaded.GrantRocketCourier(paid, RocketCourierReward.Cash, adCompleted: true) &&
            reloaded.GrantRocketCourier(free, RocketCourierReward.KajuKatli, adCompleted: false) &&
            Near(reloaded.State.cash, saved.cash) && reloaded.State.kajuKatli.Value == 20 &&
            reloaded.State.rewardedAdsCompleted == 2, "Reload rejects an old quote and a free visit gives exactly 20 KK");
        var stale = reloaded.QuoteRocketCourier(true);
        reloaded.SessionKey = "replacement-session";
        Check(!reloaded.GrantRocketCourier(stale, RocketCourierReward.KajuKatli, adCompleted: false),
            "A session change invalidates an outstanding parcel quote");

        var prior = JsonSerializer.SerializeToNode(state, Json).AsObject();
        prior.Remove("rocketCourierGrants");
        var legacy = new RedesignEngine(catalog, prior.Deserialize<RedesignState>(Json), _ => { });
        Check(legacy.State.rocketCourierGrants == 0 && legacy.QuoteRocketCourier(false) != null,
            "Older saves start with zero courier claims");
    }
}
