using System;
using System.Linq;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    public static partial class BuildClassicUI
    {
        const string TutorialArt="Assets/Game/ClassicUI/Tutorial/";
        const string TutorialVoice = TutorialArt + "Voice/";
        [MenuItem("Rocket Raja/Classic/Author approved shopkeeper tutorial")]
        public static string AuthorTutorial()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required");
            var scene=SceneManager.GetSceneByPath(ScenePath);
            if(!scene.isLoaded || scene.isDirty)throw new InvalidOperationException("Open saved Main before scoped authoring");
            ui=scene.GetRootGameObjects().Single(g=>g.name==RootName).GetComponent<ClassicUI>();
            if(ui.tutorial)throw new InvalidOperationException("Tutorial exists; refine it without duplicating its hierarchy");
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject,"Author approved tutorial");
            body=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local+"Fonts/Body SDF.asset");
            bold=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local+"Fonts/Bold SDF.asset");
            heading=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local+"Fonts/Heading SDF.asset");
            serif=TutorialFont();blue=ui.blueButton;ivory=ui.ivoryButton;
            rounded=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            foreach(string name in new[]{"tutorial-pointing-hand.png","ivory-gold-frame.png"}) {
                string path=TutorialArt+name;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
                importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            var safe=(RectTransform)ui.transform.Find("SafeArea");var world=(RectTransform)safe.Find("Shop");
            var t=Undo.AddComponent<ClassicTutorial>(ui.gameObject);t.ui=ui;ui.tutorial=t;t.safeArea=safe;t.tapBanner=ui.motion.tapHint;
            var overlay=Fill("Shopkeeper tutorial",safe);overlay.SetAsLastSibling();
            // Relative to Shop, following its existing responsive height with authored anchors.
            var bubble=New("Ivory and gold dialogue",world);
            bubble.anchorMin=new Vector2(.19f,.26f);bubble.anchorMax=new Vector2(.93f,.26f);
            bubble.pivot=new Vector2(1,0);bubble.sizeDelta=new Vector2(0,92);bubble.anchoredPosition=Vector2.zero;
            var frame=Face(Fill("Decorative parchment frame",bubble),Color.white,AssetDatabase.LoadAssetAtPath<Sprite>(TutorialArt+"ivory-gold-frame.png"));
            var shadow=frame.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(0,-2);shadow.effectColor=new Color(.30f,.17f,.07f,.25f);
            var buttonImage=Face(Fill("Tap dialogue to dismiss",bubble),Color.clear,null,true);
            t.dismiss=buttonImage.gameObject.AddComponent<Button>();t.dismiss.targetGraphic=buttonImage;t.dismiss.transition=Selectable.Transition.None;t.dismiss.navigation=new Navigation{mode=Navigation.Mode.None};
            t.title=Label("",Top("Live heading",bubble,24,9),"Let’s open your stall!",13.5f,true,new Color32(19,62,96,255),TextAlignmentOptions.TopLeft,serif);
            t.title.rectTransform.offsetMin=new Vector2(29,t.title.rectTransform.offsetMin.y);t.title.rectTransform.offsetMax=new Vector2(-17,t.title.rectTransform.offsetMax.y);
            t.title.fontStyle=FontStyles.Normal;t.title.enableAutoSizing=true;t.title.fontSizeMin=11;t.title.fontSizeMax=13.5f;
            var textRect=Fill("Live guidance",bubble);textRect.offsetMin=new Vector2(17,22);textRect.offsetMax=new Vector2(-20,-33);
            t.copy=Label("",textRect,"Tap the counter to earn rupees. We’ll put your first earnings back into the shop.",11);
            t.copy.enableAutoSizing=true;t.copy.fontSizeMin=9;t.copy.fontSizeMax=11;t.copy.alignment=TextAlignmentOptions.TopLeft;
            t.bubble=bubble;t.bubbleGroup=bubble.gameObject.AddComponent<CanvasGroup>();bubble.SetAsLastSibling();
            t.hand=New("Centered pointing hand",overlay);t.hand.anchorMin=t.hand.anchorMax=new Vector2(.5f,.5f);
            t.hand.pivot=new Vector2(.205630f,.951356f);t.hand.sizeDelta=new Vector2(48.6f,48.6f);
            Face(t.hand,Color.white,AssetDatabase.LoadAssetAtPath<Sprite>(TutorialArt+"tutorial-pointing-hand.png"));
            ClassicControl Control(string action,string arg)=>ui.GetComponentsInChildren<ClassicControl>(true).First(c=>c.action==action&&c.parameter==arg);
            t.training=Control("BuyLevels","-1").GetComponent<Button>();
            t.achievement=Control("Navigate","Achievements").GetComponent<Button>();
            t.prestige=Control("Navigate","Prestige").GetComponent<Button>();t.freePull=Control("Draw","1").GetComponent<Button>();
            var home=ui.panels.Single(v=>v.route=="Home");t.objectiveRoot=home.root.transform.Find("Next display").gameObject;
            t.objective=ui.textBindings.Single(b=>b.key=="home-goal").text;
            t.objectiveRoot.GetComponent<ClassicControl>().action="TutorialObjective";
            t.objectiveRoot.GetComponent<Image>().raycastTarget=true;
            AuthorHomeGoalShortcut(t);
            BindTutorialVoice(t);
            bubble.gameObject.SetActive(false);t.hand.gameObject.SetActive(false);
            EditorUtility.SetDirty(ui);EditorUtility.SetDirty(t);
            ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
            foreach(var text in bubble.GetComponentsInChildren<RedesignSavedText>(true))text.ForceMeshUpdate(true,true);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            return "Saved shopkeeper dialogue, pointing hand and Home goal shortcut in Main.";
        }

        [MenuItem("Rocket Raja/Classic/Bind shopkeeper voice clips")]
        public static void AuthorTutorialVoice()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before binding the shopkeeper voice.");
            var tutorial = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicTutorial>();
            if (!tutorial) throw new InvalidOperationException("The shopkeeper tutorial must already exist in Main.");
            BindTutorialVoice(tutorial);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save tutorial voice bindings.");
            Debug.Log("Saved tutorial voice bindings in Main.");
        }

        static void BindTutorialVoice(ClassicTutorial tutorial)
        {
            AudioClip Load(string name)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(TutorialVoice + name + ".wav");
                if (!clip) throw new InvalidOperationException("Missing tutorial voice clip: " + name);
                return clip;
            }

            var notes = Enum.GetValues(typeof(TutorialNote)).Cast<TutorialNote>().ToArray();
            var voices = new AudioClip[notes.Max(note => (int)note) + 1];
            foreach (var note in notes)
                if (note != TutorialNote.None) voices[(int)note] = Load(note.ToString());
            var naming = Load("NameShop");

            Undo.RecordObject(tutorial, "Bind shopkeeper voice");
            if (!tutorial.voiceSource) tutorial.voiceSource = Undo.AddComponent<AudioSource>(tutorial.gameObject);
            Undo.RecordObject(tutorial.voiceSource, "Configure shopkeeper voice playback");
            tutorial.voiceSource.playOnAwake = false;
            tutorial.voiceSource.loop = false;
            tutorial.voiceSource.spatialBlend = 0;
            tutorial.voiceSource.volume = .96f;
            tutorial.noteVoices = voices;
            tutorial.namingVoice = naming;
            EditorSceneManager.MarkSceneDirty(tutorial.gameObject.scene);
        }
        static TMP_FontAsset TutorialFont()
        {
            string path=TutorialArt+"Fraunces 700 SDF.asset";var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(font)return font;
            var source=AssetDatabase.LoadAssetAtPath<Font>(TutorialArt+"fraunces.ttf");
            font=TMP_FontAsset.CreateFontAsset(source,64,7,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic);
            font.name="Tutorial Fraunces SDF";font.TryAddCharacters(string.Concat(Enumerable.Range(32,224).Select(c=>(char)c))+"₹×→’!",out _);
            AssetDatabase.CreateAsset(font,path);AssetDatabase.AddObjectToAsset(font.material,font);
            foreach(var texture in font.atlasTextures)AssetDatabase.AddObjectToAsset(texture,font);
            font.atlasPopulationMode=AtlasPopulationMode.Static;EditorUtility.SetDirty(font);AssetDatabase.SaveAssetIfDirty(font);return font;
        }
        [MenuItem("Rocket Raja/Classic/Replace tutorial popup with Home goal shortcut")]
        public static void ReplaceTutorialPopup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before updating its Home goal.");
            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var popup = ui.dialogs.SingleOrDefault(view => view.route == "TutorialHelp");
            if (popup != null)
            {
                Undo.RecordObject(ui, "Remove tutorial popup route");
                ui.dialogs = ui.dialogs.Where(view => view != popup).ToArray();
                Undo.DestroyObjectImmediate(popup.root);
            }
            AuthorHomeGoalShortcut(ui.tutorial);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Home goal shortcut.");
            Debug.Log("Saved the direct Home goal shortcut and removed the Tutorial guidance popup.");
        }

        static void AuthorHomeGoalShortcut(ClassicTutorial tutorial)
        {
            var parent = tutorial.objectiveRoot.transform;
            var rect = (RectTransform)(parent.Find("Home goal shortcut") ?? parent.Find("Replay tutorial tip"));
            if (!rect)
            {
                var source = ui.panels.Single(view => view.route == "Legacy").root.transform.Find("Header/Information");
                rect = (RectTransform)UnityEngine.Object.Instantiate(source.gameObject, parent, false).transform;
                Undo.RegisterCreatedObjectUndo(rect.gameObject, "Author Home goal shortcut");
            }
            var control = rect.GetComponent<ClassicControl>();
            var label = rect.GetComponentInChildren<TMP_Text>(true);
            Undo.RecordObjects(new UnityEngine.Object[] { rect.gameObject, rect, control, label, tutorial.objective, tutorial.objective.rectTransform },
                "Route Home information button to its goal");
            rect.name = "Home goal shortcut";
            rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
            rect.pivot = new Vector2(1, .5f);
            rect.sizeDelta = new Vector2(48, 48);
            rect.anchoredPosition = Vector2.zero;
            control.owner = ui;
            control.action = "HomeGoalShortcut";
            control.parameter = "";
            label.text = "i";
            label.fontSize = label.fontSizeMax = 15;
            var goal = tutorial.objective.rectTransform;
            goal.offsetMax = new Vector2(-50, goal.offsetMax.y);
            tutorial.objective.enableAutoSizing = true;
            tutorial.objective.fontSizeMin = 9;
            tutorial.objective.fontSizeMax = 12;
        }
    }
}
