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
        public Image face, phaseIcon;
        public GameObject selected;
        public TMP_Text reward, phase;
    }

    public sealed class ClassicDailyLogin : MonoBehaviour
    {
        public const string Route = "DailyLogin";
        static readonly string[] Days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        static readonly Color32 Paper = new Color32(255, 241, 212, 255);
        static readonly Color32 TodayPaper = new Color32(255, 229, 161, 255);
        static readonly Color32 Ink = new Color32(20, 49, 79, 255);
        static readonly Color32 ClaimedInk = new Color32(27, 96, 44, 255);
        static readonly Color32 MissedInk = new Color32(142, 46, 22, 255);
        static readonly Color32 LockedInk = new Color32(70, 63, 52, 255);
        static readonly Color32 SunInk = new Color32(208, 121, 12, 255);
        static readonly Color32 Cream = new Color32(255, 244, 219, 255);

        public ClassicUI ui;
        public GameObject entry, readyMarker, todayActions, pastActions;
        public ClassicDailyLoginTile[] days;
        public Button collect, doubleAd, recover;
        public Image selectedIcon, adIcon, recoveryIcon;
        public Sprite claimedIcon, missedIcon, todayIcon, lockedIcon;
        public Sprite kajuArt, boostArt, cashArt, talentArt;
        public TMP_Text selectedTitle, selectedReward, collectLabel, freeAmount, adLabel, adAmount, recoveryLabel, status;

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
                tile.face.color = phase == DailyLoginDayState.Today ? TodayPaper : Paper;
                tile.selected.SetActive(i == selected);
                Text(tile.reward, RewardText(reward, true));
                var (label, icon, tint) = PhasePresentation(phase);
                Text(tile.phase, label);
                tile.phase.color = tint;
                tile.phaseIcon.sprite = icon;
                tile.phaseIcon.color = phase == DailyLoginDayState.Today ? SunInk : tint;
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
            StyleAction(collect, collectLabel, freeAmount, null, today && claimable);
            StyleAction(doubleAd, adLabel, adAmount, adIcon, today && claimable && ready);
            StyleAction(recover, recoveryLabel, null, recoveryIcon, missed && claimable && ready);
            Text(selectedTitle, PhasePresentation(state).label + " · " + Days[selected]);
            Text(selectedReward, RewardText(current));
            selectedIcon.sprite = current.Kind switch
            {
                DailyLoginRewardKind.KajuKatli => kajuArt,
                DailyLoginRewardKind.CashBoost => boostArt,
                DailyLoginRewardKind.Cash => cashArt,
                _ => talentArt
            };
            var doubleReward = Engine.PreviewDailyLogin(selected, true);
            if (pending != null && pending.Day == selected && pending.Mode == DailyLoginMode.Double) doubleReward = pending.Reward;
            Text(freeAmount, ActionAmount(current));
            Text(adAmount, ActionAmount(doubleReward) + (!ready && pending == null && doubleReward.Kind != DailyLoginRewardKind.CashBoost ? " · 2×" : ""));
            Text(adLabel, pending != null || ready ? "Watch ad · 2×" : "Ad unavailable");
            Text(recoveryLabel, pending != null || ready ? "Watch ad to recover" : "Ad unavailable");
            string copy = pending != null ? (confirmed ? "Saving your reward…" : "Watching ad…") :
                message ?? (emptyCash && (today || missed) ? "Stock a product to claim a sales payout."
                : state == DailyLoginDayState.Upcoming ? "Available on " + Days[selected] + "."
                : missed ? "Recover this reward before the weekly reset." : "");
            Text(status, copy);
        }

        (string label, Sprite icon, Color32 tint) PhasePresentation(DailyLoginDayState phase) => phase switch
        {
            DailyLoginDayState.Collected => ("Claimed", claimedIcon, ClaimedInk),
            DailyLoginDayState.Missed => ("Missed", missedIcon, MissedInk),
            DailyLoginDayState.Today => ("Today", todayIcon, Ink),
            _ => ("Locked", lockedIcon, LockedInk)
        };

        void StyleAction(Button button, TMP_Text label, TMP_Text amount, Image icon, bool enabled)
        {
            button.interactable = enabled;
            ui.SetButtonSkin(button, enabled);
            Color32 tint = enabled ? Cream : LockedInk;
            label.color = tint;
            if (amount) amount.color = tint;
            if (icon) icon.color = tint;
        }

        static string ActionAmount(DailyLoginReward reward) => reward.Kind == DailyLoginRewardKind.Cash
            ? "₹" + reward.Cash : RewardText(reward, true);

        static string RewardText(DailyLoginReward reward, bool brief = false)
        {
            int count = reward.Quantity;
            switch (reward.Kind)
            {
                case DailyLoginRewardKind.KajuKatli: return count + (brief ? " KK" : " Kaju Katli");
                case DailyLoginRewardKind.CashBoost:
                    return brief ? "2× · " + count + "h" : "2× earnings for " + count + (count == 1 ? " hour" : " hours");
                case DailyLoginRewardKind.Cash: return brief ? count + "h cash" : "₹" + reward.Cash + " · " + count + "h sales";
                default: return count + (count == 1 ? " Talent pull" : " Talent pulls");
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
