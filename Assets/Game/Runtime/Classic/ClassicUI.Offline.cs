using System;
using RocketRaja.Core;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicUI
    {
        public ClassicOfflineView offlineView;
        public UnityEngine.GameObject adPrivacyRow;
        IRewardedAds offlineAds = new DisabledRewardedAds();
        internal IRewardedAds RewardedAdProvider => offlineAds;
        int offlineRequest;
        bool offlineWatching;
        string offlineAdMessage;
        bool adProviderOverridden;

        void InitializeOfflineAds()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(UnityEditor.SessionState.GetString("RocketRaja.LocalOnlyQA.Profile", ""))) return;
#endif
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            if (adProviderOverridden || isolatedPreview || driver.IsDisposableGuest || Cloud.RedesignSessionHost.Instance?.IsFixture == true) return;
            var settings = RewardedAdsSettings.Load();
            if (settings && settings.enabledInGame && !string.IsNullOrWhiteSpace(settings.RewardedUnitId))
                SetOfflineAdProvider(new AdMobRewardedAds(settings, driver.BeginNativeAdPresentation, driver.EndNativeAdPresentationAsync));
#endif
        }

        public void SetOfflineAdProvider(IRewardedAds provider)
        {
            adProviderOverridden = true;
            CancelOfflineAd();
            if (!dailyAdCompleted) ClearDailyAd();
            if (bazaarPatron) bazaarPatron.CancelAdRequest();
            if (dailyLogin) dailyLogin.Interrupt();
            offlineAds.Dispose();
            offlineAds = provider ?? new DisabledRewardedAds();
            offlineAds.Initialize();
            RefreshOffline();
        }
        void RefreshOffline()
        {
            if (!offlineView || Engine == null || CurrentDialog != "Offline") return;
            offlineView.Refresh(this, offlineWatching, offlineAdMessage, offlineAds.Ready);
        }
        void WatchOfflineAd()
        {
            if (CurrentDialog != "Offline" || !Engine.State.offline.HasPendingPopup || Engine.State.offline.adRewarded || offlineWatching) return;
            if (!offlineAds.Ready) { RefreshOffline(); return; }
            int request = ++offlineRequest;
            var session = driver.Session;
            string id = Engine.State.offline.id;
            offlineWatching = true; offlineAdMessage = null;
            RefreshOffline();
            try
            {
                offlineAds.Show((completed, error) =>
                {
                    if (!this || request != offlineRequest || driver.Session != session) return;
                    // A provider must report on Unity's main thread, as required by the existing interface.
                    offlineWatching = false; ++offlineRequest; // Consume this callback before a save/reentrant refresh.
                    bool open = stack.Exists(v => v.route == "Offline");
                    if (!open || Engine.State.offline.id != id || !Engine.State.offline.HasPendingPopup) return;
                    if (completed)
                    {
                        bool saved = Command(e => e.RewardOfflineAd(id));
                        offlineAdMessage = saved ? null : "Bonus could not be saved.";
                    }
                    else offlineAdMessage = "Ad closed early.";
                    RefreshOffline();
                });
            }
            catch (Exception)
            {
                if (request == offlineRequest) { ++offlineRequest; offlineWatching = false; offlineAdMessage = "Ad unavailable."; RefreshOffline(); }
            }
        }
        void CancelOfflineAd() { ++offlineRequest; offlineWatching = false; offlineAdMessage = null; }
    }
}
