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
        state.tutorial.Show(TutorialNote.CardBenefit);
        engine = new RedesignEngine(catalog, state, next => saved = Clone(next));
        Check(!engine.PostTutorialNamingPending && engine.DismissTutorialNote(state.tutorial.serial) &&
            engine.PostTutorialNamingPending, "Stall naming follows dismissal of the final Talent tip");
        Check(!engine.SetStoreName("   ") && engine.PostTutorialNamingPending, "Invalid names keep the prompt pending");
        Check(engine.SetStoreName("Festival Lane") && saved.storeNamePromptHandled && saved.storeName == "Festival Lane",
            "Save persists the stall name and completes the prompt");
        Check(!new RedesignEngine(catalog, saved, _ => { }).PostTutorialNamingPending, "A saved name suppresses the prompt after restart");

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
