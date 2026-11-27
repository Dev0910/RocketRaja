using System.Text.Json;
using System.Text.Json.Nodes;
using RocketRaja.Core;

static partial class Program
{
    static void BazaarPatronChecks(RedesignCatalog catalog)
    {
        RedesignState Stocked(bool skills = false)
        {
            var state = RedesignState.Fresh(1000);
            state.tutorial.skipped = true;
            state.products[0] = 1;
            state.kajuKatli = 300;
            if (skills)
                foreach (var key in RedesignCatalog.SkillKeys)
                {
                    string unlock = "SK-" + key + "-P-01";
                    state.upgrades.Add(unlock);
                    state.everPurchased.Add(unlock);
                }
            return state;
        }
        RedesignEngine Engine(RedesignState state) => new RedesignEngine(catalog, state, _ => { });

        var opening = RedesignState.Fresh(1000);
        Check(!Engine(opening).CanStartBazaarPatron, "Bazaar Patron waits until the first shelf is stocked");
        opening.products[0] = 1;
        Check(!Engine(opening).CanStartBazaarPatron, "Bazaar Patron waits for onboarding to finish");
        var blocked = Stocked();
        blocked.shopProfitUntil = blocked.now + 86400;
        Check(!Engine(blocked).GrantBazaarPatron(0), "A paid boost suppresses the visiting ad offer");

        RedesignState freeSave = null;
        var free = new RedesignEngine(catalog, Stocked(), s => freeSave = Clone(s));
        Check(free.ClaimFreeBazaarPatron(0) && freeSave.bazaarPatronUntil == 8200 &&
            freeSave.bazaarPatronGrants == 1 && freeSave.rewardedAdsCompleted == 0,
            "Free claim saves the same two-hour boost without advancing ad achievements");
        free.Advance(7201);
        Check(!free.ClaimFreeBazaarPatron(0) && !free.GrantBazaarPatron(0) &&
            free.GrantBazaarPatron(1) && free.State.rewardedAdsCompleted == 1,
            "Free and ad-backed claims share duplicate protection; only the completed ad counts");

        RedesignState persisted = null;
        var e = new RedesignEngine(catalog, Stocked(), s => persisted = Clone(s));
        Amount ordinarySales = e.NormalIncome(), ordinaryTap = e.TapPayout(), dayCash = e.ShopDayCash;
        Amount before = e.State.cash;
        Check(e.GrantBazaarPatron(0) && persisted.bazaarPatronUntil == 8200 && persisted.bazaarPatronGrants == 1
            && Near(before, e.State.cash), "One completed request stores an exact two-hour expiry without an instant cash gift");
        var reloaded = Engine(persisted);
        Check(reloaded.BazaarPatronActive && !reloaded.GrantBazaarPatron(0)
            && Near(reloaded.NormalIncome(), ordinarySales * 2) && Near(reloaded.TapPayout(), ordinaryTap * 2),
            "Reload restores double sales and taps and rejects duplicate completion");
        Check(reloaded.Tap() && Near(reloaded.State.cash - before, ordinaryTap * 2),
            "Manual tap grants double cash once");
        Check(Near(reloaded.ShopDayCash, dayCash), "Buying 24 hours of cash excludes the temporary multiplier");
        reloaded.Advance(7199);
        before = reloaded.State.cash;
        reloaded.Advance(2);
        Check(!reloaded.BazaarPatronActive && Near(reloaded.State.cash - before, ordinarySales * 3),
            "Live accrual splits at the exact visitor expiry");
        Check(!reloaded.GrantBazaarPatron(0) && reloaded.GrantBazaarPatron(1) && !reloaded.GrantBazaarPatron(0),
            "Old completions cannot extend or reactivate a newer boost");

        var overlap = Engine(Stocked());
        Check(overlap.GrantBazaarPatron(0) && overlap.BuyShopProfit() && Near(overlap.NormalIncome(), ordinarySales * 2),
            "Paid and visitor cash boosts cap at 2× together");
        overlap.Advance(7201);
        Check(!overlap.BazaarPatronActive && overlap.ShopProfitActive && Near(overlap.NormalIncome(), ordinarySales * 2),
            "The paid boost keeps its own remaining duration");

        var normalSkills = Engine(Stocked(true));
        var doubleSkills = Engine(Stocked(true));
        Check(doubleSkills.GrantBazaarPatron(0) && normalSkills.ActivateSkill(1) && doubleSkills.ActivateSkill(1),
            "Helping Hands can run during the visitor window");
        normalSkills.Advance(1);
        doubleSkills.Advance(1);
        Check(Near(doubleSkills.State.cash, normalSkills.State.cash * 2) && doubleSkills.State.manualTaps.IsZero,
            "Helping Hands accrues twice the ordinary auto-tap earnings");
        before = doubleSkills.State.cash;
        Amount ordinaryOrder = normalSkills.PreviewSkill(2).orderPayout;
        Check(doubleSkills.ActivateSkill(2) && Near(doubleSkills.State.cash - before, ordinaryOrder * 2),
            "Bulk Order grants twice its ordinary payout");
        Check(normalSkills.ActivateSkill(0) && doubleSkills.ActivateSkill(0)
            && Near(doubleSkills.TapPayout(), normalSkills.TapPayout() * 2),
            "Festival Rush keeps its ordinary tap multiplier alongside the patron");

        var offline = Engine(Stocked());
        Check(offline.GrantBazaarPatron(0), "Start an offline crossover fixture");
        offline.Advance(6600);
        offline.Save();
        before = offline.State.cash;
        Check(offline.ResolveOffline(offline.State.now + 1200) && Near(offline.State.cash - before, ordinarySales * 900)
            && Near(offline.State.offline.bazaarPatronBonus, ordinarySales * 300),
            "Offline earnings boost only credited time inside the two-hour window");
        string receipt = offline.State.offline.id;
        before = offline.State.cash;
        Check(offline.RewardOfflineAd(receipt) && !offline.RewardOfflineAd(receipt) &&
            Near(offline.State.cash - before, ordinarySales * 600),
            "The separate offline ad grants the base portion once without multiplying the Patron bonus");

        var achievementState = Stocked();
        achievementState.products = new[] { 1, 1, 1, 1, 0, 0, 0, 0 };
        var achievement = Engine(achievementState);
        Check(achievement.GrantBazaarPatron(0) && RedesignAchievements.TryGet("products-1", out var offer) &&
            achievement.AchievementReward(offer) == 10, "Achievement preview shows double Kaju Katli");
        Check(achievement.ClaimAchievement("products-1") && !achievement.ClaimAchievement("products-1")
            && achievement.State.kajuKatli.Value == 310, "A boosted achievement grants its doubled reward exactly once");
        achievement.Advance(7200);
        RedesignAchievements.TryGet("products-1", out var claimed);
        Check(Engine(Clone(achievement.State)).AchievementReward(claimed) == 10,
            "A saved claim retains its actual boosted payout after expiry");

        var prestigeState = Stocked();
        prestigeState.completedPrestiges = 1;
        prestigeState.fame = 1;
        prestigeState.target = ProgressionNumbers.RunTarget(prestigeState.completedPrestiges, prestigeState.fame);
        prestigeState.eligibleEarnings = prestigeState.lifetimeEarnings = prestigeState.target * 4;
        var prestige = Engine(prestigeState);
        var normalQuote = prestige.PreviewPrestige();
        prestige.GrantBazaarPatron(0);
        var boostQuote = prestige.PreviewPrestige();
        Check(boostQuote.Fame.Value == normalQuote.Fame.Value * 2 && boostQuote.Credits.Value == normalQuote.Credits.Value * 2
            && Near(boostQuote.NextFameEarnings, normalQuote.NextFameEarnings), "Prestige quote doubles Fame and all free draws at the original thresholds");
        double end = prestige.State.bazaarPatronUntil;
        Check(prestige.Prestige(boostQuote) && prestige.State.fame.Value == 1 + boostQuote.Fame.Value
            && prestige.State.freeCredits.Value == boostQuote.Credits.Value && prestige.State.kajuKatli.Value == 500
            && prestige.State.bazaarPatronUntil == end, "Prestige commits the doubled awards and second gift with the timer intact");
        prestige = Engine(prestigeState);
        prestige.GrantBazaarPatron(0);
        boostQuote = prestige.PreviewPrestige();
        prestige.Advance(7200);
        Check(!prestige.CanCommitPrestige(boostQuote), "An expired boosted prestige quote must be refreshed");

        var oldJson = JsonNode.Parse(JsonSerializer.Serialize(Stocked(), Json)).AsObject();
        oldJson.Remove("bazaarPatronUntil");
        oldJson.Remove("bazaarPatronGrants");
        oldJson.Remove("bazaarPatronAchievementClaims");
        oldJson["offline"].AsObject().Remove("bazaarPatronBonus");
        var oldSave = JsonSerializer.Deserialize<RedesignState>(oldJson.ToJsonString(), Json);
        Check(oldSave.Valid(catalog) && !Engine(oldSave).BazaarPatronActive, "Old saves remain valid with no visitor history");
        bool fail = true;
        var lifecycle = new RedesignLifecycle(new RedesignEngine(catalog, Stocked(), _ =>
        {
            if (fail) throw new IOException("fixture save failure");
        }));
        Check(!lifecycle.Run(x => x.GrantBazaarPatron(0)) && !lifecycle.Engine.BazaarPatronActive
            && lifecycle.Engine.State.bazaarPatronGrants == 0, "Failed save exposes no boost or consumed completion");
        fail = false;
        Check(lifecycle.RetrySave() && lifecycle.Run(x => x.GrantBazaarPatron(0))
            && !lifecycle.Run(x => x.GrantBazaarPatron(0)), "A recovered save commits one confirmed completion");
    }
}
