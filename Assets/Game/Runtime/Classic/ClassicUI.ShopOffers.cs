using System;
using RocketRaja.Core;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicUI
    {
        void RefreshShopOffers()
        {
            var e = Engine;
            bool can = driver.Session.CanMutate;
            var s = e.State;
            var dayCash = e.ShopDayCash;
            bool spendingBlocked = !can || !e.MutationAllowed() || !e.PremiumSpendAllowed() || s.HasPremium || s.requiresDrawReconciliation || s.reveal.pending;
            bool canBuyCash = can && e.CanBuyShopCash;
            bool canBuyProfit = can && e.CanBuyShopProfit;
            Text("shop-day-cash", Cash(dayCash) + " instantly\n" + (dayCash.CompareTo(Amount.Zero)==0 ? "Stock a product to earn income" : "Automatic income before temporary boosts"));
            var remaining = TimeSpan.FromSeconds(Math.Ceiling(Math.Max(0, e.State.shopProfitUntil - e.State.now)));
            Text("shop-profit-detail", e.ShopProfitActive
                ? "2× profits active · " + ((int)remaining.TotalHours).ToString("00") + remaining.ToString(@"\:mm\:ss") + " left"
                : "2× product and tap earnings\nFor the next 24 hours");
            string cashAction = canBuyCash ? "Buy cash" : spendingBlocked ? "Unavailable" : dayCash.CompareTo(Amount.Zero)==0 ? "Stock first" : s.kajuKatli.Value<RedesignEngine.ShopCashCost ? "" : "Unavailable";
            string profitAction = canBuyProfit ? "Buy boost" : spendingBlocked ? "Unavailable" : s.kajuKatli.Value<RedesignEngine.ShopProfitCost ? "" : "Unavailable";
            Text("shop-cash-cost", ShopOfferPrice(RedesignEngine.ShopCashCost, cashAction));
            Text("shop-profit-cost", e.ShopProfitActive ? "Active" : ShopOfferPrice(RedesignEngine.ShopProfitCost, profitAction));
            Enable("BuyShopCash", "", canBuyCash);
            Enable("BuyShopProfit", "", canBuyProfit);
        }

        static string ShopOfferPrice(int cost, string action) =>
            cost + " KK" + (action.Length == 0 ? "" : "\n" + action);
    }
}
