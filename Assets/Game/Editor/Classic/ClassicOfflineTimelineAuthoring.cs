using System;
using System.Linq;
using RocketRaja.Classic;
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
        const float OfflineHeaderHeight = 65;
        const string OfflineArt = Local + "Offline/";

        [MenuItem("Rocket Raja/Classic/Author offline storage dial")]
        public static void RefineOfflineStorageDial()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Offline popup authoring requires Edit Mode");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before authoring the offline popup");
            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var view = ui.dialogs.Single(dialog => dialog.route == "Offline");
            if (ui.offlineView && ui.offlineView.proceed)
            {
                if (!view.window.Find("Header/Close")) return;
                Undo.RegisterFullObjectHierarchyUndo(view.window.gameObject, "Remove the offline popup close button");
                FitOfflineDialHeader(view);
                SaveOfflineDial(scene, view);
                return;
            }
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Author the offline storage dial");

            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            serif = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            var presenter = ui.offlineView ? ui.offlineView : Undo.AddComponent<ClassicOfflineView>(view.window.gameObject);
            ui.offlineView = presenter;

            var content = view.scroll.content;
            foreach (Transform child in content.Cast<Transform>().ToArray()) Undo.DestroyObjectImmediate(child.gameObject);
            foreach (var control in view.window.GetComponentsInChildren<ClassicControl>(true)
                .Where(control => control.action == "Offline" || control.action == "OfflineAd"))
                Undo.DestroyObjectImmediate(control.gameObject);
            if (view.scroll.verticalScrollbar)
            {
                var track = view.scroll.verticalScrollbar;
                view.scroll.verticalScrollbar = null;
                Undo.DestroyObjectImmediate(track.gameObject);
            }
            if (view.scroll.viewport.TryGetComponent<Image>(out var backing))
                backing.color = new Color(1, 1, 1, .001f);
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(5, 5, 1, 5);
            flow.spacing = 10;

            AuthorOfflineHeader(view);
            BuildOfflineEarnings(content, presenter);
            BuildOfflineActions(view, presenter);
            var frame = view.window.Find("Painted gold and cobalt frame");
            if (frame) frame.SetAsLastSibling();
            view.preferredHeight = 523;
            presenter.scrollBody = (RectTransform)view.scroll.transform;
            presenter.scrollBody.offsetMin = new Vector2(10, ((RectTransform)presenter.proceed.transform).offsetMax.y + 8);
            presenter.scrollBody.offsetMax = new Vector2(-10, -OfflineHeaderHeight);

            if (ui.guidance)
            {
                ui.guidance.rows = ui.guidance.rows.Where(row => row.root && row.route != "Offline").ToArray();
                var tip = ui.guidance.topics.Single(topic => topic.id == "return-play");
                tip.body = "Offline earnings are already in your cash balance. The gold dial shows how much of your time away fits in storage. Time beyond the cap earns nothing. Night Sales improves the share of sales you earn while away. Long Opening Hours adds storage time. A completed ad adds one extra reward. Continue returns to your shop.";
                EditorUtility.SetDirty(ui.guidance);
            }
            view.root.SetActive(false);
            SaveOfflineDial(scene, view);
        }

        static void SaveOfflineDial(Scene scene, ClassicView view)
        {
            var layout = ui.GetComponent<ClassicLayout>();
            layout.infoRows = layout.infoRows.Where(fit => fit.layout && fit.copy).ToArray();
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Where(graphic => graphic).Distinct().ToArray();
            ui.textBindings = ui.textBindings.Where(binding => binding.text).ToArray();
            ui.imageBindings = ui.imageBindings.Where(binding => binding.image).ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(ui.offlineView);
            EditorUtility.SetDirty(layout);
            Canvas.ForceUpdateCanvases();
            layout.Apply();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main");
        }

        static void AuthorOfflineHeader(ClassicView view)
        {
            var header = (RectTransform)view.window.Find("Header");
            var info = header.GetComponentsInChildren<ClassicControl>(true)
                .FirstOrDefault(control => control.action == "OfflineInfo");
            if (!info)
            {
                var rect = Fixed("Offline information", header, 12, 8, 48, 48);
                var button = Button(rect, "OfflineInfo", "", "", "");
                var hit = (Image)button.targetGraphic;
                hit.sprite = null;
                hit.color = Color.clear;
                var ring = AssetDatabase.LoadAssetAtPath<Sprite>(SyncArt + "ring.png");
                Picture("", Fill("Info circle", rect, 13), ring).color = Ink;
                Label("", Fill("Info glyph", rect, 8), "i", 17, true, Ink, TextAlignmentOptions.Center, serif);
            }
            FitOfflineDialHeader(view);
        }

        internal static void FitOfflineDialHeader(ClassicView view)
        {
            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(0, OfflineHeaderHeight);
            foreach (var name in new[] { "Rule", "Red title ribbon" })
                if (header.Find(name)) header.Find(name).gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            StatisticsBox(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(61, 5), new Vector2(-61, -5));
            title.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            StatisticsText(title, 24, 17, TextAlignmentOptions.Center, Ink);
            var info = header.GetComponentsInChildren<ClassicControl>(true).Single(control => control.action == "OfflineInfo");
            StatisticsBox((RectTransform)info.transform, Vector2.up, Vector2.up, new Vector2(12, -56), new Vector2(60, -8));
            var close = header.Find("Close");
            if (close) Undo.DestroyObjectImmediate(close.gameObject);
        }

        static void BuildOfflineEarnings(RectTransform content, ClassicOfflineView view)
        {
            var hero = New("Offline welcome artwork", content);
            Height(hero, ClassicOfflineView.IllustrationHeight);
            view.illustration = hero.GetComponent<LayoutElement>();
            view.keeperPortrait = Picture("", Region("Shopkeeper and ledger", hero, .23f, .18f, .77f, .99f), OfflineSprite("keeper-ledger"));
            var banner = Region("Earnings title", hero, .23f, .015f, .77f, .20f);
            Face(banner, new Color32(250, 205, 112, 105),
                AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
            OfflineDialText(Fill("Title", banner), "OFFLINE EARNINGS", 13.5f, 10, Ink);

            var card = New("Offline rewards", content);
            Height(card, 161);
            var surface = AssetDatabase.LoadAssetAtPath<Sprite>(SyncArt + "skills-list-row.png");
            StatisticsSkin(Face(card, Color.white), surface);
            var payout = Region("Saved payout", card, .012f, .02f, .58f, .98f);
            var storage = Region("Storage", card, .582f, .02f, .99f, .98f);
            Face(Region("Gold divider", card, .58f, .095f, .583f, .905f), new Color32(195, 146, 64, 170));

            view.savedCoins = OfflineSprite("saved-coins");
            view.doubledCoins = OfflineSprite("doubled-coins");
            view.coinArt = Picture("", Region("Coin artwork", payout, .12f, .45f, .88f, .91f), view.savedCoins);
            view.amount = OfflineDialText(Region("Amount", payout, .035f, .215f, .965f, .495f), "₹215.9B", 29, 16,
                new Color32(166, 34, 73, 255), serif);
            view.rewardState = OfflineDialText(Region("Reward state", payout, .14f, .065f, .97f, .23f), "Already saved",
                13.5f, 10, Ink);
            view.savedCheck = Picture("", Region("Saved check", payout, .06f, .08f, .16f, .21f), OfflineSprite("saved-check")).gameObject;
            view.savedCheck.SetActive(false);

            var dialSlot = Region("Dial slot", storage, .045f, .22f, .955f, .964f);
            var dial = Fill("Storage dial", dialSlot);
            var aspect = dial.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1;
            Picture("", Fill("Gold dial track", dial), OfflineSprite("storage-dial-track"));
            view.timeFill = Picture("", Fill("Stored time", dial), OfflineSprite("storage-dial-fill"));
            view.timeFill.type = Image.Type.Filled;
            view.timeFill.fillMethod = Image.FillMethod.Radial360;
            view.timeFill.fillOrigin = (int)Image.Origin360.Top;
            view.timeFill.fillClockwise = true;
            view.timeFill.fillAmount = .25f;
            view.stored = OfflineDialText(Region("Time", dial, .10f, .37f, .90f, .63f), "2h / 8h", 16.5f, 11, Ink);
            view.storageState = OfflineDialText(Region("Storage state", storage, .02f, .052f, .98f, .245f), "Stored",
                14, 10, Ink, serif);

            var note = New("Ad feedback", content);
            Height(note, 20);
            view.adStatus = OfflineDialText(Fill("Message", note), "", 11, 10, Muted);
            note.gameObject.SetActive(false);
        }

        static void BuildOfflineActions(ClassicView view, ClassicOfflineView presenter)
        {
            var watch = OfflineAction(view, "Watch ad", ClassicOfflineView.ActionBottom);
            presenter.watch = Button(watch, "OfflineAd", "watch", "", "", blue);
            presenter.playIcon = Picture("", Region("Play", watch, .075f, .29f, .15f, .71f), OfflineSprite("play"));
            presenter.playIcon.color = Cream;
            presenter.watchLabel = OfflineDialText(Region("Label", watch, .17f, .09f, .98f, .91f), "Watch ad - 2x reward", 16.5f, 12, Cream);
            presenter.watch.interactable = false;

            var proceed = OfflineAction(view, "Continue",
                ClassicOfflineView.ActionBottom + ClassicOfflineView.ActionHeight + ClassicOfflineView.ActionGap);
            presenter.proceed = Button(proceed, "Offline", "close", "", "", ivory);
            OfflineDialText(Fill("Label", proceed, 8), "Continue", 17, 12, Ink);
        }

        static RectTransform OfflineAction(ClassicView view, string name, float bottom)
        {
            var rect = Bottom(name, view.window, ClassicOfflineView.ActionHeight, bottom);
            rect.offsetMin = new Vector2(14, rect.offsetMin.y);
            rect.offsetMax = new Vector2(-14, rect.offsetMax.y);
            return rect;
        }

        static TMP_Text OfflineDialText(RectTransform rect, string value, float size, float minimum, Color color, TMP_FontAsset font = null)
        {
            var text = Label("", rect, value, size, true, color, TextAlignmentOptions.Center, font);
            StatisticsText(text, size, minimum, TextAlignmentOptions.Center, color);
            if (font) text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        static Sprite OfflineSprite(string name)
        {
            string path = OfflineArt + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Missing approved offline art: " + path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
