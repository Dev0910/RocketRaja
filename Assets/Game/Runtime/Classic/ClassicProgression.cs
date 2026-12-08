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
        bool holdingPrestigeScene;
        int[] looks = new int[8];
        public Sprite ProductSprite(int product) => ProductSprite(product, ui.Engine.ProductAppearance(product));
        internal Sprite ProductSprite(int product, int look) => appearances ? appearances.At(product, Math.Max(0, look)) : ui.productArt[product];
        public void Refresh()
        {
            if (!ui.driver.Initialized || holdingPrestigeScene) return;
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
                ui.shelfProducts[i].SetActive(ui.Engine.State.products[i] > 0);
                if (!first && look > looks[i]) ui.motion.Pulse(shelves[i].rectTransform);
                looks[i] = look;
            }
            shop.Refresh(ui.Engine);
            stage = shop.DisplayedStage;
            if(counterSlogan)counterSlogan.SetActive(stage<3);
            summary.text = "TAP TO EARN";
        }

        internal void HoldPrestigeScene()
        {
            holdingPrestigeScene = true;
        }

        internal void ReleasePrestigeScene()
        {
            if (!holdingPrestigeScene) return;
            holdingPrestigeScene = false;
            Refresh();
        }

        internal Sprite PrestigeDistrict
        {
            get
            {
                if (prestigeDistricts.Length == 0 || !ui.driver.Initialized) return null;
                var completed = ui.Engine.State.completedPrestiges.Value;
                int last = prestigeDistricts.Length - 1;
                return prestigeDistricts[completed >= last ? last : (int)completed];
            }
        }

        void RefreshPrestigeBackground()
        {
            var sprite = PrestigeDistrict;
            if (prestigeBackground && sprite && prestigeBackground.sprite != sprite) prestigeBackground.sprite = sprite;
        }
    }
}
