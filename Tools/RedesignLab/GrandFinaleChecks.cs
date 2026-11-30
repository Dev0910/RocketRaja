using System.Text.Json;
using System.Text.Json.Nodes;
using RocketRaja.Core;

static partial class Program
{
    static void GrandFinaleChecks(RedesignCatalog catalog)
    {
        var starting = RedesignState.Fresh();
        RedesignState saved = null;
        var engine = new RedesignEngine(catalog, starting, next => saved = Clone(next));
        Check(engine.GrandFinaleIntroPending && engine.AcknowledgeGrandFinaleIntro() &&
            saved.finaleIntroSeen && !engine.AcknowledgeGrandFinaleIntro(), "The opening is acknowledged once.");
        Check(!new RedesignEngine(catalog, saved, _ => { }).GrandFinaleIntroPending,
            "The opening stays acknowledged after reload.");

        var old = JsonSerializer.SerializeToNode(starting, Json).AsObject();
        old.Remove("finaleIntroSeen");
        old.Remove("grandFinaleLit");
        var older = old.Deserialize<RedesignState>(Json);
        older.tutorial.presented = 1;
        var existing = new RedesignEngine(catalog, older, _ => { });
        Check(!existing.GrandFinaleIntroPending && !existing.CanLightGrandFinale,
            "Older saves with an introduced tutorial can continue directly.");

        var last = RedesignState.Fresh();
        last.completedPrestiges = last.fame = RedesignEngine.FinaleDistrictPrestiges;
        last.secondPrestigeGift = true;
        last.target = ProgressionNumbers.RunTarget(last.completedPrestiges, last.fame);
        var finale = new RedesignEngine(catalog, last, next => saved = Clone(next));
        Check(finale.GrandFinaleReached && !finale.LightGrandFinale(), "Reaching the district alone leaves the finale locked.");
        finale.State.eligibleEarnings = finale.State.target;
        Check(finale.CanLightGrandFinale && finale.LightGrandFinale() && !finale.LightGrandFinale() &&
            saved.grandFinaleLit && saved.completedPrestiges.Value == RedesignEngine.FinaleDistrictPrestiges,
            "The sales target unlocks the finale and its title exactly once without prestige.");
        Check(new RedesignEngine(catalog, saved, _ => { }).State.grandFinaleLit,
            "The title survives reload.");

        last.completedPrestiges += (Natural)1;
        last.fame += (Natural)1;
        last.target = ProgressionNumbers.RunTarget(last.completedPrestiges, last.fame);
        var beyond = new RedesignEngine(catalog, last, _ => { });
        Check(beyond.CanLightGrandFinale, "Earlier prestige beyond the final district also qualifies.");
    }
}
