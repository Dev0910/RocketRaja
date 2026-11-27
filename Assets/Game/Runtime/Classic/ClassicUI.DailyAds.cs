using System;
using RocketRaja.Core;
using UnityEngine;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicUI
    {
        const string ParcelAdAction = "WatchParcelAd";
        const string TalentAdAction = "WatchTalentAd";
        DailyAdQuote dailyAd;
        RedesignLifecycle dailyAdSession;
        bool dailyAdCompleted;
        int dailyAdRequest;
        DailyAdReward dailyAdMessageFor;
        int dailyAdMessageDay;
        string dailyAdMessage;
        GameObject dailyTalentOffer;

        void BindDailyAdOffers()
        {
            if (texts.TryGetValue("talent-ad-status", out var status))
                dailyTalentOffer = status.transform.parent.gameObject;
        }

        static string DailyAdTab(DailyAdReward reward) => reward == DailyAdReward.Parcel ? "Shop" : "Legacy";

        void RefreshDailyAd()
        {
            if (CurrentTab != "Shop" && CurrentTab != "Legacy") return;
            bool parcel = CurrentTab == "Shop";
            var reward = parcel ? DailyAdReward.Parcel : DailyAdReward.Talent;
            var engine = Engine;
            if (!parcel)
            {
                bool unlocked = engine.DailyTalentAdUnlocked;
                if (dailyTalentOffer && dailyTalentOffer.activeSelf != unlocked)
                    dailyTalentOffer.SetActive(unlocked);
                if (!unlocked)
                {
                    Enable(TalentAdAction, "", false);
                    return;
                }
            }
            string key = parcel ? "parcel-ad-" : "talent-ad-";
            bool claimed = engine.DailyAdClaimed(reward);
            bool watching = dailyAd != null && dailyAd.Reward == reward;
            bool available = engine.CanWatchDailyAd(reward) && driver.Session.CanMutate;
            bool busy = dailyAd != null || driver.NativeAdPresentation;
            string status;
            if (watching) status = dailyAdCompleted ? "Saving your reward…" : "Ad in progress…";
            else if (claimed) status = "Collected · Resets at 00:00 UTC";
            else if (parcel && engine.State.products[0] == 0) status = "Stock your first product to unlock";
            else if (!available) status = "Reward unavailable right now";
            else if (dailyAdMessageFor == reward && dailyAdMessageDay == engine.DailyAdDay && dailyAdMessage != null)
                status = dailyAdMessage;
            else if (busy) status = "Another ad is in progress";
            else if (!RewardedAdProvider.Ready) status = "Ad unavailable · Check again later";
            else status = "Once per day";

            if (parcel)
            {
                Amount cash = watching ? dailyAd.Cash : engine.DailyParcelCash;
                Text(key + "reward", claimed || cash <= Amount.Zero
                    ? "15 min of normal sales" : Cash(cash) + "\n15 min of normal sales");
            }
            Text(key + "status", status);
            Text(key + "button", watching ? (dailyAdCompleted ? "Saving…" : "Watching…") : claimed ? "Claimed" : "Watch ad");
            Enable(parcel ? ParcelAdAction : TalentAdAction, "", available && !busy &&
                CurrentDialog == "" && RewardedAdProvider.Ready && driver.Session.GameplayInputEnabled);
        }

        void WatchDailyAd(DailyAdReward reward)
        {
            if (CurrentTab != DailyAdTab(reward) || CurrentDialog != "" || !driver.Session.GameplayInputEnabled ||
                driver.NativeAdPresentation || dailyAd != null || !RewardedAdProvider.Ready)
                return;
            var quote = Engine.QuoteDailyAd(reward);
            if (quote == null) return;

            var provider = RewardedAdProvider;
            var session = driver.Session;
            dailyAdSession = session;
            dailyAd = quote;
            dailyAdMessage = null;
            int request = ++dailyAdRequest;
            RefreshDailyAd();
            try
            {
                provider.Show((completed, error) =>
                {
                    if (!this || dailyAdRequest != request || driver.Session != session || RewardedAdProvider != provider) return;
                    ++dailyAdRequest;
                    if (completed)
                    {
                        dailyAdCompleted = true;
                        SettleDailyAd();
                    }
                    else FailDailyAd(quote, string.IsNullOrEmpty(error) ? "Ad closed early. Try again." : error);
                    RefreshDailyAd();
                });
            }
            catch (Exception)
            {
                if (dailyAdRequest == request) FailDailyAd(quote, "Ad unavailable. Try again.");
            }
        }

        void SettleDailyAd()
        {
            if (dailyAd == null) return;
            if (driver.Session != dailyAdSession) { ClearDailyAd(); return; }
            if (!dailyAdCompleted || driver.NativeAdPresentation || !dailyAdSession.CanMutate) return;
            var quote = dailyAd;
            bool saved = driver.Command(e => e.GrantDailyAd(quote));
            if (!saved)
            {
                if (dailyAdSession.SaveFailure == null) FailDailyAd(quote, "Offer changed. Try again.");
                return;
            }
            ClearDailyAd();
            if (quote.Reward == DailyAdReward.Talent)
            {
                one = null;
                if (CurrentDialog == "") Open("DrawReveal");
                if (audioFeedback) audioFeedback.Feedback("reveal");
            }
            else if (audioFeedback) audioFeedback.Feedback("reward");
            RefreshDailyAd();
        }

        void FailDailyAd(DailyAdQuote quote, string message)
        {
            ClearDailyAd();
            dailyAdMessage = message;
            dailyAdMessageFor = quote.Reward;
            dailyAdMessageDay = Engine.DailyAdDay;
            RefreshDailyAd();
        }

        void ClearDailyAd()
        {
            ++dailyAdRequest;
            dailyAd = null;
            dailyAdSession = null;
            dailyAdCompleted = false;
        }
    }
}
