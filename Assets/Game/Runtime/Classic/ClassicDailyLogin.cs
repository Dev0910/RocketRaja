using System;
using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [Serializable]
    public sealed class ClassicDailyLoginTile
    {
        public Button button;
        public Image face, selected;
        public GameObject check;
        public TMP_Text reward, phase;
    }

    public sealed class ClassicDailyLogin : MonoBehaviour
    {
        public const string Route = "DailyLogin";
        static readonly string[] Days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        static readonly Color32 Upcoming = new Color32(246, 229, 198, 255);
        static readonly Color32 Missed = new Color32(249, 224, 165, 255);
        static readonly Color32 Collected = new Color32(229, 235, 208, 255);
        static readonly Color32 Sunday = new Color32(248, 219, 151, 255);

        public ClassicUI ui;
        public GameObject entry, readyMarker, todayActions, pastActions;
        public ClassicDailyLoginTile[] days;
        public Button collect, doubleAd, recover;
        public TMP_Text selectedTitle, selectedReward, freeAmount, adAmount, status;

        int selected, week, requestVersion;
        DailyLoginQuote pending;
        RedesignLifecycle pendingSession;
        bool confirmed;
        string message;

        RedesignEngine Engine => ui.Engine;
        bool InCalendar => ui.CurrentDialog == Route;
        internal bool CanOpen => ui.CurrentDialog == "" &&
            !ui.driver.NativeAdPresentation && ui.driver.Session.GameplayInputEnabled && Engine.CanUseDailyLogin;

        static void Text(TMP_Text target, string value)
        {
            if (target.text != value) target.text = value;
        }

        internal void RefreshEntry()
        {
            bool visible = Engine.CanUseDailyLogin;
            if (entry.activeSelf != visible) entry.SetActive(visible);
            bool available = visible && Engine.DailyLoginStatus(Engine.DailyLoginToday) != DailyLoginDayState.Collected;
            if (readyMarker.activeSelf != available) readyMarker.SetActive(available);
        }

        internal void Prepare()
        {
            selected = Engine.DailyLoginToday;
            week = Engine.DailyLoginWeek;
            message = null;
        }

        internal void Select(int day)
        {
            if (!InCalendar || pending != null || day < 0 || day >= days.Length) return;
            selected = day;
            message = null;
            RefreshCalendar();
        }

        internal void RefreshCalendar()
        {
            if (!InCalendar) return;
            if (week != Engine.DailyLoginWeek) Prepare();
            for (int i = 0; i < days.Length; i++)
            {
                var tile = days[i];
                var phase = Engine.DailyLoginStatus(i);
                var reward = Engine.PreviewDailyLogin(i);
                tile.button.interactable = pending == null;
                tile.face.color = phase == DailyLoginDayState.Missed ? Missed
                    : phase == DailyLoginDayState.Collected || phase == DailyLoginDayState.Today ? Collected
                    : i == 6 ? Sunday : Upcoming;
                tile.selected.enabled = i == selected;
                bool claimed = phase == DailyLoginDayState.Collected;
                if (tile.check.activeSelf != claimed) tile.check.SetActive(claimed);
                Text(tile.reward, RewardText(reward, true));
                Text(tile.phase, phase.ToString());
            }

            var current = Engine.PreviewDailyLogin(selected);
            var state = Engine.DailyLoginStatus(selected);
            bool today = state == DailyLoginDayState.Today, missed = state == DailyLoginDayState.Missed;
            bool ready = ui.RewardedAdProvider.Ready;
            bool enabled = pending == null && ui.driver.Session.CanMutate && !ui.driver.NativeAdPresentation;
            bool emptyCash = current.Kind == DailyLoginRewardKind.Cash && current.Cash <= Amount.Zero;
            bool claimable = enabled && Engine.CanUseDailyLogin && !emptyCash;
            todayActions.SetActive(today);
            pastActions.SetActive(missed);
            collect.interactable = today && claimable;
            doubleAd.interactable = today && claimable && ready;
            recover.interactable = missed && claimable && ready;
            Text(selectedTitle, missed ? "Recover " + Days[selected] : Days[selected] + " reward");
            selectedReward.gameObject.SetActive(!today);
            Text(selectedReward, state == DailyLoginDayState.Upcoming ? "Available on " + Days[selected]
                : state == DailyLoginDayState.Collected ? "Collected · " + RewardText(current) : RewardText(current));
            var doubleReward = Engine.PreviewDailyLogin(selected, true);
            if (pending != null && pending.Day == selected && pending.Mode == DailyLoginMode.Double) doubleReward = pending.Reward;
            Text(freeAmount, RewardText(current, current.Kind != DailyLoginRewardKind.Cash));
            Text(adAmount, RewardText(doubleReward, doubleReward.Kind != DailyLoginRewardKind.Cash));
            string copy = pending != null ? (confirmed ? "Saving your reward…" : "Watching ad…") :
                message ?? (emptyCash && (today || missed) ? "Stock a product to claim a sales payout."
                : !ready && (today || missed) ? "Ad unavailable. Check again later." : "");
            Text(status, copy);
        }

        static string RewardText(DailyLoginReward reward, bool brief = false)
        {
            int count = reward.Quantity;
            switch (reward.Kind)
            {
                case DailyLoginRewardKind.KajuKatli: return count + (brief ? " KK" : " Kaju Katli");
                case DailyLoginRewardKind.CashBoost:
                    return brief ? "2× for " + count + "h" : "2× earnings for " + count + (count == 1 ? " hour" : " hours");
                case DailyLoginRewardKind.Cash: return brief ? count + "h cash" : "₹" + reward.Cash + " · " + count + "h sales";
                default: return count + (count == 1 ? " free pull" : " free pulls");
            }
        }

        internal void Claim(DailyLoginMode mode)
        {
            if (!InCalendar || pending != null || ui.driver.NativeAdPresentation) return;
            var quote = Engine.QuoteDailyLogin(selected, mode);
            if (quote == null) return;
            if (mode == DailyLoginMode.Free)
            {
                if (ui.driver.Command(e => e.ClaimDailyLogin(quote))) ShowSuccess();
                return;
            }

            var provider = ui.RewardedAdProvider;
            if (!provider.Ready) { RefreshCalendar(); return; }
            var session = ui.driver.Session;
            pendingSession = session;
            pending = quote;
            message = null;
            int version = ++requestVersion;
            RefreshCalendar();
            try
            {
                provider.Show((completed, error) =>
                {
                    if (!this || version != requestVersion || ui.driver.Session != session || ui.RewardedAdProvider != provider) return;
                    requestVersion++;
                    if (completed)
                    {
                        confirmed = true;
                        Settle();
                    }
                    else Fail(string.IsNullOrEmpty(error) ? "Ad closed early. You can try again." : error);
                    RefreshCalendar();
                });
            }
            catch (Exception)
            {
                if (version == requestVersion) Fail("The ad could not play. Try again.");
            }
        }

        void LateUpdate() => Settle();

        void Settle()
        {
            if (pending == null) return;
            if (ui.driver.Session != pendingSession) { Clear(); return; }
            if (!confirmed || ui.driver.NativeAdPresentation || !pendingSession.CanMutate) return;
            var quote = pending;
            if (ui.driver.Command(e => e.ClaimDailyLogin(quote, adCompleted: true)))
            {
                Clear();
                ShowSuccess();
            }
            else if (pendingSession.SaveFailure == null) Fail("This reward is no longer available.");
        }

        void ShowSuccess()
        {
            message = "Reward collected.";
            if (ui.audioFeedback) ui.audioFeedback.Feedback("reward");
            RefreshEntry();
            RefreshCalendar();
        }

        void Fail(string error)
        {
            Clear();
            message = error;
            RefreshCalendar();
        }

        internal void Interrupt()
        {
            if (!confirmed) Clear();
            message = null;
        }

        void Clear()
        {
            requestVersion++;
            pending = null;
            pendingSession = null;
            confirmed = false;
        }
    }
}
