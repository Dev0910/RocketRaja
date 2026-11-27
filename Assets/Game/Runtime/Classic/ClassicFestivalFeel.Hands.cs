using System;
using RocketRaja.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicFestivalFeel
    {
        const int HelpingHands = 1;
        const int HandCount = 2;
        public Image[] handTrails = Array.Empty<Image>(), handImpacts = Array.Empty<Image>();

        readonly double[] handContactAt = new double[HandCount];
        double handsUntil, nextHandTapAt, handInterval;
        string handsRevision;
        int nextHand;

        void HideHands()
        {
            handsUntil = 0;
            SetHandsVisible(false);
        }

        void SetHandsVisible(bool visible)
        {
            foreach (var hand in hands) hand.gameObject.SetActive(visible);
            foreach (var trail in handTrails) trail.gameObject.SetActive(visible);
            foreach (var impact in handImpacts) impact.gameObject.SetActive(visible);
        }

        void AnimateHands(RedesignState state, bool visible)
        {
            double until = state.activeUntil[HelpingHands];
            double scheduled = state.nextHandsAt[HelpingHands];
            if (!visible || until <= state.now || scheduled <= 0 || !ui.Engine.SkillOwned(HelpingHands) || hands.Length != HandCount ||
                handTrails.Length != HandCount || handImpacts.Length != HandCount)
            {
                if (handsUntil > 0) HideHands();
                return;
            }

            // The engine advances its deadline when an auto-tap settles. The visuals only read it.
            bool restart = handsUntil != until || scheduled < nextHandTapAt;
            if (restart || handsRevision != state.commandRevision.digits)
            {
                handInterval = 1 / ui.Engine.PreviewSkill(HelpingHands).power;
                handsRevision = state.commandRevision.digits;
            }
            if (restart)
            {
                handsUntil = until;
                nextHand = 0;
                nextHandTapAt = scheduled;
                for (int i = 0; i < HandCount; i++) handContactAt[i] = double.NegativeInfinity;
            }
            else if (scheduled > nextHandTapAt)
            {
                double contact = Math.Min(state.now, Math.Max(nextHandTapAt, scheduled - handInterval));
                // Keep alternating after a slow frame without replaying all the missed effects.
                double elapsedTaps = 1 + Math.Max(0, Math.Round((contact - nextHandTapAt) / handInterval));
                int struck = (int)((nextHand + elapsedTaps - 1) % HandCount);
                nextHand = 1 - struck;
                handContactAt[struck] = contact;
                if (elapsedTaps > 1) handContactAt[nextHand] = contact - handInterval;
                nextHandTapAt = scheduled;
                // The impact rect stays at the fingertip's contact point as the hand rebounds.
                if (state.now - contact < .1)
                    ui.PlayHelpingHandsTap(handImpacts[struck].rectTransform.position);
            }

            float interval = (float)handInterval;
            float scale = Mathf.Lerp(.67f, 1, Mathf.InverseLerp(200, 390, scene.rect.height));
            for (int i = 0; i < HandCount; i++)
            {
                double tapAt = nextHandTapAt + (i == nextHand ? 0 : handInterval);
                float untilTap = tapAt <= until + 0.00001 ? (float)(tapAt - state.now) : float.PositiveInfinity;
                PoseHand(i, interval, untilTap, (float)(state.now - handContactAt[i]), scale);
            }
            if (restart) SetHandsVisible(true);
        }

        void PoseHand(int index, float interval, float untilTap, float sinceTap, float scale)
        {
            float strikeDuration = Mathf.Min(.105f, interval * .75f);
            float strike = 1 - Mathf.Clamp01(untilTap / strikeDuration);
            float rebound = Mathf.Clamp01((sinceTap - .017f) / Mathf.Min(.105f, interval * .95f));
            float lift = strike > 0 ? 1 - strike * strike * strike : Smooth(rebound);
            float compression = strike > 0 ? 0 : 1 - Smooth(rebound);
            float side = index == 0 ? -1 : 1;
            float travel = Mathf.Lerp(15, 24, Mathf.InverseLerp(.0625f, .25f, interval));
            var hand = hands[index];
            var rect = hand.rectTransform;
            rect.anchoredPosition = new Vector2(side * 11, travel) * (lift * scale);
            rect.localRotation = Quaternion.Euler(0, 0, side * Mathf.Lerp(-5, 8, lift));
            float stretch = 4 * strike * (1 - strike);
            rect.localScale = new Vector3(1 + .09f * compression - .05f * stretch, 1 - .13f * compression + .11f * stretch, 1) * scale;
            hand.color = new Color(1, 1, 1, 1 - .22f * lift);

            var trail = handTrails[index];
            trail.rectTransform.anchoredPosition = rect.anchoredPosition + new Vector2(-side * 6, 9) * scale;
            trail.rectTransform.localRotation = Quaternion.Euler(0, 0, -side * 22);
            trail.rectTransform.localScale = Vector3.one * scale;
            trail.color = new Color(1, .9f, .59f, .8f * stretch);

            float impactAge = Mathf.Clamp01(sinceTap / Mathf.Min(.13f, interval * 1.4f));
            var impact = handImpacts[index];
            impact.rectTransform.sizeDelta = Vector2.Lerp(new Vector2(9, 4), new Vector2(33, 12), Smooth(impactAge)) * scale;
            impact.color = new Color(1, .83f, .45f, .85f * (1 - impactAge));
        }
    }
}
