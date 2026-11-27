using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    /// <summary>Projects committed progress onto existing Classic images and five saved decoration layers.</summary>
    public sealed partial class ClassicProgression : MonoBehaviour
    {
        public ClassicUI ui;
        public RedesignProductArt appearances;
        public Image[] shelves, rows;
        public Image stall;
        public Sprite[] stallLooks = Array.Empty<Sprite>();
        public Image prestigeBackground;
        public Sprite[] prestigeDistricts = Array.Empty<Sprite>();
        public RedesignShopVisuals shop;
        public TMP_Text summary;
        public GameObject counterSlogan;
        int stage = -1;
        Sprite backgroundUnderVeil;
        int[] looks = new int[8];
        public Sprite ProductSprite(int product) => ProductSprite(product, ui.Engine.ProductAppearance(product));
        internal Sprite ProductSprite(int product, int look) => appearances ? appearances.At(product, Math.Max(0, look)) : ui.productArt[product];
        public void Refresh()
        {
            if (!ui.driver.Initialized) return;
            RefreshPrestigeBackground();
            if (stall)
            {
                bool waitingForDialog = pendingStall >= 0 && ui.motion.dialogOpen && ui.Engine.State.runId == revealRun;
                var look = stallLooks[waitingForDialog ? pendingStall : ui.Engine.StallAppearance];
                if (stall.sprite != look) stall.sprite = look;
            }
            bool first = stage < 0;
            for (int i = 0; i < 8; i++)
            {
                int look = ui.Engine.ProductAppearance(i);
                shelves[i].sprite = rows[i].sprite = ProductSprite(i, look);
                if (!first && look > looks[i]) ui.motion.Pulse(shelves[i].rectTransform);
                looks[i] = look;
            }
            shop.Refresh(ui.Engine);
            stage = shop.DisplayedStage;
            if(counterSlogan)counterSlogan.SetActive(stage<3);
            summary.text = "TAP TO EARN";
        }

        internal void HoldPrestigeBackground(Sprite previous)
        {
            if (!prestigeBackground || !previous || previous == prestigeBackground.sprite) return;
            backgroundUnderVeil = previous;
            RefreshPrestigeBackground();
        }

        internal void ReleasePrestigeBackground()
        {
            if (!backgroundUnderVeil) return;
            backgroundUnderVeil = null;
            RefreshPrestigeBackground();
        }

        void RefreshPrestigeBackground()
        {
            if (!prestigeBackground || prestigeDistricts.Length == 0 || !ui.driver.Initialized) return;
            var completed = ui.Engine.State.completedPrestiges.Value;
            int last = prestigeDistricts.Length - 1;
            var sprite = backgroundUnderVeil ? backgroundUnderVeil : prestigeDistricts[completed >= last ? last : (int)completed];
            if (prestigeBackground.sprite != sprite) prestigeBackground.sprite = sprite;
        }
    }
}
