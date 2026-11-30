using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [Serializable] public sealed class ClassicInfoFit { public LayoutElement layout; public TMP_Text copy, values; [NonSerialized] public string lastText; [NonSerialized] public float lastWidth; }
    /// <summary>Responsive constraints for existing Editor-authored geometry; never assembles UI.</summary>
    [ExecuteAlways]
    public sealed class ClassicLayout : MonoBehaviour
    {
        public ClassicUI ui;
        public RectTransform safe,world,panels,income,skills;
        public ClassicInfoFit[] infoRows=Array.Empty<ClassicInfoFit>();
        public Graphic[] touchGraphics=Array.Empty<Graphic>();
        RectTransform nextDisplay;
        RectTransform cashLabel,shopName,cashCaption;
        Vector2 cashMin,cashMax,nameMin,nameMax,captionPosition;
        ShopLabelFit captionLine, tapLine;
        RectTransform[] shelfSlots,shelfNames;
        Graphic[] shelfHits;
        ShopLabelFit[] shelfLines;
        Graphic counterHit;
        Vector4 counterPadding;
        LayoutElement[] prestigeRows;
        static readonly (string Name, float Tall, float Compact)[] PrestigeRows =
        {
            ("Stall journey", 190, 98),
            ("Next run bonuses", 97, 76),
            ("Run progress", 97, 76),
            ("Resets", 64, 56),
            ("Keeps", 70, 63)
        };

        readonly struct ShopLabelFit
        {
            readonly TMP_Text label;
            readonly Vector4 authoredMargin;

            public ShopLabelFit(TMP_Text label)
            {
                this.label = label;
                authoredMargin = label ? label.margin : Vector4.zero;
            }

            public void Apply(float minimumHeight)
            {
                if (!label) return;
                var margin = authoredMargin;
                float available = label.rectTransform.rect.height - margin.y - margin.w;
                float padding = Mathf.Max(0, minimumHeight - available) * .5f;
                // Give TextMeshPro room for its line metrics without moving the plaque or hit area.
                margin.y -= padding;
                margin.w -= padding;
                if (label.margin != margin) label.margin = margin;
            }
        }

        void LateUpdate()=>Apply();
        public void Apply()
        {
            if(!ui||!safe||safe.rect.height<=0)return;
            const float compactIncomeHeight=65,compactIncomeBottom=86,homeGap=6;
            float height=safe.rect.height,worldHeight=Mathf.Clamp(height*(height<600?.5f:.51f),220,470),edge=1-worldHeight/height;
            if(height<600&&ui.panels.Length>0&&ui.panels[0].root)
            {
                if(!nextDisplay)nextDisplay=ui.panels[0].root.transform.Find("Next display") as RectTransform;
                if(nextDisplay)
                {
                    float other=height<600?compactIncomeBottom+compactIncomeHeight:88+77;
                    float homeHeight=-nextDisplay.offsetMax.y+nextDisplay.rect.height+other+homeGap;
                    worldHeight=Mathf.Min(worldHeight,Mathf.Max(160,height-panels.offsetMin.y-homeHeight));
                    edge=1-worldHeight/height;
                }
            }
            world.anchorMin=new Vector2(0,edge);panels.anchorMax=new Vector2(1,edge);
            ExtendShopBackdrop();
            bool compact=height<600||panels.rect.height<230;income.sizeDelta=new Vector2(income.sizeDelta.x,compact?compactIncomeHeight:77);income.anchoredPosition=new Vector2(0,compact?compactIncomeBottom:88);skills.sizeDelta=new Vector2(0,82);
            if(Application.isPlaying&&(!cashLabel||!shopName||!cashCaption))
            {
                foreach(var binding in ui.textBindings)
                {
                    if(binding.key=="cash"&&binding.text)cashLabel=binding.text.rectTransform;
                    if(binding.key=="shop-name"&&binding.text)shopName=binding.text.rectTransform;
                }
                cashCaption=world.Find("Cash caption") as RectTransform;
                if(cashLabel&&shopName&&cashCaption)
                {
                    cashMin=cashLabel.offsetMin;cashMax=cashLabel.offsetMax;
                    nameMin=shopName.offsetMin;nameMax=shopName.offsetMax;captionPosition=cashCaption.anchoredPosition;
                    captionLine = new ShopLabelFit(cashCaption.GetComponent<TMP_Text>());
                    tapLine = new ShopLabelFit(ui.progression ? ui.progression.summary : null);
                }
            }
            if(Application.isPlaying&&cashLabel&&shopName&&cashCaption)
            {
                float cashHeight=(cashLabel.anchorMax.y-cashLabel.anchorMin.y)*worldHeight+cashMax.y-cashMin.y;
                float nameHeight=(shopName.anchorMax.y-shopName.anchorMin.y)*worldHeight+nameMax.y-nameMin.y;
                float cashExtra=Mathf.Max(0,34-cashHeight),nameExtra=Mathf.Max(0,24-nameHeight);
                cashLabel.offsetMin=cashMin+Vector2.down*cashExtra;
                var progression = ui.progression;
                // The upgraded stalls share a higher signboard than the starter canvas.
                bool upgradedSign = progression && progression.stall && progression.stallLooks.Length > 0
                    && progression.stall.sprite != progression.stallLooks[0];
                var signShift = Vector2.up * (upgradedSign ? worldHeight * .015f : 0);
                shopName.offsetMin=nameMin+signShift+Vector2.down*(nameExtra*.5f);
                shopName.offsetMax=nameMax+signShift+Vector2.up*(nameExtra*.5f);
                cashCaption.anchoredPosition=captionPosition+Vector2.down*(cashExtra*.5f);
                // On the shortest shop layouts the rupee amount uses the available header space.
                bool showCaption = worldHeight >= 220;
                if (cashCaption.gameObject.activeSelf != showCaption) cashCaption.gameObject.SetActive(showCaption);
                if (showCaption) captionLine.Apply(14);
                tapLine.Apply(23);
            }
            foreach(var graphic in touchGraphics)
            {
                if(!graphic||!graphic.gameObject.activeInHierarchy)continue;
                var rect=graphic.rectTransform.rect;
                float x=Mathf.Max(0,(48-rect.width)*.5f),y=Mathf.Max(0,(48-rect.height)*.5f);
                graphic.raycastPadding=new Vector4(-x,-y,-x,-y);
            }
            if(Application.isPlaying)PartitionShelfHits();
            foreach(var row in infoRows)
            {
                if(!row.layout||!row.copy||row.copy.rectTransform.rect.width<20)continue;
                string signature=row.copy.text+"|"+(row.values?row.values.text:"");
                if(row.lastText==signature&&Mathf.Approximately(row.lastWidth,row.copy.rectTransform.rect.width))continue;row.lastText=signature;row.lastWidth=row.copy.rectTransform.rect.width;
                float preferred=Mathf.Max(70,row.copy.GetPreferredValues(row.copy.text,row.copy.rectTransform.rect.width,0).y+52);
                if(row.values)preferred=Mathf.Max(preferred,row.values.GetPreferredValues(row.values.text,row.values.rectTransform.rect.width,0).y+52);
                row.layout.minHeight=row.layout.preferredHeight=preferred;
            }
            foreach(var dialog in ui.dialogs)
            {
                var area=(RectTransform)dialog.window.parent;area.anchorMin=safe.anchorMin;area.anchorMax=safe.anchorMax;
                if(dialog.route=="CardDetail")continue;
                if(dialog.scroll&&dialog.scroll.content)
                {
                    var body=(RectTransform)dialog.scroll.transform;
                    // Authored fixed-content dialogs retain their correct size while inactive in Edit Mode.
                    // Unity's inactive LayoutGroup otherwise reports zero preferred height.
                    float desired=dialog.preferredHeight>0?dialog.preferredHeight:LayoutUtility.GetPreferredHeight(dialog.scroll.content)+body.offsetMin.y-body.offsetMax.y;
                    if (dialog.route == "Offline" && ui.offlineView) desired -= ui.offlineView.HiddenActionHeight;
                    dialog.window.anchorMin=new Vector2(0,.5f);dialog.window.anchorMax=new Vector2(1,.5f);dialog.window.pivot=new Vector2(.5f,.5f);dialog.window.sizeDelta=new Vector2(0,Mathf.Min(area.rect.height,Mathf.Max(220,desired)));dialog.window.anchoredPosition=Vector2.zero;
                    if (dialog.route == "Prestige" && dialog.preferredHeight > 0) FitPrestigeContent(dialog, desired);
                    if (dialog.route == "Offline" && ui.offlineView) ui.offlineView.FitIllustration(desired - dialog.window.rect.height);
                }
            }
        }

        void FitPrestigeContent(ClassicView dialog, float desiredHeight)
        {
            if (prestigeRows == null || prestigeRows.Length != PrestigeRows.Length || !prestigeRows[0])
            {
                prestigeRows = new LayoutElement[PrestigeRows.Length];
                for (int i = 0; i < PrestigeRows.Length; i++)
                    prestigeRows[i] = dialog.scroll.content.Find(PrestigeRows[i].Name)?.GetComponent<LayoutElement>();
            }
            float compact = Mathf.Clamp01((desiredHeight - dialog.window.rect.height) / 132);
            for (int i = 0; i < prestigeRows.Length; i++)
            {
                var row = prestigeRows[i];
                float height = Mathf.Lerp(PrestigeRows[i].Tall, PrestigeRows[i].Compact, compact);
                if (row && !Mathf.Approximately(row.preferredHeight, height)) row.minHeight = row.preferredHeight = height;
            }
        }

        void ExtendShopBackdrop()
        {
            if (!ui.progression || !ui.progression.prestigeBackground) return;
            var viewport = (RectTransform)ui.transform;
            var bottomLeft = world.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            var topRight = world.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            var worldBounds = world.rect;
            // These two non-interactive layers fill the shop. Extend their sides and top to
            // the viewport so the safe-area layout can still keep the stall and controls inset.
            var min = new Vector2(Mathf.Min(0, bottomLeft.x - worldBounds.xMin), 0);
            var max = new Vector2(Mathf.Max(0, topRight.x - worldBounds.xMax), Mathf.Max(0, topRight.y - worldBounds.yMax));
            ExtendBackdropLayer(ui.progression.prestigeBackground.rectTransform, min, max);
            if (ui.festivalFeel && ui.festivalFeel.prestigeVeil)
                ExtendBackdropLayer(ui.festivalFeel.prestigeVeil.rectTransform, min, max);
        }

        static void ExtendBackdropLayer(RectTransform layer, Vector2 min, Vector2 max)
        {
            if (layer.offsetMin != min) layer.offsetMin = min;
            if (layer.offsetMax != max) layer.offsetMax = max;
        }

        void PartitionShelfHits()
        {
            if(shelfSlots==null)
            {
                if(!ui.tapTarget||ui.shelfProducts==null||ui.shelfProducts.Length!=8)return;
                var slots=new RectTransform[8];var names=new RectTransform[8];var hits=new Graphic[8];var lines=new ShopLabelFit[8];
                for(int i=0;i<8;i++)
                {
                    if(!ui.shelfProducts[i])return;
                    slots[i]=ui.shelfProducts[i].transform.parent as RectTransform;
                    if(!slots[i])return;
                    names[i]=slots[i].Find("Nameplate") as RectTransform;hits[i]=slots[i].GetComponent<Graphic>();
                    if(!names[i]||!hits[i])return;
                    lines[i]=new ShopLabelFit(names[i].GetComponent<TMP_Text>());
                }
                var counter=ui.tapTarget.GetComponent<Graphic>();if(!counter)return;
                shelfSlots=slots;shelfNames=names;shelfHits=hits;shelfLines=lines;counterHit=counter;counterPadding=counter.raycastPadding;
            }
            if(!counterHit)return;
            var counterRect=counterHit.rectTransform;float lowestInCounter=float.PositiveInfinity;
            for(int col=0;col<4;col++)
            {
                var top=shelfSlots[col];var bottom=shelfSlots[col+4];var name=shelfNames[col];
                if(!top||!bottom||!name||!shelfHits[col]||!shelfHits[col+4])return;
                shelfLines[col].Apply(10);
                shelfLines[col+4].Apply(10);
                // The upper label may extend below its slot. Give it that full
                // area, then end the lower hit area just beneath the label.
                var boundary=name.TransformPoint(new Vector3(0,name.rect.yMin,0));
                float topInner=top.InverseTransformPoint(boundary).y-top.rect.yMin;
                float bottomInner=bottom.rect.yMax-bottom.InverseTransformPoint(boundary).y+.1f;
                float topOuter=Mathf.Max(0,48-(top.rect.height-topInner));
                float bottomOuter=Mathf.Max(0,48-(bottom.rect.height-bottomInner));
                var a=shelfHits[col].raycastPadding;var b=shelfHits[col+4].raycastPadding;
                shelfHits[col].raycastPadding=new Vector4(a.x,topInner,a.z,-topOuter);
                shelfHits[col+4].raycastPadding=new Vector4(b.x,-bottomOuter,b.z,bottomInner);
                var bottomEdge=bottom.TransformPoint(new Vector3(0,bottom.rect.yMin-bottomOuter,0));
                lowestInCounter=Mathf.Min(lowestInCounter,counterRect.InverseTransformPoint(bottomEdge).y);
            }
            // The counter and the lower shelf must not compete for the same tap.
            float topPadding=Mathf.Max(counterPadding.w,counterRect.rect.yMax-lowestInCounter+.1f);
            counterHit.raycastPadding=new Vector4(counterPadding.x,counterPadding.y,counterPadding.z,topPadding);
        }
    }
}
