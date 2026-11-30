using System;
using System.IO;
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
        const string FinaleAssetPath = Local + "Grand Diwali Finale/";
        static readonly Color32 FinaleIvory = new Color32(255, 243, 217, 255);
        static readonly Color32 FinaleGold = new Color32(247, 206, 138, 255);

        [MenuItem("Rocket Raja/Classic/Author Grand Diwali Finale")]
        public static void AuthorGrandFinale()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before authoring the Finale.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded && (Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-finale-qa-author")))
                scene = EditorSceneManager.OpenScene(ScenePath);
            if (!scene.isLoaded || scene.isDirty) throw new InvalidOperationException("Open saved Main in Edit Mode.");
            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Heading SDF.asset");
            if (ui.grandFinale)
            {
                var saved = ui.grandFinale;
                var firstLine = saved.movieTitle.transform.Find("Grand Diwali line");
                if (!firstLine)
                {
                    var title = saved.movieTitle.GetComponent<TMP_Text>();
                    if (title) title.enabled = false;
                    AuthorFinaleTitle(saved.movieTitle.GetComponent<RectTransform>());
                }
                else if (firstLine.GetComponent<TMP_Text>().overflowMode != TextOverflowModes.Overflow)
                    foreach (var line in new[] { firstLine, saved.movieTitle.transform.Find("Finale line") })
                        FitFinaleTitleLine(line.GetComponent<TMP_Text>());
                else return;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Finale portrait refinements.");
                return;
            }
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            var disc = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var districts = new[] { 0, 1, RedesignEngine.FinaleDistrictPrestiges }.Select(i =>
                AssetDatabase.LoadAssetAtPath<Sprite>(Local + $"Art/Prestige Districts/{i:00}.png")).ToArray();
            var voice = new[] { "01-lane", "02-shopkeeper", "03-finale" }.Select(file =>
                AssetDatabase.LoadAssetAtPath<AudioClip>(FinaleAssetPath + file + ".wav")).ToArray();
            var keeperArt = ui.motion.keeper.GetComponentInChildren<Image>(true).sprite;
            var lanternArt = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "FestivalFeel/lantern.png");
            if (!lanternArt)
                lanternArt = ui.GetComponentsInChildren<Image>(true).FirstOrDefault(image =>
                    image.sprite && image.sprite.name.IndexOf("lantern", StringComparison.OrdinalIgnoreCase) >= 0)?.sprite;
            if (districts.Any(s => !s) || voice.Any(v => !v) || !keeperArt || !body || !bold || !heading || !disc)
                throw new InvalidOperationException("Finale needs the saved district art, Classic fonts, and all three voice clips.");

            Undo.RegisterCompleteObjectUndo(ui, "Author Grand Diwali Finale");
            var layout = ui.GetComponent<ClassicLayout>();
            Undo.RegisterCompleteObjectUndo(layout, "Author Grand Diwali Finale layout");
            var finale = Undo.AddComponent<ClassicGrandFinale>(ui.gameObject);
            finale.ui = ui;
            finale.voice = voice;
            finale.dialogue = Undo.AddComponent<AudioSource>(ui.gameObject);
            finale.dialogue.playOnAwake = false;
            finale.dialogue.spatialBlend = 0;
            finale.dialogue.volume = .96f;
            ui.grandFinale = finale;

            var shade = FinaleShade();
            var intro = FinaleFullView(ClassicGrandFinale.IntroRoute);
            AuthorFinaleIntro(finale, intro.window, districts, keeperArt, lanternArt, shade, disc);
            ui.dialogs = ui.dialogs.Append(intro).ToArray();
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic).Concat(
                intro.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic)).Distinct().ToArray();
            intro.root.SetActive(false);
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(finale);
            EditorUtility.SetDirty(layout);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Finale in Main.");
            Debug.Log("Saved the animated Grand Diwali Finale opening and dialogue.");
        }

        static ClassicView FinaleFullView(string route)
        {
            var layer = Fill(route, ui.dialogs.First().root.transform.parent);
            Face(layer, new Color32(16, 16, 28, 255), null, true);
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            var area = Fill("Safe story bounds", layer);
            var window = Fill("Story viewport", area);
            window.gameObject.AddComponent<CanvasGroup>();
            window.gameObject.AddComponent<RectMask2D>();
            return new ClassicView { route = route, root = layer.gameObject, group = group, window = window };
        }

        static Image FinaleScenery(RectTransform window, string name, Sprite sprite, out CanvasGroup group)
        {
            var layer = Fill(name, window);
            group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            group.alpha = 0;
            var image = Picture("", Fill("Painted scenery", layer), sprite, false);
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            return image;
        }

        static void AuthorFinaleIntro(ClassicGrandFinale finale, RectTransform window, Sprite[] districts,
            Sprite keeperArt, Sprite lanternArt, Sprite shade, Sprite disc)
        {
            finale.introWindow = window;
            finale.shotGroups = new CanvasGroup[3];
            finale.shotArt = new RectTransform[3];
            var subjects = new[] { "Opening lane", "Shopkeeper entrance", "Finale reveal" };
            for (int i = 0; i < subjects.Length; i++)
                finale.shotArt[i] = FinaleScenery(window, subjects[i], districts[i], out finale.shotGroups[i]).rectTransform;

            var storyteller = finale.shotGroups[1].transform;
            finale.keeper = Region("Shopkeeper rig", storyteller, .27f, .13f, 1.04f, .69f);
            finale.keeper.pivot = new Vector2(.5f, 0);
            finale.keeper.offsetMin = finale.keeper.offsetMax = Vector2.zero;
            finale.keeperArt = Picture("", Fill("Painted shopkeeper", finale.keeper), keeperArt);
            finale.lantern = Region("Near lantern", storyteller, .76f, .79f, .91f, 1);
            if (lanternArt) Picture("", finale.lantern, lanternArt);

            finale.embers = FinalePool(window, "Drifting embers", 26, disc, true);
            finale.introSparks = FinalePool(window, "Opening fireworks", 66, disc);
            Picture("", Fill("Cinematic shading", window), shade, false);
            var play = FinaleButton(Fixed("Playback control", window, 14, 14, 64, 48), "FinalePlayback", "Pause");
            finale.playback = FinaleButtonLabel(play);
            var skip = (RectTransform)New("Skip intro", window);
            skip.anchorMin = skip.anchorMax = skip.pivot = Vector2.one;
            skip.anchoredPosition = new Vector2(-14, -14);
            skip.sizeDelta = new Vector2(100, 48);
            FinaleButton(skip, "Close", "Skip intro →");

            finale.captionBlock = Bottom("Scene dialogue", window, 89, 36);
            FinaleInset(finale.captionBlock, 21);
            finale.speaker = FinaleLine("Speaker", Region("Speaker", finale.captionBlock, 0, .72f, 1, 1), "Shopkeeper",
                13, FinaleGold);
            finale.caption = FinaleLine("Caption", Region("Caption", finale.captionBlock, 0, 0, 1, .69f), ClassicGrandFinale.SpokenLines[0],
                17, FinaleIvory);
            var title = Bottom("Finale movie title", window, 91, 73);
            FinaleInset(title, 21);
            AuthorFinaleTitle(title);
            finale.movieTitle = title.gameObject;
            var enter = Bottom("Open your stall", window, 48, 24);
            FinaleInset(enter, 21);
            FinaleButton(enter, "Close", "Open your stall   →", primary: true);
            finale.enterStall = enter.gameObject;
            finale.movieTitle.SetActive(false);
            finale.enterStall.SetActive(false);
        }

        static void AuthorFinaleTitle(RectTransform title)
        {
            var first = FinaleLine("First line", Region("Grand Diwali line", title, 0, .52f, 1, 1),
                "Grand Diwali", 40, FinaleGold, heading);
            var last = FinaleLine("Second line", Region("Finale line", title, 0, .01f, 1, .51f),
                "Finale", 40, FinaleGold, heading);
            FitFinaleTitleLine(first);
            FitFinaleTitleLine(last);
        }

        static void FitFinaleTitleLine(TMP_Text line)
        {
            line.enableAutoSizing = false;
            line.fontSize = 36;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Overflow;
        }

        static Image[] FinalePool(RectTransform window, string name, int count, Sprite disc, bool motes = false)
        {
            var layer = Fill(name, window);
            var sprites = new Image[count];
            for (int i = 0; i < sprites.Length; i++)
            {
                var rect = New(motes ? "Ember" : "Spark", layer);
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.sizeDelta = Vector2.one * (2 + i % 4 * .4f);
                sprites[i] = Face(rect, Color.white, disc);
                sprites[i].enabled = false;
            }
            return sprites;
        }

        static TMP_Text FinaleLine(string name, RectTransform rect, string value, float size, Color tint, TMP_FontAsset font = null)
        {
            var text = Label("", rect, value, size, true, tint, TextAlignmentOptions.MidlineLeft, font);
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(8, size * .72f);
            text.fontSizeMax = size;
            return text;
        }

        static Button FinaleButton(RectTransform rect, string action, string copy, bool primary = false)
        {
            const float size = 14;
            var button = Button(rect, action, "", "", copy, size: size);
            var face = (Image)button.targetGraphic;
            face.sprite = primary ? ui.popupPrimary : ui.popupSecondary;
            face.type = Image.Type.Sliced;
            face.pixelsPerUnitMultiplier = 4;
            face.color = Color.white;
            button.GetComponent<ClassicControl>().htmlStyle = primary ? 1 : 2;
            var label = FinaleButtonLabel(button);
            label.color = primary ? Cream : Ink;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .76f;
            label.fontSizeMax = size;
            return button;
        }

        static TMP_Text FinaleButtonLabel(Button button) => button.transform.Find("Label").GetComponent<TMP_Text>();

        static void FinaleInset(RectTransform rect, float inset)
        {
            rect.offsetMin = new Vector2(inset, rect.offsetMin.y);
            rect.offsetMax = new Vector2(-inset, rect.offsetMax.y);
        }

        static Sprite FinaleShade()
        {
            string path = FinaleAssetPath + "cinematic-shade.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(2, 128, TextureFormat.RGBA32, false);
                for (int y = 0; y < 128; y++)
                {
                    float v = y / 127f;
                    float alpha = v < .68f ? .96f * (1 - Mathf.SmoothStep(0, 1, v / .68f)) : .45f * Mathf.SmoothStep(0, 1, (v - .68f) / .32f);
                    var pixel = new Color(.075f, .060f, .114f, alpha);
                    texture.SetPixel(0, y, pixel);
                    texture.SetPixel(1, y, pixel);
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
