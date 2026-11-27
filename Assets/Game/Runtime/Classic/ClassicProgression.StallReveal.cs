using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicProgression
    {
        public Image retiringStall, stallSweep;
        public CanvasGroup stallReceipt;
        public TMP_Text stallReceiptText;

        static readonly string[] StallNames = {
            "Roadside Cart", "Bamboo Stand", "Timber Booth", "Covered Market Stall", "Open Shelves",
            "Tilefront Shop", "Festival Showroom", "Merchant House", "Palace Arcade", "Raja Flagship"
        };
        const float RevealSeconds = .68f, ReceiptSeconds = 1.8f;
        int pendingStall = -1;
        float revealAt = -1, receiptAt = -1;
        string revealRun;
        bool stallFocused = true, stallPaused;

        internal bool QueueStallReveal(int previous)
        {
            if (!stall || !retiringStall || !stallSweep || !stallReceipt || !stallReceiptText ||
                ui.Engine.StallAppearance <= previous)
                return false;

            revealRun = ui.Engine.State.runId;
            // Purchases behind the same product dialog share a reveal at its close.
            if (pendingStall < 0) pendingStall = previous;
            return true;
        }

        void LateUpdate()
        {
            if (pendingStall < 0 && revealAt < 0 && receiptAt < 0) return;
            var driver = ui.driver;
            if (!driver.Initialized || ui.Engine.State.runId != revealRun)
            {
                CancelStallReveal();
                return;
            }
            if (!stallFocused || stallPaused || !driver.Session.CanMutate || driver.NativeAdPresentation || ui.motion.dialogOpen)
            {
                FinishStallSweep();
                HideStallReceipt();
                return;
            }

            float now = Time.unscaledTime;
            bool reduced = ui.motion.reduced;
            if (pendingStall >= 0)
            {
                stall.sprite = stallLooks[ui.Engine.StallAppearance];
                HideStallReceipt();
                if (reduced)
                {
                    FinishStallSweep();
                    ShowStallReceipt(now, true);
                }
                else
                {
                    retiringStall.sprite = stallLooks[pendingStall];
                    stall.type = Image.Type.Filled;
                    stall.fillMethod = Image.FillMethod.Vertical;
                    stall.fillOrigin = (int)Image.OriginVertical.Bottom;
                    retiringStall.gameObject.SetActive(true);
                    stallSweep.gameObject.SetActive(true);
                    revealAt = now;
                }
                pendingStall = -1;
            }

            if (revealAt >= 0)
            {
                float time = (now - revealAt) / RevealSeconds;
                if (reduced || time >= 1)
                {
                    FinishStallSweep();
                    ShowStallReceipt(now, reduced);
                }
                else
                {
                    float edge = Mathf.SmoothStep(0, 1, time);
                    stall.fillAmount = edge;
                    retiringStall.fillAmount = 1 - edge;
                    stallSweep.rectTransform.anchoredPosition = Vector2.up * (edge * stall.rectTransform.rect.height);
                    var color = stallSweep.color;
                    color.a = .85f * Mathf.Sin(time * Mathf.PI);
                    stallSweep.color = color;
                }
            }

            if (receiptAt >= 0)
            {
                float age = now - receiptAt;
                if (age >= ReceiptSeconds) HideStallReceipt();
                else stallReceipt.alpha = reduced ? 1 : Mathf.Clamp01(Mathf.Min(age / .12f, (ReceiptSeconds - age) / .24f));
            }
        }

        void ShowStallReceipt(float now, bool reduced)
        {
            receiptAt = now;
            stallReceiptText.text = "Stall upgraded · " + StallNames[ui.Engine.StallAppearance];
            stallReceipt.alpha = reduced ? 1 : 0;
            stallReceipt.gameObject.SetActive(true);
            if (ui.audioFeedback) ui.audioFeedback.Feedback("reward");
            if (reduced) return;

            var rect = stall.rectTransform;
            var left = rect.rect.min + Vector2.Scale(rect.rect.size, new Vector2(.19f, .78f));
            var right = rect.rect.min + Vector2.Scale(rect.rect.size, new Vector2(.81f, .78f));
            ui.motion.Burst(rect.TransformPoint(left), 0, 7, .52f);
            ui.motion.Burst(rect.TransformPoint(right), 0, 7, .52f);
            ui.motion.CelebrateKeeper();
        }

        void FinishStallSweep()
        {
            if (revealAt < 0) return;
            revealAt = -1;
            stall.fillAmount = 1;
            stall.type = Image.Type.Simple;
            retiringStall.gameObject.SetActive(false);
            retiringStall.sprite = null;
            stallSweep.gameObject.SetActive(false);
        }

        void HideStallReceipt()
        {
            if (receiptAt < 0) return;
            receiptAt = -1;
            stallReceipt.gameObject.SetActive(false);
        }

        void CancelStallReveal()
        {
            pendingStall = -1;
            FinishStallSweep();
            HideStallReceipt();
        }

        void OnApplicationFocus(bool value) => stallFocused = value;
        void OnApplicationPause(bool value) => stallPaused = value;
        void OnDisable() => CancelStallReveal();
    }
}
