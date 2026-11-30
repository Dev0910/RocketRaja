using System;
using System.Linq;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    public static partial class BuildClassicUI
    {
        [MenuItem("Rocket Raja/Classic/Connect presentation")]
        public static void ConnectPresentation()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required");
            var scene=EditorSceneManager.OpenScene(ClassicProductionAuthoring.Main);
            ui=scene.GetRootGameObjects().Select(g=>g.GetComponent<ClassicUI>()).Single(c=>c);
            body=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local+"Fonts/Body SDF.asset");
            bold=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local+"Fonts/Bold SDF.asset");
            heading=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local+"Fonts/Heading SDF.asset");
            blue=ui.blueButton;ivory=ui.ivoryButton;row=Sprite("Ivory Row Frame");rounded=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if(!ui.progression)AuthorClassicProgression();
            ConnectStallLooks(ui, ui.transform.Find("SafeArea/Shop"));
            ui.GetComponent<ClassicLayout>().touchGraphics=ui.GetComponentsInChildren<Button>(true).Select(b=>b.targetGraphic).Where(g=>g).Distinct().ToArray();
            ui.progression.counterSlogan=ui.transform.Find("SafeArea/Shop/Counter message").gameObject;
            ApplyStallPrompt(ui);
            if(!ui.audioFeedback)
            {
                var audio=new GameObject("Classic Audio",typeof(RedesignAudio));audio.transform.SetParent(ui.transform,false);
                var owner=audio.GetComponent<RedesignAudio>();owner.driver=ui.driver;owner.explicitFeedback=true;
                owner.music=audio.AddComponent<AudioSource>();owner.effects=audio.AddComponent<AudioSource>();
                owner.music.playOnAwake=owner.effects.playOnAwake=false;owner.music.loop=true;owner.music.volume=.12f;owner.effects.volume=.25f;
                owner.music.spatialBlend=owner.effects.spatialBlend=0;ui.audioFeedback=owner;
            }
            foreach(var v in ui.dialogs)v.root.SetActive(false);
            foreach(var p in ui.panels)p.root.SetActive(p.route=="Home");
            foreach(var layer in ui.progression.shop.layers)layer.SetActive(false);
            EditorUtility.SetDirty(ui);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void AuthorClassicProgression()
        {
            var p=ui.gameObject.AddComponent<ClassicProgression>();ui.progression=p;p.ui=ui;
            p.appearances=AssetDatabase.LoadAssetAtPath<RedesignProductArt>(BuildRedesignUI.ProductArtPath);
            // ProductArtPath belongs to the existing art authoring module; never recrop at runtime.
            if(!p.appearances||p.appearances.appearances.Length!=8*RedesignEngine.ProductAppearanceCount||p.appearances.appearances.Any(s=>!s))throw new InvalidOperationException("Missing level-based product art");
            p.shelves=ui.shelfProducts.Select(g=>g.GetComponent<Image>()).ToArray();
            p.rows=ui.products.Select(r=>r.artFrame.GetComponentsInChildren<Image>(true).First(i=>ui.productArt.Contains(i.sprite))).ToArray();
            var world=ui.transform.Find("SafeArea/Shop");var root=Fill("Earned Classic decorations",world);
            var shop=root.gameObject.AddComponent<RedesignShopVisuals>();p.shop=shop;shop.layers=new GameObject[5];
            for(int i=0;i<5;i++){var layer=Fill(RedesignShopVisuals.Names[i+1],root);shop.layers[i]=layer.gameObject;}
            Decoration("garland",shop.layers[0].transform);
            Decoration("lantern",shop.layers[1].transform);
            Decoration("lantern",shop.layers[1].transform);
            Decoration("apron",shop.layers[2].transform);
            Decoration("bunting",shop.layers[3].transform);
            Decoration("crest",shop.layers[4].transform);
            PositionOpenShelvesDecorations(shop);
            p.summary=world.Find("Tap invitation").GetComponentInChildren<TMP_Text>(true);
            var stats=ui.dialogs.Single(v=>v.route=="Statistics");var info=Info(stats.scroll.content,"Your decorations","","",150);shop.progress=info.Find("Body").GetComponent<TMP_Text>();
        }
        public static void ApplyStallPrompt(ClassicUI target)
        {
            var world=target.transform.Find("SafeArea/Shop");
            foreach(var oldName in new[]{"Shop stage","Shop stage background"})
            {
                var old=world.Find(oldName);if(old)old.gameObject.SetActive(false);
            }
            var invitation=(RectTransform)world.Find("Tap invitation");
            invitation.anchorMin=new Vector2(.18f,0);invitation.anchorMax=new Vector2(.82f,.052f);
            invitation.offsetMin=invitation.offsetMax=Vector2.zero;
            var face=invitation.GetComponent<Image>();face.sprite=null;face.color=new Color32(16,53,67,245);face.raycastTarget=false;
            var label=invitation.GetComponentInChildren<TMP_Text>(true);
            label.text="TAP THE STALL TO EARN";label.color=Cream;
            label.fontSize=label.fontSizeMax=9.5f;label.fontSizeMin=8;label.alignment=TextAlignmentOptions.Center;
            target.progression.summary=label;target.motion.tapHint=invitation;target.motion.tapHintFace=face;
            target.toast.SetActive(false);
        }
        static void Decoration(string key,Transform parent)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/RedesignUI/Art/Decoration "+key+".asset");
            if(!sprite)throw new InvalidOperationException("Missing decoration "+key);
            Picture("",Fill(key,parent),sprite,false);
        }
    }
}
