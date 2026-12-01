using System;
using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    /// <summary>Runs the visit and rewarded placement on the saved Classic UI.</summary>
    [DefaultExecutionOrder(105)]
    public sealed class ClassicBazaarPatron : MonoBehaviour
    {
        public const string Route = "BazaarPatron";
        public const float ArrivalSeconds = .88f, IdleSeconds = 4.8f;
        public const float OfferHeight = 376f;
        const float ExpandedOfferHeight = 502f;
        const float FirstVisitSeconds = 27f, InterruptedRetrySeconds = 8f, VisitSeconds = 30f;
        const int FreeVisitPercent = 10;

        public ClassicUI ui;
        public RectTransform world, invitation, portrait, chip;
        public CanvasGroup chipGroup;
        public GameObject countdownBadge, incomeHeading, incomeIcon;
        public TMP_Text countdown, status, watchLabel, prestigeFame, detailsLabel;
        public RectTransform detailsChevron;
        public Button watch;
        public AnimationCurve approach, strideHeight, strideAngle, strideScale, idleAngle, idleScale;

        RedesignLifecycle observedSession, pendingSession;
        int requestVersion, pendingGeneration, displayedSeconds = -1;
        float wait, poseElapsed;
        double visitEnds;
        bool focused = true, paused, watching;
        bool freeVisit, pendingFreeClaim;
        string message;
        ClassicView offerView;
        GameObject adIcon;

        void Awake()
        {
            offerView = Array.Find(ui.dialogs, dialog => dialog.route == Route);
            adIcon = watch.transform.Find("Play icon").gameObject;
        }

        bool CanSchedule => focused && !paused && ui.driver.Initialized && !ui.driver.NativeAdPresentation &&
            ui.CurrentDialog == "" && ui.Engine.CanStartBazaarPatron && !ui.Engine.State.offline.HasPendingPopup &&
            !ui.Engine.State.reveal.pending && pendingSession == null;
        bool Eligible => CanSchedule && ui.driver.Session.GameplayInputEnabled &&
            (!ui.rocketCourier || !ui.rocketCourier.IsFlying);

        internal bool HasActiveVisit => visitEnds > Time.realtimeSinceStartupAsDouble;

        internal bool CanOpen => Eligible && invitation.gameObject.activeSelf &&
            visitEnds > Time.realtimeSinceStartupAsDouble;

        void LateUpdate()
        {
            var session = ui.driver.Session;
            if (session != observedSession)
            {
                observedSession = session;
                pendingSession = null;
                CloseVisit(first: true);
            }
            if (pendingSession != null) TryGrant();
            RefreshCountdown();

            double now = Time.realtimeSinceStartupAsDouble;
            bool eligible = Eligible;
            if (visitEnds > 0 && ui.CurrentDialog != Route)
            {
                if (now >= visitEnds) CloseVisit();
                else if (!eligible) SuspendVisit();
            }
            if (visitEnds == 0)
            {
                if (CanSchedule) wait = Mathf.Max(0, wait - Time.unscaledDeltaTime);
                if (eligible && wait <= 0) visitEnds = now + VisitSeconds;
            }

            bool visible = eligible && visitEnds > now;
            if (invitation.gameObject.activeSelf != visible)
            {
                poseElapsed = 0;
                invitation.gameObject.SetActive(visible);
            }
            if (visible)
            {
                AnimateVisit(ui.motion.reduced || !focused);
                poseElapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            }
        }

        void AnimateVisit(bool reduced)
        {
            float height = Mathf.Clamp(world.rect.height * .22f - 10, 47, 65);
            if (!Mathf.Approximately(invitation.sizeDelta.y, height + 15))
            {
                invitation.sizeDelta = new Vector2(invitation.sizeDelta.x, height + 15);
                portrait.sizeDelta = new Vector2(portrait.sizeDelta.x, height);
            }

            float entry = reduced ? 1 : Mathf.Clamp01(poseElapsed / ArrivalSeconds);
            float idle = Mathf.Repeat(Mathf.Max(0, poseElapsed - ArrivalSeconds), IdleSeconds) / IdleSeconds;
            float y = entry < 1 ? strideHeight.Evaluate(entry) : 0;
            float angle = reduced ? 0 : entry < 1 ? strideAngle.Evaluate(entry) : idleAngle.Evaluate(idle);
            float stretch = reduced ? 1 : entry < 1 ? strideScale.Evaluate(entry) : idleScale.Evaluate(idle);
            invitation.anchoredPosition = new Vector2(4 + approach.Evaluate(entry), 1);
            portrait.anchoredPosition = new Vector2(2 + portrait.rect.width * portrait.pivot.x,
                15 + height * portrait.pivot.y + y);
            portrait.localRotation = Quaternion.Euler(0, 0, angle);
            portrait.localScale = new Vector3(1, stretch, 1);
            float reveal = reduced ? 1 : Mathf.Clamp01((poseElapsed - .56f) / .32f);
            float eased = 1 - (1 - reveal) * (1 - reveal) * (1 - reveal);
            chipGroup.alpha = eased;
            chip.anchoredPosition = Vector2.down * (4 * (1 - eased));
        }

        void RefreshCountdown()
        {
            var engine = ui.Engine;
            bool patron = engine != null && engine.BazaarPatronActive;
            bool active = engine != null && (patron || engine.DailyLoginCashActive) && ui.CurrentTab == "Home";
            if (countdownBadge.activeSelf != active) countdownBadge.SetActive(active);
            if (incomeHeading.activeSelf == active) incomeHeading.SetActive(!active);
            if (incomeIcon && incomeIcon.activeSelf == active) incomeIcon.SetActive(!active);
            if (!active) return;
            double expires = patron ? engine.State.bazaarPatronUntil : engine.State.dailyLoginCashUntil;
            int seconds = (int)Math.Min(int.MaxValue, Math.Ceiling(expires - engine.State.now));
            if (seconds >= 3600) seconds = seconds / 60 * 60;
            string caption = patron ? "2× rewards · " : "2× cash · ";
            if (displayedSeconds == seconds && countdown.text.StartsWith(caption, StringComparison.Ordinal)) return;
            displayedSeconds = seconds;
            string remaining = seconds >= 3600 ? seconds / 3600 + "h " + seconds / 60 % 60 + "m"
                : seconds >= 60 ? seconds / 60 + "m " + (seconds % 60).ToString("00") + "s" : seconds + "s";
            string text = caption + remaining;
            if (countdown.text != text) countdown.text = text;
        }

        internal void RefreshPrestige(FameQuote quote)
        {
            bool visible = ui.Engine.BazaarPatronActive && quote.Eligible;
            prestigeFame.transform.parent.gameObject.SetActive(visible);
            if (visible) prestigeFame.text = "+" + RedesignCardCopy.Count(quote.Fame) + " Fame  ·  2× rewards";
        }

        internal void PrepareOffer() => SetDetails(false);

        internal void ToggleDetails()
        {
            if (ui.CurrentDialog != Route || visitEnds == 0 || watching || pendingSession != null) return;
            var scroll = offerView.scroll;
            SetDetails(!scroll.gameObject.activeSelf);
            ui.GetComponent<ClassicLayout>().Apply();
            if (!scroll.gameObject.activeSelf) return;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }

        void SetDetails(bool expanded)
        {
            offerView.preferredHeight = expanded ? ExpandedOfferHeight : OfferHeight;
            offerView.scroll.gameObject.SetActive(expanded);
            detailsLabel.text = expanded ? "Hide details" : "What doubles?";
            detailsChevron.localRotation = Quaternion.Euler(0, 0, expanded ? 180 : 0);
        }

        internal void RefreshOffer()
        {
            if (ui.CurrentDialog != Route || visitEnds == 0) return;
            bool able = !watching && pendingSession == null && !ui.driver.NativeAdPresentation &&
                ui.Engine.CanStartBazaarPatron && (freeVisit || ui.RewardedAdProvider.Ready);
            watch.interactable = able;
            watchLabel.text = watching ? "Watching…" : pendingSession != null ? "Saving…" : freeVisit ? "Claim free" : "Watch ad to start";
            bool showAdIcon = !freeVisit && !watching && pendingSession == null;
            adIcon.SetActive(showAdIcon);
            watchLabel.rectTransform.anchoredPosition = new Vector2(showAdIcon ? 13 : 0, 0);
            string copy = pendingSession != null ? "Saving your boost…"
                : message ?? (!freeVisit && !watching && !able ? "Ad unavailable. Try again when one is ready." : "");
            status.text = copy;
            status.gameObject.SetActive(copy.Length != 0);
        }

        internal void AcceptOffer()
        {
            if (ui.CurrentDialog != Route || watching || pendingSession != null ||
                visitEnds == 0 || ui.driver.NativeAdPresentation || !ui.Engine.CanStartBazaarPatron) return;
            var session = ui.driver.Session;
            int generation = session.Engine.State.bazaarPatronGrants;
            if (freeVisit)
            {
                BeginGrant(session, generation, free: true);
                return;
            }

            var provider = ui.RewardedAdProvider;
            if (!provider.Ready) { RefreshOffer(); return; }
            int request = ++requestVersion;
            watching = true;
            message = null;
            RefreshOffer();
            try
            {
                provider.Show((completed, error) =>
                {
                    if (!this || request != requestVersion || ui.driver.Session != session ||
                        ui.RewardedAdProvider != provider || ui.CurrentDialog != Route) return;
                    watching = false;
                    requestVersion++;
                    if (completed) BeginGrant(session, generation, free: false);
                    else message = string.IsNullOrEmpty(error) ? "Ad closed early. You can try again." : error;
                    RefreshOffer();
                });
            }
            catch (Exception)
            {
                if (request != requestVersion) return;
                requestVersion++;
                watching = false;
                message = "Ad unavailable. You can try again.";
                RefreshOffer();
            }
        }

        void BeginGrant(RedesignLifecycle session, int generation, bool free)
        {
            pendingSession = session;
            pendingGeneration = generation;
            pendingFreeClaim = free;
            TryGrant();
        }

        void TryGrant()
        {
            if (ui.driver.Session != pendingSession) { pendingSession = null; return; }
            if (ui.driver.NativeAdPresentation || !pendingSession.CanMutate) return;
            var session = pendingSession;
            if (ui.driver.Command(e => pendingFreeClaim
                ? e.ClaimFreeBazaarPatron(pendingGeneration)
                : e.GrantBazaarPatron(pendingGeneration)))
            {
                pendingSession = null;
                if (ui.CurrentDialog == Route) ui.Close();
                RefreshCountdown();
            }
            else if (session.SaveFailure == null)
            {
                pendingSession = null;
                message = "This offer has ended.";
            }
        }

        internal void CloseVisit(bool first = false)
        {
            CancelAdRequest();
            visitEnds = 0;
            wait = first ? FirstVisitSeconds : UnityEngine.Random.Range(360f, 600f);
            freeVisit = UnityEngine.Random.Range(0, 100) < FreeVisitPercent;
            if (invitation) invitation.gameObject.SetActive(false);
        }

        internal void CancelAdRequest()
        {
            requestVersion++;
            watching = false;
            message = null;
        }

        void SuspendVisit()
        {
            if (visitEnds == 0 || ui.CurrentDialog == Route) return;
            CloseVisit();
            wait = InterruptedRetrySeconds;
        }

        void OnApplicationFocus(bool value) { focused = value; if (!value) SuspendVisit(); }
        void OnApplicationPause(bool value) { paused = value; if (value) SuspendVisit(); }
        void OnDisable() => CloseVisit();
    }
}
