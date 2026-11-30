using RocketRaja.Core;

static partial class Program
{
    static void StallNamingChecks(RedesignCatalog catalog)
    {
        var state = RedesignState.Fresh(100);
        RedesignState saved = null;
        var engine = new RedesignEngine(catalog, state, next => saved = Clone(next));
        Check(!engine.PostTutorialNamingPending && !engine.DeferStoreName(), "Stall naming waits for the tutorial");
        Check(engine.SkipTutorial() && engine.PostTutorialNamingPending, "Skipping the tutorial enables stall naming");
        Check(engine.DeferStoreName() && saved.storeNamePromptHandled && saved.storeName == "",
            "Later saves the naming choice without assigning a name");
        var restored = new RedesignEngine(catalog, saved, _ => { });
        Check(!restored.PostTutorialNamingPending && !restored.DeferStoreName(), "Later survives restart");
        Check(restored.ReplayTutorial() && restored.SkipTutorial() && !restored.PostTutorialNamingPending,
            "Replaying the tutorial preserves the naming choice");

        state = RedesignState.Fresh(100);
        state.products[0] = 1;
        state.manualTaps = 500;
        state.tutorial.progress = TutorialProgress.TrainingDone | TutorialProgress.ProductDone | TutorialProgress.UpgradeDone;
        state.tutorial.note = TutorialNote.None;
        state.eligibleEarnings = state.target;
        engine = new RedesignEngine(catalog, state, next => saved = Clone(next));
        const string achievement = "taps-100";
        Check(engine.PreviewPrestige().Eligible && engine.NextTutorialOffer() == TutorialNote.Achievement &&
            !engine.CanOfferRocketCourier && !engine.CanStartBazaarPatron,
            "Onboarding prioritizes the first achievement even if Prestige is already available");
        Check(engine.ClaimAchievement(achievement) && !engine.TutorialActive && engine.PostTutorialNamingPending &&
            saved.tutorial.Has(TutorialProgress.AchievementDone) && saved.claimedAchievements.Contains(achievement),
            "The first saved achievement completes onboarding and enables naming in the same transaction");
        Check(engine.NextTutorialOffer() == TutorialNote.None && engine.CanOfferRocketCourier && engine.CanStartBazaarPatron,
            "The visitors unlock on stocked stalls while the naming prompt has priority over the Prestige tip");
        Check(!engine.SetStoreName("   ") && engine.PostTutorialNamingPending, "Invalid names keep the prompt pending");
        Check(engine.SetStoreName("Festival Lane") && saved.storeNamePromptHandled && saved.storeName == "Festival Lane",
            "Save persists the stall name and completes the prompt");
        Check(!new RedesignEngine(catalog, saved, _ => { }).PostTutorialNamingPending, "A saved name suppresses the prompt after restart");
        Check(engine.OfferTutorial(TutorialNote.Prestige) && !engine.TutorialActive &&
            engine.PresentTutorial(engine.State.tutorial.serial) && engine.DismissTutorialNote(engine.State.tutorial.serial) &&
            engine.NextTutorialOffer() == TutorialNote.None && engine.State.completedPrestiges.IsZero,
            "The separate first-Prestige review tip can be dismissed once without resetting the stall");

        var failedClaim = new RedesignEngine(catalog, state, _ => throw new System.IO.IOException("disk unavailable"));
        var claimLifecycle = new RedesignLifecycle(failedClaim);
        Check(!claimLifecycle.Run(e => e.ClaimAchievement(achievement)) && failedClaim.TutorialActive &&
            !failedClaim.PostTutorialNamingPending && !RedesignAchievements.Claimed(failedClaim.State, achievement),
            "An unsuccessful achievement save leaves the tutorial active and the reward unclaimed");

        var old = state.Copy();
        old.claimedAchievements = new() { achievement };
        old.tutorial.progress |= TutorialProgress.AchievementDone;
        old.tutorial.Show(TutorialNote.AchievementResult);
        var upgraded = new RedesignEngine(catalog, old, _ => { });
        Check(!upgraded.TutorialActive && upgraded.PostTutorialNamingPending && upgraded.State.tutorial.VisibleNote == TutorialNote.None,
            "A previously saved achievement completes onboarding without reviving the old result tip");

        old.tutorial.progress = TutorialProgress.CardExplained;
        Check(new RedesignEngine(catalog, old, _ => { }).PostTutorialNamingPending,
            "Older profiles that reached the final Talent tip retain their naming eligibility");

        state = RedesignState.Fresh(100);
        state.tutorial.version = 0;
        Check(!new RedesignEngine(catalog, state, _ => { }).PostTutorialNamingPending,
            "Profiles predating the tutorial keep manual naming");

        state = RedesignState.Fresh(100);
        state.tutorial.skipped = true;
        engine = new RedesignEngine(catalog, state, _ => throw new System.IO.IOException("disk unavailable"));
        var lifecycle = new RedesignLifecycle(engine);
        Check(!lifecycle.Run(e => e.DeferStoreName()) && lifecycle.LastSaveException is System.IO.IOException,
            "Later enters the existing save recovery flow if saving fails");
        Check(engine.PostTutorialNamingPending, "A failed save preserves the pending prompt");
    }
}
