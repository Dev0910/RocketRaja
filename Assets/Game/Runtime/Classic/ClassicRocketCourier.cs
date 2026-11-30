using System;
using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [DefaultExecutionOrder(106)]
    public sealed class ClassicRocketCourier : MonoBehaviour
    {
        public const string Route = "RocketCourier";
        public const float FlightSeconds = 12f;
        public const int FreeVisitPercent = 10;
        const float FirstVisitSeconds = 12f, InterruptedRetrySeconds = 8f, StationarySeconds = 20f;
        const float SparkLifetime = .68f, SparkInterval = .042f;
        public const int SparkCount = 17;

        public ClassicUI ui;
        public RectTransform sky, invitation, portrait;
        public Image[] sparks;
        public TMP_Text cash, disclosure, status, claimLabel;
        public Button cashChoice, kajuChoice, claim;
        public Image cashMarker, kajuMarker;
        public GameObject adIcon;

        RedesignLifecycle observedSession, grantSession;
        RocketCourierQuote offer, grantQuote;
        RocketCourierReward selected, grantReward;
        float wait, flightTime;
        int requestVersion;
        bool flying, freeVisit, watching, focused = true, paused;
        string message;

        internal bool IsFlying => flying;
        bool CanSchedule => ui.driver.Initialized && focused && !paused && !ui.driver.NativeAdPresentation &&
            ui.CurrentDialog == "" && grantQuote == null && ui.Engine.CanOfferRocketCourier &&
            !ui.Engine.State.offline.HasPendingPopup;
        bool Eligible => CanSchedule && ui.driver.Session.GameplayInputEnabled &&
            (!ui.bazaarPatron || !ui.bazaarPatron.HasActiveVisit);
        bool AdReady => !ui.driver.NativeAdPresentation && ui.RewardedAdProvider.Ready;

        void LateUpdate()
        {
            var session = ui.driver.Session;
            if (session != observedSession)
            {
                observedSession = session;
                grantQuote = null;
                grantSession = null;
                Interrupt();
                wait = FirstVisitSeconds;
            }

            if (grantQuote != null) Settle();
            if (!flying && CanSchedule) wait = Mathf.Max(0, wait - Time.unscaledDeltaTime);
            if (!Eligible)
            {
                if (flying) EndFlight(interrupted: true);
                return;
            }

            if (!flying)
            {
                if (wait > 0) return;
                BeginFlight(UnityEngine.Random.Range(0, 100) < FreeVisitPercent);
            }
            bool stationary = ui.motion.reduced;
            UpdatePose(flightTime, stationary);
            flightTime += Time.unscaledDeltaTime;
            if (flightTime >= (stationary ? StationarySeconds : FlightSeconds)) EndFlight();
        }

        void BeginFlight(bool free)
        {
            freeVisit = free;
            flying = true;
            flightTime = 0;
            sky.gameObject.SetActive(true);
        }

        void EndFlight(bool interrupted = false)
        {
            flying = false;
            if (sky) sky.gameObject.SetActive(false);
            wait = interrupted ? InterruptedRetrySeconds : UnityEngine.Random.Range(480f, 720f);
        }

        internal bool PrepareOffer()
        {
            if (!flying || !Eligible) return false;
            offer = ui.Engine.QuoteRocketCourier(freeVisit);
            if (offer == null) return false;
            selected = RocketCourierReward.Cash;
            message = null;
            EndFlight();
            return true;
        }

        internal void Select(RocketCourierReward reward)
        {
            if (ui.CurrentDialog != Route || offer == null || watching || grantQuote != null) return;
            selected = reward;
            RefreshOffer();
        }

        internal void RefreshOffer()
        {
            if (ui.CurrentDialog != Route || offer == null) return;
            bool editable = !watching && grantQuote == null && !ui.driver.NativeAdPresentation;
            cash.text = "₹" + offer.Cash;
            cashChoice.interactable = kajuChoice.interactable = editable;
            cashMarker.enabled = selected == RocketCourierReward.Cash;
            kajuMarker.enabled = selected == RocketCourierReward.KajuKatli;
            claim.interactable = editable && ui.Engine.CanOfferRocketCourier && (offer.Free || AdReady);
            disclosure.text = offer.Free ? "Pick one reward and claim it free." : "Pick one reward and watch an ad.";
            adIcon.SetActive(!offer.Free);
            claimLabel.rectTransform.offsetMin = new Vector2(offer.Free ? 6 : 26, 6);
            claimLabel.text = watching ? "Watching…" : grantQuote != null ? "Saving…" : offer.Free ? "Claim free" : "Watch ad";
            status.text = message ?? (!offer.Free && editable && !AdReady ? "Ad unavailable. Try again when one is ready." : "");
            status.gameObject.SetActive(status.text.Length > 0);
        }

        internal void AcceptOffer()
        {
            if (ui.CurrentDialog != Route || offer == null || watching || grantQuote != null ||
                ui.driver.NativeAdPresentation || !ui.Engine.CanOfferRocketCourier) return;

            var session = ui.driver.Session;
            var quote = offer;
            var reward = selected;
            if (quote.Free)
            {
                BeginGrant(session, quote, reward);
                return;
            }
            if (!AdReady) { RefreshOffer(); return; }

            var provider = ui.RewardedAdProvider;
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
                    requestVersion++;
                    watching = false;
                    if (completed) BeginGrant(session, quote, reward);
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

        void BeginGrant(RedesignLifecycle session, RocketCourierQuote quote, RocketCourierReward reward)
        {
            grantSession = session;
            grantQuote = quote;
            grantReward = reward;
            Settle();
        }

        void Settle()
        {
            if (ui.driver.Session != grantSession)
            {
                grantSession = null;
                grantQuote = null;
                return;
            }
            if (ui.driver.NativeAdPresentation || !grantSession.CanMutate) return;
            if (ui.driver.Command(e => e.GrantRocketCourier(grantQuote, grantReward, adCompleted: !grantQuote.Free)))
            {
                grantSession = null;
                grantQuote = null;
                if (ui.CurrentDialog == Route) ui.Close();
                if (ui.audioFeedback) ui.audioFeedback.Feedback("reward");
            }
            else if (grantSession.SaveFailure == null)
            {
                grantSession = null;
                grantQuote = offer = null;
                if (ui.CurrentDialog == Route) ui.Close();
            }
        }

        internal void Interrupt(bool keepFlight = false)
        {
            requestVersion++;
            offer = null;
            watching = false;
            message = null;
            if (flying && !keepFlight) EndFlight(interrupted: true);
        }

        readonly struct FlightArea
        {
            public readonly float Inset, Span, Ceiling, Floor, Start, Exhaust;

            public FlightArea(float width, float height, Vector2 size)
            {
                Inset = size.x * .5f + 75;
                Span = width + 2 * Inset;
                Ceiling = 60 + size.y * .5f;
                Floor = Mathf.Max(Ceiling, height - 38 - size.y * .5f);
                Start = Mathf.Max(Mathf.Min(Floor, 107 + size.y * .5f), Mathf.Lerp(Ceiling, Floor, .31f));
                Exhaust = size.x * .5f - 10;
            }
        }

        readonly struct FlightPose
        {
            public readonly Vector2 Position;
            public readonly float Angle, Scale;

            public FlightPose(Vector2 position, float angle, float scale) =>
                (Position, Angle, Scale) = (position, angle, scale);
        }

        // Canvas Y goes up, so height and slope are inverted from the approved preview's screen coordinates.
        static FlightPose Pose(float time, FlightArea area)
        {
            float t = Mathf.Clamp01(time / FlightSeconds);
            float across = t + .64f * Mathf.Sin(2 * Mathf.PI * t) / (2 * Mathf.PI);
            const float diveEnd = .55f;
            bool descending = across < diveEnd;
            float section = descending ? diveEnd : 1 - diveEnd;
            float phase = (descending ? across : across - diveEnd) / section;
            float from = descending ? area.Start : area.Floor;
            float rise = (descending ? area.Floor : area.Ceiling) - from;
            float approach = Mathf.Sin(Mathf.PI * across);
            float depth = from + rise * .5f * (1 - Mathf.Cos(Mathf.PI * phase)) +
                3 * approach * Mathf.Sin(10 * Mathf.PI * t);
            float slope = rise * Mathf.PI * Mathf.Sin(Mathf.PI * phase) / (2 * area.Span * section);
            return new FlightPose(new Vector2(across * area.Span - area.Inset, -depth),
                -Mathf.Clamp(Mathf.Atan(slope) * Mathf.Rad2Deg, -28, 26), .88f + .2f * approach);
        }

        void UpdatePose(float time, bool stationary)
        {
            var area = new FlightArea(sky.rect.width, sky.rect.height, invitation.sizeDelta);
            var pose = stationary
                ? new FlightPose(new Vector2(sky.rect.width * .65f, -(area.Ceiling + area.Floor) * .5f), 0, 1)
                : Pose(time, area);
            invitation.anchoredPosition = pose.Position;
            portrait.localRotation = Quaternion.Euler(0, 0, pose.Angle);
            portrait.localScale = new Vector3(pose.Scale, pose.Scale, 1);
            UpdateSparks(time, area, stationary);
        }

        static readonly Color32[] SparkColors = { new Color32(255, 242, 185, 255),
            new Color32(255, 196, 86, 255), new Color32(244, 138, 66, 255) };

        void UpdateSparks(float time, FlightArea area, bool stationary)
        {
            int newest = Mathf.FloorToInt(time / SparkInterval);
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = sparks[i];
                int index = newest - i;
                float age = (time - index * SparkInterval) / SparkLifetime;
                bool visible = !stationary && index >= 0 && age < 1;
                spark.enabled = visible;
                if (!visible) continue;

                var pose = Pose(index * SparkInterval, area);
                float radians = pose.Angle * Mathf.Deg2Rad;
                var heading = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                var below = new Vector2(heading.y, -heading.x);
                float spread = 9 * pose.Scale + Mathf.Sin(index * 2.4f) * (2 + 10 * age);
                var rect = spark.rectTransform;
                rect.anchoredPosition = pose.Position - heading * (area.Exhaust * pose.Scale + 3 + 31 * age) +
                    below * spread + Vector2.down * (9 * age * age);
                rect.localRotation = Quaternion.Euler(0, 0, pose.Angle);
                int tint = index % SparkColors.Length;
                rect.sizeDelta = new Vector2((6 + tint * 2.5f) * (1 - .72f * age), (1.6f + tint * .55f) * (1 - .55f * age));
                Color color = SparkColors[tint];
                color.a = .94f * Mathf.Pow(1 - age, 1.35f);
                spark.color = color;
            }
        }

        void OnApplicationFocus(bool value) { focused = value; if (!value && flying) EndFlight(interrupted: true); }
        void OnApplicationPause(bool value) { paused = value; if (value && flying) EndFlight(interrupted: true); }
        void OnDisable() => Interrupt();
    }
}
