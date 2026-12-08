using System;
using System.IO;
using System.Linq;
using RocketRaja.Classic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace RocketRaja.Editor
{
    public static class ClassicFestivalFeelAuthoring
    {
        const string Folder="Assets/Game/ClassicUI/FestivalFeel/";
        [MenuItem("Rocket Raja/Classic/Apply reviewed festival animation and audio")]
        public static string Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Idle Edit Mode required");
            var scene=SceneManager.GetSceneByPath("Assets/Scenes/Main.unity");
            if(!scene.isLoaded||scene.isDirty)throw new InvalidOperationException("Open saved Main first; preserve unsaved edits");
            var ui=scene.GetRootGameObjects().Where(g=>g.activeSelf).Select(g=>g.GetComponent<ClassicUI>()).Single(c=>c);
            if (ui.festivalFeel)
            {
                var existing = ui.festivalFeel;
                bool handsReady = existing.handTrails.Length == 2 && existing.handImpacts.Length == 2;
                if (handsReady && existing.prestigeCinematic)
                    return "Reviewed festival pool already authored";
                Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Author missing festival effects");
                if (!handsReady) ConfigureHands(existing, existing.rings[0].sprite);
                if (!existing.prestigeCinematic) ConfigurePrestige(existing);
                EditorUtility.SetDirty(existing);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return "Saved the festival effect bindings";
            }
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var ring=Art("ring",64,(x,y)=>{float r=Vector2.Distance(new Vector2(x,y),new Vector2(.5f,.5f));return new Color(1,1,1,Mathf.Clamp01((.025f-Mathf.Abs(r-.43f))*64));});
            var glow=Art("warm-glow",128,(x,y)=>new Color(1,.65f,.16f,Mathf.Pow(Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(.5f,.5f))*1.6f),1.5f)));
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject,"Author reviewed festival feel");
            var feel=Undo.AddComponent<ClassicFestivalFeel>(ui.gameObject);feel.ui=ui;ui.festivalFeel=feel;
            var world=ui.GetComponent<ClassicLayout>().world;
            feel.scene=Fill("Festival skill and prestige presentation",world);
            var coach=world.Find("Ivory and gold dialogue");if(coach)feel.scene.SetSiblingIndex(coach.GetSiblingIndex());
            feel.warmLight=Picture(Fill("Festival Rush warmth",feel.scene),glow);feel.warmLight.gameObject.SetActive(false);
            feel.hands=new Image[2];
            ConfigureHands(feel, ring);
            var parcel=Box("Bulk Order parcel",feel.scene,new Vector2(0,.17f),new Vector2(44,44));parcel.pivot=new Vector2(.5f,.5f);
            feel.parcel=Picture(parcel,ui.skillArt[2]);feel.parcel.gameObject.SetActive(false);
            ConfigurePrestige(feel);
            feel.fireworkTrail=Picture(Box("Idle firework trail",feel.scene,new Vector2(.5f,.5f),new Vector2(2,17)),null);feel.fireworkTrail.gameObject.SetActive(false);
            feel.fireworkSparks=new Image[20];
            for(int i=0;i<20;i++){feel.fireworkSparks[i]=Picture(Box("Idle firework spark "+i,feel.scene,new Vector2(.5f,.5f),Vector2.one*3),ui.motion.starSprite);feel.fireworkSparks[i].gameObject.SetActive(false);}
            feel.overlay=Fill("Festival feedback - saved pool",ui.transform);Overlay(feel.overlay.gameObject,124);
            // Existing 64 sparks/coins must remain visible over every dialog, with no input interception.
            Overlay(ui.motion.effectRoot.gameObject,125);
            foreach(var p in ui.motion.particles)p.raycastTarget=false;
            feel.rings=new Image[6];for(int i=0;i<6;i++){feel.rings[i]=Picture(Box("Reward ring "+i,feel.overlay,new Vector2(.5f,.5f),Vector2.one*52),ring);feel.rings[i].gameObject.SetActive(false);}
            feel.tokens=new Image[3];for(int i=0;i<3;i++){feel.tokens[i]=Picture(Box("Kaju Katli flight "+i,feel.overlay,new Vector2(.5f,.5f),Vector2.one*24),ui.legacyCurrencyIcon.sprite);feel.tokens[i].gameObject.SetActive(false);}
            feel.payouts=new TMP_Text[4];
            for(int i=0;i<4;i++)
            {
                var r=Box("Tap payout "+i,feel.overlay,new Vector2(.5f,.5f),new Vector2(180,36));
                feel.payouts[i]=Label(ui,r,"+₹1",19,new Color32(255,242,191,255));
                var shadow=feel.payouts[i].gameObject.AddComponent<Shadow>();shadow.effectColor=new Color32(75,37,25,220);shadow.effectDistance=new Vector2(0,-1);
                feel.payouts[i].gameObject.SetActive(false);
            }
            var ribbon=Box("Milestone receipt",feel.overlay,new Vector2(.5f,.65f),new Vector2(270,48));
            var surface=Picture(ribbon,ui.ivoryButton);surface.type=Image.Type.Sliced;surface.pixelsPerUnitMultiplier=4;
            feel.milestoneGroup=ribbon.gameObject.AddComponent<CanvasGroup>();feel.milestoneGroup.interactable=feel.milestoneGroup.blocksRaycasts=false;
            var label=Fill("Milestone label",ribbon);label.offsetMin=new Vector2(10,6);label.offsetMax=new Vector2(-10,-6);
            feel.milestone=Label(ui,label,"Phuljhari · Level 10!",15,new Color32(22,75,128,255));ribbon.gameObject.SetActive(false);
            ui.audioFeedback.music.volume=.1f;ui.audioFeedback.effects.volume=.25f;ui.audioFeedback.explicitFeedback=true;
            ClassicKeeperAnimationAuthoring.ConfigurePresentation(ui);
            EditorUtility.SetDirty(ui);EditorUtility.SetDirty(feel);EditorUtility.SetDirty(ui.audioFeedback.music);EditorUtility.SetDirty(ui.motion);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            return "Saved festival presentation: 64 existing particles, 20 idle sparks, 6 rings, 4 payout labels, 3 reward tokens and reviewed scene effects";
        }
        static void ConfigurePrestige(ClassicFestivalFeel feel)
        {
            var oldVeil = feel.scene.Find("Prestige lantern dim");
            if (oldVeil) Undo.DestroyObjectImmediate(oldVeil.gameObject);

            var root = Fill("Full-screen Prestige cinematic", feel.ui.transform);
            Overlay(root.gameObject, 150);
            Undo.AddComponent<GraphicRaycaster>(root.gameObject);
            var backdrop = Picture(root, null);
            backdrop.color = new Color32(22, 16, 40, 255);
            backdrop.raycastTarget = true;
            var cinematic = Undo.AddComponent<ClassicPrestigeCinematic>(root.gameObject);
            cinematic.layer = Undo.AddComponent<CanvasGroup>(root.gameObject);
            cinematic.layer.alpha = 0;
            feel.prestigeCinematic = cinematic;

            var art = Fill("District viewport", root);
            Undo.AddComponent<RectMask2D>(art.gameObject);
            cinematic.outgoing = Picture(Box("Outgoing district", art, Vector2.one * .5f, Vector2.zero), null);
            cinematic.incoming = Picture(Box("Incoming district", art, Vector2.one * .5f, Vector2.zero), null);

            var foreground = Box("Shopkeeper bow", art, new Vector2(.5f, 0), Vector2.zero);
            foreground.pivot = foreground.anchorMin;
            cinematic.keeper = Picture(foreground, null);
            cinematic.keeper.preserveAspect = true;

            var effects = Fill("Fireworks and light sweep", art);
            cinematic.fireworks = Undo.AddComponent<ClassicPrestigeVfx>(effects.gameObject);
            cinematic.fireworks.raycastTarget = false;
            var shade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/ClassicUI/Grand Diwali Finale/cinematic-shade.png");
            cinematic.shade = Picture(Fill("Cinematic title shading", art), shade);
            cinematic.shade.preserveAspect = false;

            var safe = Fill("Safe title and Skip bounds", root);
            Undo.AddComponent<ImportedSafeArea>(safe.gameObject);
            var titleBox = Fill("Prestige title", safe);
            titleBox.anchorMin = new Vector2(.07f, 0);
            titleBox.anchorMax = new Vector2(.93f, 0);
            titleBox.offsetMin = new Vector2(0, 42);
            titleBox.offsetMax = new Vector2(0, 102);
            var title = Label(feel.ui, titleBox, "A brighter beginning", 32, new Color32(255, 237, 188, 255));
            title.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/ClassicUI/Fonts/Card Serif SDF.asset");
            title.enableAutoSizing = true;
            title.fontSizeMin = 22;
            cinematic.title = title;

            var skip = Box("Skip Prestige", safe, Vector2.one, new Vector2(76, 48));
            skip.pivot = Vector2.one;
            skip.anchoredPosition = new Vector2(-15, -14);
            var face = Picture(skip, feel.ui.popupSecondary);
            face.type = Image.Type.Sliced;
            face.preserveAspect = false;
            face.pixelsPerUnitMultiplier = 4;
            face.raycastTarget = true;
            cinematic.skip = Undo.AddComponent<Button>(skip.gameObject);
            cinematic.skip.targetGraphic = face;
            cinematic.skip.navigation = new Navigation { mode = Navigation.Mode.None };
            var control = Undo.AddComponent<ClassicControl>(skip.gameObject);
            control.owner = feel.ui;
            control.action = ClassicPrestigeCinematic.SkipAction;
            control.parameter = "";
            Label(feel.ui, skip, "Skip", 16, new Color32(22, 46, 64, 255));
            root.gameObject.SetActive(false);
        }

        static void ConfigureHands(ClassicFestivalFeel feel, Sprite ring)
        {
            feel.handTrails = new Image[2];
            feel.handImpacts = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                var sprite = ImportArt(Folder + (left ? "Helping Hands left.png" : "Helping Hands right.png"));
                var anchor = new Vector2(left ? .31f : .64f, .085f);
                var size = new Vector2(42, 42 * sprite.rect.height / sprite.rect.width);
                var hand = feel.hands[i];
                if (!hand) hand = feel.hands[i] = Picture(Box("Working hands " + i, feel.scene, anchor, size), sprite);
                hand.sprite = sprite;
                hand.rectTransform.anchorMin = hand.rectTransform.anchorMax = anchor;
                hand.rectTransform.pivot = new Vector2(left ? .935f : .065f, .045f);
                hand.rectTransform.sizeDelta = size;
                hand.rectTransform.anchoredPosition = Vector2.zero;
                hand.gameObject.SetActive(false);

                var trail = feel.handTrails[i] = Picture(Box("Helping Hands streak " + i, feel.scene, anchor, new Vector2(8, 23)), feel.warmLight.sprite);
                var impact = feel.handImpacts[i] = Picture(Box("Helping Hands contact " + i, feel.scene, anchor, new Vector2(9, 4)), ring);
                trail.preserveAspect = impact.preserveAspect = false;
                trail.transform.SetSiblingIndex(hand.transform.GetSiblingIndex());
                impact.transform.SetSiblingIndex(hand.transform.GetSiblingIndex());
                trail.gameObject.SetActive(false);
                impact.gameObject.SetActive(false);
            }
        }
        static void Overlay(GameObject go,int order)
        {
            var canvas=go.GetComponent<Canvas>();if(!canvas)canvas=Undo.AddComponent<Canvas>(go);
            canvas.overrideSorting=true;canvas.sortingOrder=order;
        }
        static RectTransform Fill(string name,Transform parent)
        {
            var r=Box(name,parent,Vector2.one*.5f,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        static RectTransform Box(string name,Transform parent,Vector2 anchor,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,"Author festival effect");
            var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=anchor;r.pivot=Vector2.one*.5f;r.sizeDelta=size;return r;
        }
        static Image Picture(RectTransform r,Sprite sprite)
        {
            var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;image.preserveAspect=sprite;return image;
        }
        static TMP_Text Label(ClassicUI ui,RectTransform parent,string text,int size,Color color)
        {
            // Clone the current authored font/material slots so no runtime TMP children are created.
            var go=Object.Instantiate(ui.tutorial.objective.gameObject,parent,false);Undo.RegisterCreatedObjectUndo(go,"Author effect text");go.name="Editable text";
            var r=(RectTransform)go.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var t=go.GetComponent<TMP_Text>();t.text=text;t.fontSize=t.fontSizeMax=size;t.enableAutoSizing=false;t.color=color;t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;
            return t;
        }
        static Sprite Art(string name,int size,Func<float,float,Color> pixel)
        {
            string path=Folder+name+".png";
            if(!File.Exists(path))
            {
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);var colors=new Color[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)colors[y*size+x]=pixel((x+.5f)/size,(y+.5f)/size);
                texture.SetPixels(colors);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
            return ImportArt(path);
        }
        static Sprite ImportArt(string path)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
