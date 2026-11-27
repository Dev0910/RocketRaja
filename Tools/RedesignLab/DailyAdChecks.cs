using System.Text.Json;
using System.Text.Json.Nodes;
using RocketRaja.Core;

static partial class Program
{
    static void DailyAdChecks(RedesignCatalog data)
    {
        var state = RedesignState.Fresh(86390);
        var engine = new RedesignEngine(data, state, _ => { });
        Check(!engine.CanWatchDailyAd(DailyAdReward.Parcel) && !engine.CanWatchDailyAd(DailyAdReward.Talent),
            "An empty shop cannot claim the parcel and Talent starts locked");
        var beforePrestige = RedesignState.Fresh();
        beforePrestige.freeCredits = 1;
        beforePrestige.kajuKatli = 100;
        bool failPaidSave = false;
        var prePrestige = new RedesignEngine(data, beforePrestige, _ =>
        {
            if (failPaidSave) throw new IOException("Test paid-draw save failure");
        });
        Check(prePrestige.Draw(prePrestige.QuoteDraw(true)) && prePrestige.DismissReveal(prePrestige.State.reveal.operationId) &&
            !prePrestige.DailyTalentAdUnlocked, "A free pull leaves the daily Talent ad locked");
        var paid = prePrestige.QuoteDraw(false);
        failPaidSave = true;
        try { prePrestige.Draw(paid); }
        catch (IOException) { }
        Check(!prePrestige.DailyTalentAdUnlocked && prePrestige.State.kajuKatli.Value == 100,
            "A failed paid pull saves neither the unlock nor the KK charge");
        failPaidSave = false;
        Check(prePrestige.Draw(paid) && prePrestige.DailyTalentAdUnlocked &&
            !prePrestige.CanWatchDailyAd(DailyAdReward.Talent) &&
            prePrestige.DismissReveal(prePrestige.State.reveal.operationId) && prePrestige.CanWatchDailyAd(DailyAdReward.Talent),
            "A successful paid pull unlocks the daily ad before Prestige, once its reveal is dismissed");

        var legacyPaid = Clone(prePrestige.State);
        legacyPaid.paidTalentDraw = false;
        legacyPaid.freeCredits = 1;
        var recoveredUnlock = new RedesignEngine(data, legacyPaid, _ => { });
        Check(recoveredUnlock.DailyTalentAdUnlocked && recoveredUnlock.Draw(recoveredUnlock.QuoteDraw(true)) &&
            new RedesignEngine(data, Clone(recoveredUnlock.State), _ => { }).DailyTalentAdUnlocked,
            "An older save with a paid reveal retains its unlock after a later free draw and reload");

        var batchState = RedesignState.Fresh();
        batchState.kajuKatli = 400;
        var batch = new RedesignEngine(data, batchState, _ => { });
        Check(batch.DrawFive(batch.QuoteDrawFive()) && batch.State.paidTalentDraw &&
            batch.DismissReveal(batch.State.reveal.operationId) && batch.CanWatchDailyAd(DailyAdReward.Talent),
            "A KK-funded batch also qualifies before Prestige");
        state.products[0] = 10;
        state.completedPrestiges = state.fame = 1;
        state.target = ProgressionNumbers.RunTarget(state.completedPrestiges, state.fame);
        state.kajuKatli = 200;
        state.freeCredits = 3;
        RedesignState saved = null;
        var draws = new DailyAdRandom();
        var failSave = false;
        engine = new RedesignEngine(data, state, s =>
        {
            if (failSave) throw new IOException("Test save failure");
            saved = Clone(s);
        }, draws);
        var ordinary = engine.NormalIncome();
        engine.State.shopProfitUntil = engine.State.now + 72;
        var quote = engine.QuoteDailyAd(DailyAdReward.Parcel);
        var duplicate = engine.QuoteDailyAd(DailyAdReward.Parcel);
        Check(Math.Abs(Amount.Ratio(quote.Cash, ordinary * 900) - 1) < 1e-9,
            "The parcel quotes exactly 15 minutes of sales before temporary cash boosts");
        var cash = engine.State.cash;
        Check(engine.GrantDailyAd(quote) && engine.State.cash.CompareTo(cash + quote.Cash) == 0 &&
            engine.State.eligibleEarnings.CompareTo(quote.Cash) == 0 && !engine.GrantDailyAd(duplicate),
            "One verified parcel grants the quoted cash and consumes its daily slot");
        var talent = engine.QuoteDailyAd(DailyAdReward.Talent);
        Check(talent != null && engine.DailyAdClaimed(DailyAdReward.Parcel),
            "Shop and Talent each have a separate daily slot");

        failSave = true;
        try { engine.GrantDailyAd(talent); }
        catch (IOException) { }
        int selections = draws.Calls;
        Check(selections > 0 && engine.State.dailyTalentDay == 0 && !engine.State.reveal.pending && engine.State.rewardedAdsCompleted == 1,
            "A failed Talent save publishes neither a card nor a spent slot");
        failSave = false;
        Check(engine.GrantDailyAd(talent) && draws.Calls == selections &&
            engine.State.cardLevels.Sum(x => (int)x.Value) == 1 &&
            engine.State.freeCredits.Value == 3 && engine.State.kajuKatli.Value == 200 &&
            engine.State.reveal.payment == RedesignEngine.DailyAdPayment && engine.State.reveal.pending,
            "The Talent retry keeps its roll and reveals exactly one card without spending draws or Kaju Katli");
        engine = new RedesignEngine(data, saved, s => saved = Clone(s));
        Check(engine.State.reveal.pending && engine.State.rewardedAdsCompleted == 2 && !engine.CanWatchDailyAd(DailyAdReward.Talent) &&
            !engine.CanWatchDailyAd(DailyAdReward.Parcel), "Reload restores both daily claims and the saved card reveal");
        Check(engine.DismissReveal(engine.State.reveal.operationId), "The standard reveal dismissal handles the ad card");
        engine.Advance(9);
        Check(!engine.CanWatchDailyAd(DailyAdReward.Parcel), "The daily slot remains used just before midnight UTC");
        engine.Advance(1);
        Check(engine.CanWatchDailyAd(DailyAdReward.Parcel) && engine.CanWatchDailyAd(DailyAdReward.Talent),
            "Both slots become available on the next UTC day");
        var overnight = engine.QuoteDailyAd(DailyAdReward.Parcel);
        engine.Advance(86400);
        Check(engine.GrantDailyAd(overnight) && engine.CanWatchDailyAd(DailyAdReward.Parcel) &&
            !engine.GrantDailyAd(overnight), "An ad crossing midnight consumes its start-day slot exactly once");
        var newAd = engine.QuoteDailyAd(DailyAdReward.Talent);
        engine.SessionKey = "different-session";
        Check(!engine.GrantDailyAd(newAd), "A completion from a different session cannot grant a card");

        var legacy = JsonSerializer.SerializeToNode(state, Json).AsObject();
        legacy.Remove("dailyParcelDay");
        legacy.Remove("dailyTalentDay");
        var loaded = legacy.Deserialize<RedesignState>(Json);
        Check(loaded.Valid(data) && loaded.dailyParcelDay == 0 && loaded.dailyTalentDay == 0,
            "Saves from before daily offers start with both slots unused");
    }

    sealed class DailyAdRandom : IDrawRandom
    {
        public int Calls { get; private set; }
        public int Next(int exclusiveMaximum) { Calls++; return Calls % exclusiveMaximum; }
    }
}
