using System;
using System.Linq;
using RocketRaja.Classic;
using RocketRaja.Cloud;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    /// <summary>Authors the reviewed popup clearance into saved UI. Never runs in a player.</summary>
    public static class ClassicPopupClearanceAuthoring
    {
        const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
        const string PaperSpritePath = "Assets/Game/Bootstrap/Art/Rounded Surface.png";

        [MenuItem("Rocket Raja/Classic/Fit Daily Login popup paper")]
        public static void ApplyDailyLoginBacking()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required");
            var main = SceneManager.GetSceneByPath(BuildClassicUI.ScenePath);
            if (!main.isLoaded) main = EditorSceneManager.OpenScene(BuildClassicUI.ScenePath);
            if (main.isDirty) throw new InvalidOperationException("Save Main before fitting Daily Login paper");
            var ui = main.GetRootGameObjects().Single(g => g.name == BuildClassicUI.RootName).GetComponent<ClassicUI>();
            ApplyBacking(ui.dialogs.Single(view => view.route == ClassicDailyLogin.Route));
            EditorSceneManager.MarkSceneDirty(main);
            if (!EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Could not save Daily Login paper");
        }

        [MenuItem("Rocket Raja/Classic/Fit paper inside popup frames")]
        public static void ApplySavedBacking()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required");
            var main = SceneManager.GetSceneByPath(BuildClassicUI.ScenePath);
            if (!main.isLoaded || main.isDirty)
                throw new InvalidOperationException("Open saved Main before fitting popup paper");

            var ui = main.GetRootGameObjects().Single(g => g.name == BuildClassicUI.RootName).GetComponent<ClassicUI>();
            foreach (var view in ui.dialogs) ApplyBacking(view);
            EditorSceneManager.MarkSceneDirty(main);
            if (!EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Could not save Main");
        }

        [MenuItem("Rocket Raja/Classic/Refine all popup close spacing")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required");
            var main = SceneManager.GetSceneByPath(BuildClassicUI.ScenePath);
            var bootstrap = SceneManager.GetSceneByPath(BootstrapPath);
            if (!main.isLoaded || !bootstrap.isLoaded || main.isDirty || bootstrap.isDirty)
                throw new InvalidOperationException("Open saved Main and Bootstrap before refining popup clearance");
            var ui = main.GetRootGameObjects().Single(g => g.name == BuildClassicUI.RootName).GetComponent<ClassicUI>();
            foreach (var view in ui.dialogs) ApplyView(view);
            var root = bootstrap.GetRootGameObjects().Single(g => g.name == "Bootstrap Canvas");
            ApplyBootstrap((RectTransform)(root.transform.Find("Local Recovery Safe Area/Ivory Status Panel") ?? root.transform.Find("Safe Area/Ivory Status Panel")));
            Canvas.ForceUpdateCanvases();
            ui.GetComponent<ClassicLayout>().Apply();
            EditorSceneManager.MarkSceneDirty(main); EditorSceneManager.SaveScene(main);
            EditorSceneManager.MarkSceneDirty(bootstrap); EditorSceneManager.SaveScene(bootstrap);
        }

        // Called last by scoped builders so a later art refinement retains the shared clearance.
        public static void ApplyView(ClassicView view)
        {
            ApplyBacking(view);
            if (view.route == "SaveRecovery" || view.route == "RecoveryExit") return;
            if (view.route == ClassicLeaderboards.Route && view.window.Find("All-time standings")) return;
            if (view.route == "ProductDetail" && view.scroll.content.Find("Look comparison")) return;
            if (view.route == "Prestige" && view.scroll.content.Find("Stall journey"))
            {
                BuildClassicUI.FitPrestigeHeader(view);
                return;
            }
            if (view.route == "Offline" && view.scroll.content.Find("Offline rewards"))
            {
                BuildClassicUI.FitOfflineDialHeader(view);
                return;
            }
            var header = view.window.Find("Header") as RectTransform;
            var close = (header ? header.Find("Close") : view.window.Find("Close")) as RectTransform;
            if (!close) throw new InvalidOperationException("Missing saved close: " + view.route);
            if (view.route == "Achievements" && header.Find("Ledger trophy"))
            {
                FitAchievementLedger(view, header, close);
                return;
            }
            Undo.RecordObject(close, "Inset popup close");
            float inset = view.route == "CardDetail" ? 36 : 22;
            Box(close, Vector2.one, Vector2.one, new Vector2(-inset - 48, -inset - 48), new Vector2(-inset, -inset));
            if (view.route == "CardDetail")
            {
                // Reserve a fixed top band inside all three rarity frames. Keep the artwork bottom.
                ShiftCard((RectTransform)view.window.Find("Card name"), false);
                ShiftCard((RectTransform)view.window.Find("Level badge"), false);
                ShiftCard((RectTransform)view.window.Find("Rarity"), false);
                ShiftCard((RectTransform)view.window.Find("Illustration"), true);
                return;
            }
            bool skills = view.route == "Skills";
            float height = skills ? 100 : view.route == "Statistics" ? 96 : 88;
            Undo.RecordObject(header, "Reserve popup header");
            header.sizeDelta = new Vector2(header.sizeDelta.x, height);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            Undo.RecordObject(title, "Reserve popup title gutter");
            Undo.RecordObject(title.rectTransform, "Reserve popup title gutter");
            Box(title.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(74, skills ? 36 : 12), new Vector2(-74, -12));
            title.margin = Vector4.zero; title.alignment = TextAlignmentOptions.Center;
            title.textWrappingMode = TextWrappingModes.Normal; title.enableAutoSizing = true;
            if (skills)
            {
                var subtitle = (RectTransform)header.Find("Subtitle");
                Undo.RecordObject(subtitle, "Reserve Skills subtitle");
                Box(subtitle, Vector2.zero, Vector2.one, new Vector2(12, 5), new Vector2(-12, -70));
            }
            var body = (RectTransform)view.scroll.transform;
            Undo.RecordObject(body, "Keep popup body below header");
            body.offsetMax = new Vector2(body.offsetMax.x, -height - (view.route == "Statistics" ? 4 : 2));
        }

        static void FitAchievementLedger(ClassicView view, RectTransform header, RectTransform close)
        {
            var title = (RectTransform)header.Find("Title");
            var trophy = (RectTransform)header.Find("Ledger trophy");
            var summary = (RectTransform)view.window.Find("Ledger summary");
            var body = (RectTransform)view.scroll.transform;
            Undo.RecordObjects(new UnityEngine.Object[] { header, title, trophy, close, summary, body }, "Fit achievement ledger");
            header.sizeDelta = new Vector2(header.sizeDelta.x, 76);
            Box(close, Vector2.one, Vector2.one, new Vector2(-64, -62), new Vector2(-16, -14));
            Box(trophy, Vector2.up, Vector2.up, new Vector2(13, -66), new Vector2(68, -10));
            Box(title, Vector2.zero, Vector2.one, new Vector2(70, 9), new Vector2(-70, -9));
            Box(summary, Vector2.up, Vector2.one, new Vector2(12, -121), new Vector2(-12, -76));
            Box(body, Vector2.zero, Vector2.one, new Vector2(10, 35), new Vector2(-10, -127));
        }

        internal static void ApplyBacking(ClassicView view)
        {
            var frame = view.window.Find("Painted gold and cobalt frame");
            bool talentCard = view.route == "CardDetail";
            if (!talentCard && (!frame || !frame.gameObject.activeSelf)) return;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PaperSpritePath);
            if (!sprite) throw new InvalidOperationException("Missing rounded popup paper sprite");
            var surface = view.window.GetComponent<Image>();
            Undo.RecordObject(surface, "Fit paper inside the painted frame");

            if (view.route == ClassicDailyLogin.Route || view.route == ClassicLeaderboards.Route)
            {
                FitInsetPaper(view.window, surface, sprite);
                return;
            }

            if (talentCard)
            {
                // The card art has transparent margins on all four sides.
                var existing = view.window.Find("Talent card paper");
                var paper = existing ? existing.GetComponent<Image>() : null;
                if (!paper)
                {
                    var backing = new GameObject("Talent card paper", typeof(RectTransform), typeof(Image));
                    Undo.RegisterCreatedObjectUndo(backing, "Add fitted Talent card paper");
                    backing.transform.SetParent(view.window, false);
                    backing.transform.SetAsFirstSibling();
                    paper = backing.GetComponent<Image>();
                    paper.color = surface.color;
                    paper.raycastTarget = false;
                }
                Undo.RecordObject(paper, "Fit Talent card paper");
                Undo.RecordObject(paper.rectTransform, "Inset Talent card paper");
                Box(paper.rectTransform, Vector2.zero, Vector2.one, Vector2.one * 4, Vector2.one * -4);
                paper.sprite = sprite;
                paper.type = Image.Type.Sliced;
                paper.pixelsPerUnitMultiplier = 2.75f;
                var hitColor = surface.color;
                hitColor.a = 0;
                surface.color = hitColor;
                return;
            }

            if (surface.sprite && surface.sprite.name == "skills-list-panel")
                surface.color = new Color32(255, 244, 219, 255);
            surface.sprite = sprite;
            surface.type = Image.Type.Sliced;
            surface.pixelsPerUnitMultiplier = 1.8f;

            if (view.window.Find("Gouache paper") is RectTransform texture)
            {
                Undo.RecordObject(texture, "Inset the product paper texture");
                Box(texture, Vector2.zero, Vector2.one, Vector2.one * 7, Vector2.one * -7);
            }
        }

        static void FitInsetPaper(RectTransform window, Image surface, Sprite sprite)
        {
            const string Name = "Inset parchment";
            var existing = window.Find(Name);
            var paper = existing ? existing.GetComponent<Image>() : null;
            if (!paper)
            {
                var backing = new GameObject(Name, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(backing, "Inset popup parchment");
                backing.transform.SetParent(window, false);
                backing.transform.SetAsFirstSibling();
                paper = backing.GetComponent<Image>();
                paper.color = surface.color;
            }

            Undo.RecordObjects(new UnityEngine.Object[] { paper, paper.rectTransform }, "Fit popup parchment");
            // The painted border begins inside the sliced sprite's transparent gutter.
            var inset = Vector2.one * 4;
            Box(paper.rectTransform, Vector2.zero, Vector2.one, inset, -inset);
            paper.sprite = sprite;
            paper.type = Image.Type.Sliced;
            paper.pixelsPerUnitMultiplier = 2.25f;
            paper.raycastTarget = false;
            // Keep the existing window hit target while drawing the paper inside the visible frame.
            surface.color = Color.clear;
        }

        public static void ApplyBootstrap(RectTransform panel)
        {
            const float scale = 3; // Bootstrap's saved 1080 reference uses 3x Main's logical units.
            var close = (RectTransform)panel.Find("Close popup");
            Undo.RecordObject(close, "Inset startup popup close");
            Box(close, Vector2.one, Vector2.one, new Vector2(-70, -70) * scale, new Vector2(-22, -22) * scale);
            var scroll = (RectTransform)panel.Find("Popup scroll");
            Undo.RecordObject(scroll, "Reserve startup popup header");
            scroll.offsetMax = new Vector2(scroll.offsetMax.x, -88 * scale);
            var sizer = panel.GetComponent<BootstrapPopupSize>();
            if (!sizer) sizer = Undo.AddComponent<BootstrapPopupSize>(panel.gameObject);
            Undo.RecordObject(sizer, "Size startup popup including close clearance");
            sizer.content = (RectTransform)scroll.Find("Viewport/Content");
            sizer.padding = 312; // Existing 36 bottom inset + 264 top band + 12 layout slack.
        }

        static void ShiftCard(RectTransform rect, bool keepBottom)
        {
            Undo.RecordObject(rect, "Reserve talent card close band");
            // Set absolute offsets, making this operation repeatable after other card authoring.
            rect.offsetMin = new Vector2(rect.offsetMin.x, keepBottom ? 0 : -52);
            rect.offsetMax = new Vector2(rect.offsetMax.x, -52);
        }

        static void Box(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = low; rect.offsetMax = high;
        }
    }
}
