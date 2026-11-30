using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicUI
    {
        TMP_Text[] packPrices;
        ClassicControl[] purchaseOutcomes;
        TMP_Text checkoutButton, purchaseHelpTitle, purchaseHelpBody;

        void BindPackPurchaseControls()
        {
            packPrices = controls.Where(c => c.action == "Purchase").OrderBy(c => c.parameter)
                .Select(c => c.GetComponentInChildren<TMP_Text>(true)).ToArray();
            purchaseOutcomes = controls.Where(c => c.action == "PurchaseResult").ToArray();
            checkoutButton = purchaseOutcomes.FirstOrDefault(c => c.parameter == "delivered")?.GetComponentInChildren<TMP_Text>(true);
            var view = dialogs.FirstOrDefault(d => d.route == "Purchase");
            var help = view?.root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Development preview");
            if (help)
            {
                purchaseHelpTitle = help.Find("Heading")?.GetComponent<TMP_Text>();
                purchaseHelpBody = help.Find("Body")?.GetComponent<TMP_Text>();
            }
        }

        void RefreshGooglePlayPacks()
        {
            var purchases = driver.KajuPurchases;
            Text("shop-status", purchases?.Status ?? "Kaju Katli packs are not available yet.");
            for (int i = 0; i < Engine.Data.Packs.Count; i++)
            {
                var sku = Engine.Data.Packs[i].id;
                string price = purchases?.Price(sku);
                if (i < packPrices.Length && packPrices[i]) SetPurchaseCopy(packPrices[i], price == null ? "Unavailable" : price + "\nView pack");
                Enable("Purchase", i.ToString(), purchases?.CanReview(sku) == true);
            }
        }

        void OpenKajuPack(string argument)
        {
            if (CurrentTab != "Shop" || CurrentDialog != "" || !int.TryParse(argument, out int index) ||
                index < 0 || index >= Engine.Data.Packs.Count) return;
            if (!isolatedPreview && driver.KajuPurchases?.CanReview(Engine.Data.Packs[index].id) != true) return;
            pack = index;
            Open("Purchase");
        }

        void RefreshKajuPack()
        {
            var entry = Engine.Data.Packs[pack];
            var purchases = driver.KajuPurchases;
            Text("purchase-name", entry.name);
            Text("purchase-amount", Count(entry.kajuKatli) + " Kaju Katli");
            Text("purchase-price", isolatedPreview ? "₹" + entry.designInr + " · example price" : purchases?.Price(entry.id) ?? "Price unavailable");
            if (isolatedPreview) return;
            foreach (var outcome in purchaseOutcomes)
            {
                bool checkout = outcome.parameter == "delivered";
                var row = outcome.gameObject;
                if (row.activeSelf != checkout) row.SetActive(checkout);
            }
            SetPurchaseCopy(purchaseHelpTitle, "Before you buy");
            SetPurchaseCopy(purchaseHelpBody, "Paid KK stays on this installation. Clearing app data, reinstalling, or switching phones loses it.\nTalent draw odds  75% Common · 22% Rare · 3% Legendary");
            bool canBuy = purchases?.CanReview(entry.id) == true && purchaseHelpBody && checkoutButton;
            Enable("PurchaseResult", "delivered", canBuy);
            SetPurchaseCopy(checkoutButton, canBuy ? "Continue to Google Play" : "Unavailable");
            string status = purchases?.Status;
            if (!string.IsNullOrEmpty(status) && status != "Ready" && purchases.Price(entry.id) != null)
                Text("purchase-price", purchases.Price(entry.id) + "\n" + status);
        }

        void ConfirmGooglePlayPurchase()
        {
            if (CurrentTab != "Shop" || CurrentDialog != "Purchase" || driver.NativeAdPresentation || !purchaseHelpBody || !checkoutButton) return;
            var sku = Engine.Data.Packs[pack].id;
            _ = driver.KajuPurchases?.BuyAsync(sku, () => this && CurrentTab == "Shop" && CurrentDialog == "Purchase" &&
                !closing && !driver.NativeAdPresentation && Engine.Data.Packs[pack].id == sku);
        }

        static void SetPurchaseCopy(TMP_Text target, string value)
        {
            if (target && target.text != value) target.text = value;
        }
    }
}
