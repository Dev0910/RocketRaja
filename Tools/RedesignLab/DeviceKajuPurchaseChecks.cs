using RocketRaja.Core;
using System.Text.Json;

static partial class Program
{
    static async Task DeviceKajuPurchaseChecks(RedesignCatalog catalog)
    {
        const string uid = "anonymous-installation-a";
        string install = new string('a', 32), otherInstall = new string('b', 32);
        var initial = RedesignState.Fresh(1000);
        initial.completedPrestiges = initial.fame = 1;
        initial.target = ProgressionNumbers.RunTarget(1);
        initial.kajuKatli = 220;
        initial.products[0] = 1;
        var root = Path.Combine(Path.GetTempPath(), "RocketRaja-KK-" + Guid.NewGuid().ToString("N"));
        var save = new RedesignSaveStore(Path.Combine(root, "rocket-raja-v2.save"), catalog,
            s => JsonSerializer.Serialize(s, Json), s => JsonSerializer.Deserialize<RedesignState>(s, Json),
            s => JsonSerializer.Deserialize<SaveVersionHeader>(s, Json));
        bool failWrite = false;
        RedesignEngine Load(RedesignState state) => new(catalog, state, next => {
            if (failWrite) throw new IOException("Injected I/O failure");
            save.Save(next);
        }, new SequenceRandom(0, 0));
        DeviceKajuSnapshot Wallet(string revision, string grants, string revoked = "0") => new() {
            uid = uid, revision = revision, grants = grants, revoked = revoked
        };

        save.Save(initial);
        var engine = Load(save.Load().state);
        Check(engine.BindDeviceKajuWallet(uid, install) && save.Load().state.schema == DeviceKajuWallet.SaveSchema &&
            engine.State.kajuKatli.Value == 220, "Binding a purchase wallet keeps old earned KK and upgrades the local save");
        Check(!engine.BindDeviceKajuWallet("wrong", install) && !engine.BindDeviceKajuWallet(uid, otherInstall),
            "A live paid wallet cannot silently change UID or installation");

        var owner = new PremiumIdentity(uid, engine.SessionKey);
        var sku = catalog.Packs[0].id;
        var service = new TestPremiumClient {
            verify = (_, _, _) => Task.FromResult(new VerifiedPackGrant { uid = uid, productId = sku, fulfilled = true, granted = 1000, revision = 1 }),
            reconcile = _ => {
                if (!engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("1", "1000"), 1)) throw new IOException("Cache rejected");
                return Task.CompletedTask;
            }
        };
        var coordinator = new PremiumFulfillmentCoordinator(catalog, service, () => owner, () => true);
        int confirmations = 0;
        failWrite = true;
        bool failed = false;
        try { await coordinator.FulfillAsync(owner, sku, "synthetic-token", () => confirmations++); }
        catch (IOException) { failed = true; }
        Check(failed && save.Load().state.kajuKatli.Value == 220 && engine.State.kajuKatli.Value == 220 && confirmations == 0,
            "Verified payment remains pending on a failed disk write");
        failWrite = false;
        engine = Load(save.Load().state);
        Check(await coordinator.FulfillAsync(owner, sku, "synthetic-token", () => {
            Check(save.Load().state.kajuKatli.Value == 1220, "Store confirmation sees the durable device wallet grant");
            confirmations++;
        }) && confirmations == 1, "Pending delivery resumes after restarting with the same token");
        engine = Load(save.Load().state);
        Check(await coordinator.FulfillAsync(owner, sku, "synthetic-token", () => confirmations++) &&
            engine.State.kajuKatli.Value == 1220, "Replayed receipt after a lost confirmation grants no additional currency");
        Check(!engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("0", "0"), 0) &&
            !engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("1", "999"), 0) &&
            !engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("2", "2000"), 3), "Stale, contradictory and older-than-grant snapshots are rejected");

        Check(engine.Draw(engine.QuoteDraw(false)) && engine.State.deviceKajuWallet.remaining.Value == 1000 &&
            engine.DismissReveal(engine.State.reveal.operationId), "A single draw spends earned KK first");
        Check(engine.DrawFive(engine.QuoteDrawFive()) && engine.State.deviceKajuWallet.remaining.Value == 720 &&
            engine.DismissReveal(engine.State.reveal.operationId), "A five-card draw spends combined earned and bought KK atomically");
        Check(engine.BuyShopCash() && engine.BuyShopProfit() && engine.State.deviceKajuWallet.remaining.Value == 470,
            "Both existing Shop offers can spend the purchased share of the same balance");
        Check(engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("2", "1000", "1000"), 0) &&
            engine.State.kajuKatli.IsZero && engine.State.deviceKajuWallet.refundDebt.Value == 530 && engine.State.cardLevels[0].Value == 6,
            "Verified refund removes unspent bought KK, records the shortfall and retains drawn cards");
        Check(engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("3", "2000", "1000"), 0) &&
            engine.State.kajuKatli.Value == 470 && engine.State.deviceKajuWallet.refundDebt.IsZero,
            "A later verified purchase first offsets the refund shortfall");

        var ready = engine.State.Copy();
        ready.eligibleEarnings = ready.target;
        engine = Load(ready);
        Check(engine.Prestige(engine.PreviewPrestige()) && engine.State.kajuKatli.Value == 570 &&
            engine.State.deviceKajuWallet.remaining.Value == 470, "Prestige retains paid KK and grants its earned KK separately");
        var copied = engine.State.Copy();
        Check(engine.DiscardCopiedDeviceKajuWallet(install) && engine.State.kajuKatli.Value == 570,
            "The original installation keeps all unspent currency");
        Check(engine.DiscardCopiedDeviceKajuWallet(otherInstall) && save.Load().state.deviceKajuWallet == null &&
            engine.State.kajuKatli.Value == 100 && engine.State.completedPrestiges.Value == 2 && engine.State.cardLevels[0].Value == 6 &&
            engine.State.schema == DeviceKajuWallet.SaveSchema, "A copied save loses only unspent paid KK and keeps its progress and earned gift");
        Check(!engine.ApplyDeviceKajuSnapshot(uid, install, Wallet("3", "2000", "1000"), 0) &&
            engine.BindDeviceKajuWallet("another-guest", otherInstall) && engine.State.kajuKatli.Value == 100,
            "Copied save cannot settle the old wallet and may establish a fresh one");
        copied.revision = engine.State.revision + (Natural)1;
        Reject(() => save.Save(copied), "An older install binding cannot overwrite the new device wallet");
        initial.revision = engine.State.revision + (Natural)1;
        Reject(() => save.Save(initial), "A schema-2 snapshot cannot replace the device wallet save");
    }
}
