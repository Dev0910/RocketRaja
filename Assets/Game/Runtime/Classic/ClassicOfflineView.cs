using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    /// <summary>Only binds and animates the saved offline hierarchy; never constructs UI.</summary>
    public sealed class ClassicOfflineView : MonoBehaviour
    {
        public const float ActionHeight = 49, ActionBottom = 13, ActionGap = 8;
        public const float IllustrationHeight = 140;
        const float RewardDuration = .95f;
        public TMP_Text amount, rewardState, stored, storageState, adStatus, watchLabel;
        public Image timeFill, keeperPortrait, coinArt, playIcon;
        public Sprite savedCoins, doubledCoins;
        public GameObject savedCheck;
        public Button watch, proceed;
        public RectTransform scrollBody;
        public LayoutElement illustration;
        string receiptId;
        Amount baseReward, adBonus;
        bool showedDoubleReward;
        float rewardElapsed = -1;
        ClassicUI owner;
        string welcomedReceipt;
        float welcomeElapsed = -1;

        public float HiddenActionHeight => watch && !watch.gameObject.activeSelf ? ActionHeight + ActionGap : 0;

        public void FitIllustration(float shortfall)
        {
            if (!illustration) return;
            float height = Mathf.Max(86, IllustrationHeight - shortfall);
            if (!Mathf.Approximately(illustration.preferredHeight, height))
                illustration.minHeight = illustration.preferredHeight = height;
        }

        public void Refresh(ClassicUI ui, bool watching, string message, bool ready)
        {
            owner = ui;
            var receipt = ui.Engine.State.offline;
            var data = new OfflineTimeline(receipt, ui.Engine.State.cardLevels[25]);
            bool fresh = receiptId != receipt.id;
            receiptId = receipt.id;
            bool doubled = receipt.adRewarded;
            bool reduced = ui.Engine.State.reducedMotion;
            baseReward = receipt.amount;
            adBonus = receipt.AdBonus;
            bool fullDouble = receipt.bazaarPatronBonus.CompareTo(Amount.Zero) == 0;
            if (fresh || !doubled || reduced) rewardElapsed = -1;
            // Refresh can be called again while the count is playing. Start only when
            // this visible receipt changes from the base reward to a saved double reward.
            if (!fresh && doubled && !showedDoubleReward && !reduced && gameObject.activeInHierarchy)
                rewardElapsed = 0;
            showedDoubleReward = doubled;
            if (rewardElapsed < 0) ShowAmount(doubled ? baseReward + adBonus : baseReward);
            rewardState.text = doubled ? (fullDouble ? "2× reward saved" : "Ad bonus saved") : "Already saved";
            coinArt.sprite = doubled ? doubledCoins : savedCoins;
            savedCheck.SetActive(doubled && rewardElapsed < 0);
            stored.text = OfflineTimeline.Duration(data.Stored) + " / " + OfflineTimeline.Duration(data.Cap);
            storageState.text = data.Capped ? "Storage full" : "Stored";
            float storedFraction = (float)(data.Stored / data.Cap);
            if (fresh && gameObject.activeInHierarchy && !reduced)
                timeFill.fillAmount = 0;
            ui.motion.Fill(timeFill, storedFraction);

            watch.gameObject.SetActive(!doubled);
            var proceedRect = (RectTransform)proceed.transform;
            proceedRect.anchoredPosition = new Vector2(0, ActionBottom + (doubled ? 0 : ActionHeight + ActionGap));
            scrollBody.offsetMin = new Vector2(scrollBody.offsetMin.x, proceedRect.offsetMax.y + 8);
            watch.interactable = ready && !watching && receipt.HasPendingPopup && !doubled && ui.driver.Session.CanMutate;
            ui.SetButtonSkin(watch, watch.interactable);
            watchLabel.text = watching ? "Watching ad…" : watch.interactable
                ? (fullDouble ? "Watch ad - 2x reward" : "Watch ad - add " + "₹" + adBonus)
                : "Ad not ready";
            watchLabel.color = watch.interactable ? new Color32(255, 244, 219, 255) : ClassicControl.DisabledTextColor;
            playIcon.color = watchLabel.color;
            adStatus.text = message ?? "";
            adStatus.transform.parent.gameObject.SetActive(!doubled && !string.IsNullOrEmpty(message));
        }

        void ShowAmount(Amount value)
        {
            string label = "₹" + value;
            if (amount.text != label) amount.text = label;
        }

        void AnimateReward()
        {
            if (rewardElapsed < 0) return;
            bool reduced = owner.Engine.State.reducedMotion;
            rewardElapsed += Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (!reduced && rewardElapsed < RewardDuration)
            {
                float progress = Mathf.SmoothStep(0, 1, rewardElapsed / RewardDuration);
                ShowAmount(baseReward + adBonus * progress);
                return;
            }
            rewardElapsed = -1;
            ShowAmount(baseReward + adBonus);
            savedCheck.SetActive(true);
            if (reduced) return;
            owner.motion.Pulse(amount.rectTransform);
            owner.motion.Burst(coinArt.rectTransform, tier: 2, count: 7, radiusScale: .85f);
        }

        void OnDisable() => rewardElapsed = -1;

        void LateUpdate()
        {
            if (!owner || owner.Engine == null || owner.CurrentDialog != "Offline" || owner.driver.NativeAdPresentation) return;
            AnimateReward();
            if (!keeperPortrait || !Application.isFocused) return;

            var frames = owner.motion.keeperWelcome;
            if (frames.Length == 0) return;
            var receipt = owner.Engine.State.offline;
            if (receipt.HasPendingPopup && welcomedReceipt != receipt.id)
            {
                welcomedReceipt = receipt.id;
                welcomeElapsed = 0;
            }
            if (!receipt.HasPendingPopup || owner.motion.reduced) welcomeElapsed = -1;

            var frame = welcomeElapsed >= 0 ? ClassicMotion.FrameAt(frames, welcomeElapsed) : null;
            if (frame) welcomeElapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            else
            {
                frame = keeperPortrait.sprite;
                welcomeElapsed = -1;
            }
            if (keeperPortrait.overrideSprite != frame) keeperPortrait.overrideSprite = frame;
        }
    }
}
