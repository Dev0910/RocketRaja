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
        const string ProductOverviewArt = Local + "ProductOverview/";
        const float ProductPreviewHeaderHeight = 65;
        static readonly Color32 ProductPreviewGold = new Color32(179, 137, 56, 170);

        [MenuItem("Rocket Raja/Classic/Author product look preview")]
        public static void RefineProductLookPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Product preview authoring requires Edit Mode");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before authoring the product preview");
            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var view = ui.dialogs.Single(dialog => dialog.route == "ProductDetail");
            var content = view.scroll.content;
            if (content.Find("Look comparison")) return;

            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Author the product look preview");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            serif = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            ivory = ui.ivoryButton;
            blue = ui.blueButton;
            var arrow = LoadLookArrow();
            var card = AssetDatabase.LoadAssetAtPath<Sprite>(ProductOverviewArt + "card.png");
            var track = AssetDatabase.LoadAssetAtPath<Sprite>(ProductOverviewArt + "bar.png");
            var flower = AssetDatabase.LoadAssetAtPath<Sprite>(ProductOverviewArt + "flower.png");
            if (!card || !track || !flower) throw new InvalidOperationException("Missing product overview art");

            foreach (Transform child in content.Cast<Transform>().ToArray()) Undo.DestroyObjectImmediate(child.gameObject);
            foreach (var component in content.GetComponents<Behaviour>().Where(component =>
                component is VerticalLayoutGroup || component is ContentSizeFitter))
                Undo.DestroyObjectImmediate(component);

            var bar = view.scroll.verticalScrollbar;
            view.scroll.verticalScrollbar = null;
            if (bar) Undo.DestroyObjectImmediate(bar.gameObject);
            view.scroll.horizontal = view.scroll.vertical = view.scroll.enabled = false;
            StatisticsBox(content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var body = (RectTransform)view.scroll.transform;
            body.offsetMin = new Vector2(12, 70);
            body.offsetMax = new Vector2(-12, -ProductPreviewHeaderHeight);
            view.preferredHeight = 594;

            texts.Clear();
            texts.AddRange(ui.textBindings.Where(binding => binding.text && binding.key != "product-title"));
            images.Clear();
            images.AddRange(ui.imageBindings.Where(binding => binding.image));
            FitProductLookHeader(view);

            ProductRule(content, "Title divider", .97f, flower);
            var hero = Region("Look comparison", content, .02f, .53f, .98f, .954f);
            var appearance = ui.progression ? ui.progression.appearances : null;
            ProductLookSlot(Region("Current look", hero, 0, 0, .46f, 1), "product-detail-art",
                "product-detail-level", "Now · Lv 75", appearance ? appearance.At(0, 1) : ui.productArt[0], card);
            ProductLookSlot(Region("Next look", hero, .54f, 0, 1, 1), "product-next-art",
                "product-next-level", "Next look · Lv 100", appearance ? appearance.At(0, 2) : ui.productArt[0], card);
            Picture("product-preview-arrow", Region("Look arrow", hero, .43f, .37f, .57f, .66f), arrow);
            ProductLookText("product-earnings", Region("Earnings", content, .04f, .431f, .96f, .525f),
                "₹1.53K / sec", 25, 15, new Color32(61, 92, 48, 255), TextAlignmentOptions.Center, serif);
            ProductRule(content, "Earnings divider", .416f, flower);

            var bonuses = Region("Product bonuses", content, 0, 0, 1, .387f);
            Face(bonuses, Color.white, card).pixelsPerUnitMultiplier = 2.5f;
            ProductBonus(Region("Milestone", bonuses, .07f, .53f, .93f, .96f), track,
                "Milestone", "product-milestone-reward", "×4 this product", "product-progress-label", "Lv 100", "product-progress", .5f);
            var rule = Region("Bonus divider", bonuses, .07f, .5f, .93f, .5f);
            rule.sizeDelta = new Vector2(0, .6f);
            Face(rule, ProductPreviewGold);
            ProductBonus(Region("Shelf synergy", bonuses, .07f, .055f, .93f, .483f), track,
                "Shelf synergy", "synergy-reward", "×2 all products", "synergy-progress-label", "2/8 at Lv 50", "synergy-progress", .25f);

            var done = Bottom("Done", view.window, 48, 13);
            done.offsetMin = new Vector2(14, done.offsetMin.y);
            done.offsetMax = new Vector2(-14, done.offsetMax.y);
            Button(done, "Close", "", "", "", ivory);
            ProductLookText("", Fill("Label", done, 8), "Done", 18, 14, Ink, TextAlignmentOptions.Center, serif);
            var frame = view.window.Find("Painted gold and cobalt frame");
            if (frame) frame.SetAsLastSibling();
            ClassicPopupClearanceAuthoring.ApplyBacking(view);

            if (ui.guidance)
            {
                ui.guidance.rows = ui.guidance.rows.Where(binding => binding.root && binding.route != view.route).ToArray();
                EditorUtility.SetDirty(ui.guidance);
            }
            ui.textBindings = texts.ToArray();
            ui.imageBindings = images.ToArray();
            var layout = ui.GetComponent<ClassicLayout>();
            layout.infoRows = layout.infoRows.Where(fit => fit.layout && fit.copy).ToArray();
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(control => control.targetGraphic))
                .Where(graphic => graphic).Distinct().ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(layout);
            layout.Apply();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main");
        }

        static void FitProductLookHeader(ClassicView view)
        {
            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(0, ProductPreviewHeaderHeight);
            foreach (var name in new[] { "Rule", "Red title ribbon", "Header flower" })
                if (header.Find(name)) header.Find(name).gameObject.SetActive(false);
            var close = header.Find("Close");
            if (close) Undo.DestroyObjectImmediate(close.gameObject);

            var title = header.Find("Title").GetComponent<TMP_Text>();
            StatisticsBox(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(58, 5), new Vector2(-58, -5));
            title.font = serif;
            title.fontStyle = FontStyles.Bold;
            StatisticsText(title, 25, 14, TextAlignmentOptions.Center, Ink);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.overflowMode = TextOverflowModes.Ellipsis;
            texts.Add(new ClassicTextBinding { key = "product-title", text = title });

            var info = header.GetComponentsInChildren<ClassicControl>(true).FirstOrDefault(control => control.action == "Info");
            if (!info)
            {
                var rect = Fixed("Information", header, 10, 8, 48, 48);
                var button = Button(rect, "Info", "product-levels", "", "", blue);
                var hit = (Image)button.targetGraphic;
                hit.sprite = null;
                hit.color = Color.clear;
                Picture("", Fill("Info circle", rect, 13), AssetDatabase.LoadAssetAtPath<Sprite>(SyncArt + "ring.png")).color = Ink;
                ProductLookText("", Fill("i", rect, 8), "i", 17, 14, Ink, TextAlignmentOptions.Center, serif);
                info = button.GetComponent<ClassicControl>();
            }
            StatisticsBox((RectTransform)info.transform, Vector2.up, Vector2.up, new Vector2(10, -56), new Vector2(58, -8));
        }

        static void ProductLookSlot(RectTransform slot, string artKey, string levelKey, string caption, Sprite art, Sprite badgeArt)
        {
            Picture(artKey, Region("Product artwork", slot, .035f, .19f, .965f, 1), art);
            var badge = Region("Level badge", slot, .015f, .015f, .985f, .177f);
            Face(badge, Color.white, badgeArt).pixelsPerUnitMultiplier = 2.4f;
            ProductLookText(levelKey, Fill("Level", badge, 2), caption, 13, 9, Ink, TextAlignmentOptions.Center, serif);
        }

        static void ProductRule(Transform parent, string name, float y, Sprite flower)
        {
            var rule = Region(name, parent, .17f, y, .83f, y);
            rule.sizeDelta = new Vector2(0, .7f);
            Face(Region("Left line", rule, 0, 0, .455f, 1), ProductPreviewGold);
            Face(Region("Right line", rule, .545f, 0, 1, 1), ProductPreviewGold);
            var emblem = New("Flower", rule);
            emblem.anchorMin = emblem.anchorMax = new Vector2(.5f, .5f);
            emblem.sizeDelta = Vector2.one * 9;
            Picture("", emblem, flower);
        }

        static void ProductBonus(RectTransform row, Sprite bar, string title, string rewardKey, string reward,
            string goalKey, string goal, string fillKey, float fraction)
        {
            ProductLookText("", Region("Title", row, 0, .65f, .60f, 1), title, 17.5f, 12,
                Ink, TextAlignmentOptions.MidlineLeft, serif);
            var goalBadge = Region("Goal badge", row, .62f, .65f, 1, .99f);
            Face(goalBadge, Color.white, bar).pixelsPerUnitMultiplier = 2.8f;
            ProductLookText(goalKey, Fill("Goal", goalBadge, 2), goal, 11.5f, 8.5f, Cream, TextAlignmentOptions.Center);
            ProductLookText(rewardKey, Region("Reward", row, 0, .33f, 1, .67f), reward, 12.5f, 10,
                new Color32(53, 88, 102, 255), TextAlignmentOptions.MidlineLeft);
            var progress = Region("Progress track", row, 0, .065f, 1, .31f);
            Face(progress, Color.white, bar).pixelsPerUnitMultiplier = 2.8f;
            var fill = Face(Fill("Progress fill", progress, 1.3f), new Color32(39, 171, 168, 255));
            ConfigureProgressFill(fill);
            fill.fillAmount = fraction;
            images.Add(new ClassicImageBinding { key = fillKey, image = fill });
        }

        static TMP_Text ProductLookText(string key, RectTransform rect, string value, float size, float minimum,
            Color color, TextAlignmentOptions alignment, TMP_FontAsset font = null)
        {
            var text = Label(key, rect, value, size, true, color, alignment, font);
            StatisticsText(text, size, minimum, alignment, color);
            if (font) text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        static Sprite LoadLookArrow()
        {
            const string path = ProductOverviewArt + "look-arrow.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Missing approved product preview arrow");
            if (importer.textureType != TextureImporterType.Sprite)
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
