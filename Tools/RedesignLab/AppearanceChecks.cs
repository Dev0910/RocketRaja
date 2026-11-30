using RocketRaja.Core;

static partial class Program
{
    static void AppearanceChecks(RedesignCatalog data)
    {
        int[] milestones = { 1, 50, 100, 200, 300, 400, 500, 600, 700, 800 };
        for (int product = 0; product < 8; product++)
        {
            var state = RedesignState.Fresh(); var engine = new RedesignEngine(data, state, _ => throw new Exception("Appearance must not save"));
            Check(engine.ProductAppearance(product) == -1, "Unowned family has no owned display " + product);
            for (int tier = 0; tier < milestones.Length; tier++)
            {
                state.products[product] = milestones[tier] - 1;
                engine = new RedesignEngine(data, state, _ => throw new Exception("Appearance must not save"));
                Check(engine.ProductAppearance(product) == tier - 1, "The next look stays locked below its level " + product + "/" + tier);
                state.products[product]++;
                engine = new RedesignEngine(data, state, _ => throw new Exception("Appearance must not save"));
                Check(engine.ProductAppearance(product) == tier, "Reaching the product level selects the exact look " + product + "/" + tier);
            }
            state.products[product] = 1;
            var signature = data.AppearanceUpgrade(product, 1);
            state.upgrades.Add(signature);
            state.everPurchased.Add(signature);
            engine = new RedesignEngine(data, state, _ => throw new Exception("Appearance must not save"));
            Check(engine.ProductAppearance(product) == 0, "A cash upgrade cannot skip the next look's level " + product);
        }
        var fresh = RedesignState.Fresh(); fresh.cash = new Amount(1, 12); fresh.eligibleEarnings = fresh.target;
        RedesignState disk = null; var e = new RedesignEngine(data, fresh, s => disk = Clone(s));
        Check(e.BuyLevels(0, 1) && e.ProductAppearance(0) == 0, "The first manual purchase shows the basic display");
        Check(e.BuyLevels(0, 49) && e.ProductAppearance(0) == 1, "A purchase that reaches level 50 changes the display");
        Check(new RedesignEngine(data, disk, _ => { }).ProductAppearance(0) == 1, "Committed display levels survive a real codec round trip");
        Check(e.Prestige(e.PreviewPrestige()) && e.ProductAppearance(0) == -1, "Prestige clears the run's product displays");
        Check(e.BuyLevels(0, 1) && e.ProductAppearance(0) == 0, "First rebuild purchase restores only the basic display");
        Reject(() => e.ProductAppearance(8), "Unknown display family rejected");
    }
}
