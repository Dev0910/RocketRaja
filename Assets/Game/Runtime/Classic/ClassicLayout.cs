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
        RectTransform[] shelfSlots,shelfNames;
        Graphic[] shelfHits;
        Graphic counterHit;
        Vector4 counterPadding;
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
                    float homeHeight=-nextDisplay.offsetMax.y+nextDisplay.rect.height+compactIncomeBottom+compactIncomeHeight+homeGap;
                    worldHeight=Mathf.Min(worldHeight,Mathf.Max(160,height-panels.offsetMin.y-homeHeight));
                    edge=1-worldHeight/height;
                }
            }
            world.anchorMin=new Vector2(0,edge);panels.anchorMax=new Vector2(1,edge);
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
                }
            }
            if(Application.isPlaying&&cashLabel&&shopName&&cashCaption)
            {
                float cashHeight=(cashLabel.anchorMax.y-cashLabel.anchorMin.y)*worldHeight+cashMax.y-cashMin.y;
                float nameHeight=(shopName.anchorMax.y-shopName.anchorMin.y)*worldHeight+nameMax.y-nameMin.y;
                float cashExtra=Mathf.Max(0,34-cashHeight),nameExtra=Mathf.Max(0,24-nameHeight);
                cashLabel.offsetMin=cashMin+Vector2.down*cashExtra;
                shopName.offsetMin=nameMin+Vector2.down*(nameExtra*.5f);shopName.offsetMax=nameMax+Vector2.up*(nameExtra*.5f);
                cashCaption.anchoredPosition=captionPosition+Vector2.down*(cashExtra*.5f);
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
                    dialog.window.anchorMin=new Vector2(0,.5f);dialog.window.anchorMax=new Vector2(1,.5f);dialog.window.pivot=new Vector2(.5f,.5f);dialog.window.sizeDelta=new Vector2(0,Mathf.Min(area.rect.height,Mathf.Max(220,desired)));dialog.window.anchoredPosition=Vector2.zero;
                }
            }
        }
        void PartitionShelfHits()
        {
            if(shelfSlots==null)
            {
                if(!ui.tapTarget||ui.shelfProducts==null||ui.shelfProducts.Length!=8)return;
                var slots=new RectTransform[8];var names=new RectTransform[8];var hits=new Graphic[8];
                for(int i=0;i<8;i++)
                {
                    if(!ui.shelfProducts[i])return;
                    slots[i]=ui.shelfProducts[i].transform.parent as RectTransform;
                    if(!slots[i])return;
                    names[i]=slots[i].Find("Nameplate") as RectTransform;hits[i]=slots[i].GetComponent<Graphic>();
                    if(!names[i]||!hits[i])return;
                }
                var counter=ui.tapTarget.GetComponent<Graphic>();if(!counter)return;
                shelfSlots=slots;shelfNames=names;shelfHits=hits;counterHit=counter;counterPadding=counter.raycastPadding;
            }
            if(!counterHit)return;
            var counterRect=counterHit.rectTransform;float lowestInCounter=float.PositiveInfinity;
            for(int col=0;col<4;col++)
            {
                var top=shelfSlots[col];var bottom=shelfSlots[col+4];var name=shelfNames[col];
                if(!top||!bottom||!name||!shelfHits[col]||!shelfHits[col+4])return;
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
