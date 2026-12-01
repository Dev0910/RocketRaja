using System.Text.Json;
using System.Text.Json.Nodes;
using RocketRaja.Core;

static partial class Program
{
    static void RocketCourierChecks(RedesignCatalog catalog)
    {
        var state = RedesignState.Fresh(1000);
        Check(new RedesignEngine(catalog, state, _ => { }).QuoteRocketCourier() == null,
            "Rocket Courier waits for a stocked shop");
        state.products[0] = 10;
        Check(new RedesignEngine(catalog, state, _ => { }).QuoteRocketCourier() == null,
            "Rocket Courier waits until onboarding ends");
        state.tutorial.skipped = true;
        RedesignState saved = null;
        bool failSave = false;
        var engine = new RedesignEngine(catalog, state, payload =>
        {
            if (failSave) throw new IOException("Courier save fixture");
            saved = Clone(payload);
        }, new SequenceRandom(1, 0, 0, 0));

        Amount earnings = engine.NormalIncome();
        Check(engine.GrantBazaarPatron(0), "Cash boost fixture is active");
        var paid = engine.QuoteRocketCourier();
        var duplicate = engine.QuoteRocketCourier();
        Check(paid != null && !paid.Free && paid.Reward == RocketCourierReward.Cash &&
            Near(paid.Cash, earnings * 1800) && paid.KajuKatli == 0,
            "Courier cash equals 30 minutes of ordinary sales during a timed boost");
        Check(duplicate != null && duplicate.Free && duplicate.Reward == RocketCourierReward.Cash &&
            !engine.GrantRocketCourier(paid, adCompleted: false),
            "Cash can be free or require an ad, and an unfinished ad grants nothing");

        Amount cash = engine.State.cash;
        failSave = true;
        try { engine.GrantRocketCourier(paid, adCompleted: true); }
        catch (IOException) { }
        Check(Near(engine.State.cash, cash) && engine.State.rocketCourierGrants == 0 &&
            engine.State.rewardedAdsCompleted == 1, "A failed parcel save publishes no reward or receipt");
        failSave = false;
        Check(engine.GrantRocketCourier(paid, adCompleted: true) &&
            Near(engine.State.cash, cash + paid.Cash) && engine.State.kajuKatli.IsZero &&
            engine.State.rewardedAdsCompleted == 2 && engine.State.rocketCourierGrants == 1 &&
            !engine.GrantRocketCourier(duplicate, adCompleted: false),
            "Retry awards only quoted cash, counts one ad and retires all quotes for the visit");

        var reloaded = new RedesignEngine(catalog, saved, _ => { }, new SequenceRandom(0, 1, 0, 1, 1, 30));
        var free = reloaded.QuoteRocketCourier();
        Check(free != null && free.Free && free.Reward == RocketCourierReward.KajuKatli && free.KajuKatli == 5 &&
            !reloaded.GrantRocketCourier(paid, adCompleted: true) && reloaded.GrantRocketCourier(free, adCompleted: false) &&
            Near(reloaded.State.cash, saved.cash) && reloaded.State.kajuKatli.Value == 5 &&
            reloaded.State.rewardedAdsCompleted == 2, "Reload rejects an old quote and a free visit can grant the 5 KK minimum");
        var paidKaju = reloaded.QuoteRocketCourier();
        Check(paidKaju != null && !paidKaju.Free && paidKaju.Reward == RocketCourierReward.KajuKatli &&
            paidKaju.KajuKatli == 35 && !reloaded.GrantRocketCourier(paidKaju, adCompleted: false) &&
            reloaded.GrantRocketCourier(paidKaju, adCompleted: true) && reloaded.State.kajuKatli.Value == 40 &&
            reloaded.State.rewardedAdsCompleted == 3, "A paid visit can grant the 35 KK maximum after the ad");
        var stale = reloaded.QuoteRocketCourier();
        reloaded.SessionKey = "replacement-session";
        Check(!reloaded.GrantRocketCourier(stale, adCompleted: false),
            "A session change invalidates an outstanding parcel quote");

        var prior = JsonSerializer.SerializeToNode(state, Json).AsObject();
        prior.Remove("rocketCourierGrants");
        var legacy = new RedesignEngine(catalog, prior.Deserialize<RedesignState>(Json), _ => { });
        Check(legacy.State.rocketCourierGrants == 0 && legacy.QuoteRocketCourier() != null,
            "Older saves start with zero courier claims");
    }
}
