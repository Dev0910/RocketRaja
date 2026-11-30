using System;
using System.Collections.Generic;
using System.Linq;

namespace RocketRaja.Core
{
    [Serializable] public sealed class ClassicDrawResult
    {
        public string cardId;
        public Natural before, after;
        public ClassicDrawResult Copy() => (ClassicDrawResult)MemberwiseClone();
    }
    [Serializable] public sealed class DrawReveal
    {
        public string operationId, cardId, payment;
        public Natural before, after;
        public bool pending;
        // Optional persisted bundle; old single-card saves remain valid.
        public ClassicDrawResult[] batch;
        public int batchIndex;
        public DrawReveal Copy() { var copy = (DrawReveal)MemberwiseClone(); copy.batch = batch?.Select(x => x?.Copy()).ToArray(); return copy; }
        public static DrawReveal Empty() => new DrawReveal { operationId = "", cardId = "", payment = "", before = 0, after = 0 };
    }
    [Serializable] public sealed class OfflineReceipt
    {
        public const double MinimumPopupAbsenceSeconds = 15 * 60;
        public string id;
        public double absence, creditedSeconds, efficiency;
        // Optional on older saves. New receipts freeze the cap used when settling earnings.
        public double capSeconds;
        public Amount amount;
        // Optional on older receipts. Excluded from the separate offline video bonus.
        public Amount bazaarPatronBonus;
        public Amount AdBonus => amount - bazaarPatronBonus;
        public bool pending;
        public bool adRewarded;
        public bool HasPendingPopup => pending && absence >= MinimumPopupAbsenceSeconds;
        public OfflineReceipt Copy() => (OfflineReceipt)MemberwiseClone();
        public static OfflineReceipt Empty() => new OfflineReceipt { id = "", efficiency = .5 };
    }
    [Serializable] public sealed class RedesignState
    {
        // No version/counter/collection initializers: missing mandatory fields must fail validation.
        public int schema;
        public string economy, contentVersion, runId;
        // Optional provenance for explicitly identified disposable-fixture conversion only.
        public string migrationSourceDigest;
        public bool developmentFixture;
        public Natural revision, commandRevision, fame, completedPrestiges, kajuKatli, freeCredits, manualTaps;
        public Natural[] cardLevels;
        public List<string> everPurchased, upgrades;
        // Retained for compatibility with saves and cloud checkpoints from builds with contextual tips.
        public List<string> learnedTopics;
        // Optional for compatibility with existing saves; lifetime rewards survive prestige.
        public List<string> claimedAchievements;
        public List<string> bazaarPatronAchievementClaims;
        // Optional lifetime counters. Older saves start tracking these events at zero.
        public long festivalRushUses, helpingHandsUses, bulkOrderUses, rushHourCombos;
        public long dailyLoginRewardsCollected, rewardedAdsCompleted;
        // Optional: old saves (missing/version zero) never enroll automatically.
        public ShopkeeperTutorialState tutorial;
        public int mostProductsStocked;
        // Optional on older saves. Best minimum level held by all eight products together.
        public int bestProductCollectionLevel;
        public bool secondPrestigeGift, music, sound, reducedMotion, storeNamePromptHandled;
        public bool finaleIntroSeen, grandFinaleLit;
        public bool requiresDrawReconciliation;
        // Schema 2 is local-only. Enabling an authoritative wallet upgrades to schema 3,
        // so older clients cannot interpret server currency as spendable local currency.
        public GuestWalletProvenance guestWallet;
        public PremiumWalletCache premium;
        public DeviceKajuWallet deviceKajuWallet;
        public DevelopmentShopState developmentShop;
        public string storeName, pinnedUpgradeId;
        public int decorationStage, tapLevel;
        public int[] products;
        public Amount cash, eligibleEarnings, lifetimeEarnings, target, departureRate;
        public double now, savedAt, runSeconds;
        // Optional shop fields; older saves default to no active boost or spent gift.
        public double shopProfitUntil;
        public double bazaarPatronUntil;
        public int bazaarPatronGrants, rocketCourierGrants;
        // Zero denotes an unused placement on saves created before daily ads.
        public int dailyParcelDay, dailyTalentDay;
        public bool paidTalentDraw;
        public int dailyLoginWeek, dailyLoginClaims, dailyLoginDoubledClaims, dailyLoginPatronClaims;
        public Amount dailyLoginCashPaid;
        public double dailyLoginCashUntil;
        public bool shopGiftSpent;
        public double nextManualTapAt; // Legacy save field; manual taps no longer have a cooldown.
        public double[] activeUntil, readyAt, nextHandsAt;
        public DrawReveal reveal;
        public OfflineReceipt offline;
        public int UniqueCount => everPurchased.Count;
        public bool HasPremium => schema == 3;
        // Older saves still carry the most recent draw, even after its reveal is dismissed.
        internal bool HasPaidTalentDraw => paidTalentDraw || reveal.payment == "kk";
        public bool HasDevelopmentShop => developmentShop != null && !developmentShop.IsEmpty;
        public bool HasGuestProvenance => guestWallet != null && !string.IsNullOrEmpty(guestWallet.profileId);
        public static RedesignState Fresh(double now = 0)
        {
            var state = new RedesignState {
                schema = 2, economy = RedesignCatalog.EconomyVersion, contentVersion = RedesignCatalog.ContentVersion,
                runId = Guid.NewGuid().ToString("N"), revision = 0, commandRevision = 0, fame = 0, completedPrestiges = 0, kajuKatli = 0, freeCredits = 0, manualTaps = 0,
                cardLevels = Enumerable.Range(0, 28).Select(_ => Natural.Zero).ToArray(),
                everPurchased = new List<string>(), upgrades = new List<string>(), learnedTopics = new List<string>(),
                music = true, sound = true, storeName = "", pinnedUpgradeId = "", products = new int[8], cash = 0,
                target = ProgressionNumbers.RunTarget(0), now = now, savedAt = now, activeUntil = new double[3], readyAt = new double[3], nextHandsAt = new double[3],
                reveal = DrawReveal.Empty(), offline = OfflineReceipt.Empty(), guestWallet = GuestWalletProvenance.Fresh(),
                tutorial = ShopkeeperTutorialState.Fresh()
            };
            return state;
        }
        public RedesignState Copy()
        {
            var s = (RedesignState)MemberwiseClone();
            s.products = (int[])products.Clone(); s.cardLevels = (Natural[])cardLevels.Clone();
            s.everPurchased = new List<string>(everPurchased); s.upgrades = new List<string>(upgrades); s.learnedTopics = new List<string>(learnedTopics);
            s.claimedAchievements = claimedAchievements == null ? null : new List<string>(claimedAchievements);
            s.bazaarPatronAchievementClaims = bazaarPatronAchievementClaims == null
                ? null : new List<string>(bazaarPatronAchievementClaims);
            s.activeUntil = (double[])activeUntil.Clone(); s.readyAt = (double[])readyAt.Clone(); s.nextHandsAt = (double[])nextHandsAt.Clone();
            s.reveal = reveal.Copy(); s.offline = offline.Copy();
            s.guestWallet = guestWallet?.Copy(); s.premium = premium?.Copy();
            s.deviceKajuWallet = deviceKajuWallet?.Copy();
            s.developmentShop = developmentShop?.Copy();
            s.tutorial = tutorial?.Copy();
            return s;
        }
        public bool Valid(RedesignCatalog data)
        {
            bool Time(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0 && v < 1e12;
            bool Times(double[] values) => values != null && values.Length == 3 && values.All(Time);
            bool Ids(List<string> ids) => ids != null && ids.Count <= 1000 && ids.Distinct(StringComparer.Ordinal).Count() == ids.Count && ids.All(id => data.TryUpgrade(id, out _));
            if (schema < 2 || schema > DeviceKajuWallet.SaveSchema || economy != RedesignCatalog.EconomyVersion || contentVersion != RedesignCatalog.ContentVersion || string.IsNullOrEmpty(runId) || runId.Length > 64 ||
                !revision.Valid || !commandRevision.Valid || commandRevision.CompareTo(revision) > 0 || !fame.Valid || !completedPrestiges.Valid || !kajuKatli.Valid || !freeCredits.Valid || !manualTaps.Valid ||
                cardLevels == null || cardLevels.Length != 28 || !cardLevels.All(x => x.Valid) ||
                !Ids(everPurchased) || !Ids(upgrades) || !new HashSet<string>(everPurchased, StringComparer.Ordinal).IsSupersetOf(upgrades) ||
                products == null || products.Length != 8 || products.Any(n => n < 0 || n > Catalog.MaxLevel) || tapLevel < 0 || tapLevel > Catalog.MaxLevel ||
                !cash.Valid || !eligibleEarnings.Valid || !lifetimeEarnings.Valid || !target.Valid || target.mantissa == 0 || !departureRate.Valid ||
                !Time(now) || !Time(savedAt) || !Time(runSeconds) || !Time(shopProfitUntil) || !Time(nextManualTapAt) || !Times(activeUntil) || !Times(readyAt) || !Times(nextHandsAt) ||
                learnedTopics == null || learnedTopics.Count > 256 || learnedTopics.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 80) || learnedTopics.Distinct().Count() != learnedTopics.Count ||
                storeName == null || storeName.Length > 128 || pinnedUpgradeId == null || pinnedUpgradeId != "" && !data.TryUpgrade(pinnedUpgradeId, out _) ||
                decorationStage < 0 || decorationStage > 5 || reveal == null || offline == null) return false;
            if (!string.IsNullOrEmpty(migrationSourceDigest) && (migrationSourceDigest.Length != 64 || !migrationSourceDigest.All(Uri.IsHexDigit))) return false;
            if (grandFinaleLit && completedPrestiges.Value < RedesignEngine.FinaleDistrictPrestiges) return false;
            if (!Time(bazaarPatronUntil) || bazaarPatronGrants < 0 || rocketCourierGrants < 0 ||
                bazaarPatronUntil > 0 && bazaarPatronGrants == 0 || !RedesignAchievements.ValidClaims(this)) return false;
            if (!RedesignEngine.ValidDailyAdDay(dailyParcelDay) || !RedesignEngine.ValidDailyAdDay(dailyTalentDay)) return false;
            if (!Time(dailyLoginCashUntil) || !RedesignEngine.ValidDailyLogin(this)) return false;
            if (tutorial != null && !tutorial.Valid(data)) return false;
            if (shopGiftSpent && (!secondPrestigeGift || !HasGuestProvenance || guestWallet.giftDrawCardId != "")) return false;
            if (HasDevelopmentShop && (schema != 2 || !developmentShop.Valid(data))) return false;
            if (guestWallet != null && (HasGuestProvenance || !string.IsNullOrEmpty(guestWallet.giftDrawCardId) || !string.IsNullOrEmpty(guestWallet.giftDrawOperationId)) &&
                (!guestWallet.Valid(data) || guestWallet.giftDrawCardId != "" && (!secondPrestigeGift || !data.TryCard(guestWallet.giftDrawCardId, out int giftCard) || cardLevels[giftCard].IsZero))) return false;
            // JsonUtility expands null inline classes into empty objects. Schema, rather than
            // object nullness, is the authority boundary; an unbound local object contains no data.
            if (HasPremium ? premium == null || !premium.Valid(this) : premium != null && !premium.IsUnbound) return false;
            if (deviceKajuWallet != null && !deviceKajuWallet.IsUnbound &&
                (schema != DeviceKajuWallet.SaveSchema || developmentFixture || !deviceKajuWallet.Valid(kajuKatli))) return false;
            if (fame.CompareTo(completedPrestiges) < 0 || completedPrestiges.IsZero && !fame.IsZero ||
                secondPrestigeGift != (completedPrestiges.Value >= 2) || !ProgressionNumbers.ValidRunTarget(target, completedPrestiges, fame)) return false;
            if (!reveal.before.Valid || !reveal.after.Valid || reveal.operationId == null || reveal.cardId == null || reveal.payment == null) return false;
            bool fromDailyAd = reveal.payment == RedesignEngine.DailyAdPayment && dailyTalentDay > 0;
            if (reveal.operationId != "" && (!data.TryCard(reveal.cardId, out int ci) || reveal.after.Value != reveal.before.Value + 1 ||
                cardLevels[ci].CompareTo(reveal.after) < 0 || reveal.payment != "credit" && reveal.payment != "kk" && !fromDailyAd)) return false;
            if (reveal.pending && reveal.operationId == "") return false;
            if (reveal.batch != null && reveal.batch.Length > 0)
            {
                if (fromDailyAd || reveal.batch.Length != 5 || reveal.batchIndex < 0 || reveal.batchIndex >= 5 || reveal.operationId == "") return false;
                foreach (var result in reveal.batch)
                    if (result == null || !result.before.Valid || !result.after.Valid || !data.TryCard(result.cardId, out int index) ||
                        result.after.Value != result.before.Value + 1 || cardLevels[index].CompareTo(result.after) < 0) return false;
                var current = reveal.batch[reveal.batchIndex];
                if (reveal.cardId != current.cardId || reveal.before.Value != current.before.Value || reveal.after.Value != current.after.Value) return false;
                foreach (var group in reveal.batch.GroupBy(x => x.cardId))
                {
                    Natural? previous = null;
                    foreach (var result in group) { if (previous.HasValue && previous.Value.Value != result.before.Value) return false; previous = result.after; }
                }
            }
            else if (reveal.batchIndex != 0) return false;
            if (offline.id == null || !Time(offline.absence) || !Time(offline.creditedSeconds) || offline.creditedSeconds > offline.absence || !Time(offline.capSeconds) || offline.capSeconds > 0 && offline.creditedSeconds > offline.capSeconds || !offline.amount.Valid || double.IsNaN(offline.efficiency) || offline.efficiency < .5 || offline.efficiency > 1 || (offline.pending || offline.adRewarded) && offline.id == "") return false;
            if (!offline.bazaarPatronBonus.Valid || offline.bazaarPatronBonus > offline.amount) return false;
            return true;
        }
    }
}
