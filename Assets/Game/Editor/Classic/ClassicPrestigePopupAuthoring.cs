using System;
using System.Linq;
using RocketRaja.Classic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RocketRaja.Editor
{
    public static partial class BuildClassicUI
    {
        const string PrestigeArt = Local + "Art/Prestige/";
        const float PrestigeHeaderHeight = 66;
        static readonly Color32 PrestigeGold = new Color32(195, 146, 64, 170);

        [MenuItem("Rocket Raja/Classic/Add Prestige progress bar")]
        public static bool AddPrestigeProgressBar()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open the saved Main scene in Edit Mode first.");
            var owner = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var card = (RectTransform)owner.dialogs.Single(view => view.route == "Prestige").scroll.content.Find("Run progress");
            if (card.Find("Prestige progress track")) return false;
            CreatePrestigeProgressBar(card);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main.");
            return true;
        }

        [MenuItem("Rocket Raja/Classic/Refine Prestige popup")]
        public static void RefinePrestigePopup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prestige authoring requires Edit Mode");
            var scene = EditorSceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before refining Prestige");
            ui = scene.GetRootGameObjects().Single(g => g.name == RootName).GetComponent<ClassicUI>();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            serif = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            var view = ui.dialogs.Single(v => v.route == "Prestige");
            var layout = ui.GetComponent<ClassicLayout>();

            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Refine Prestige presentation");
            texts.Clear();
            texts.AddRange(ui.textBindings);
            if (!view.scroll.content.Find("Stall journey")) AuthorPrestigePopup(view);
            RemoveStatisticsPoint();
            UpdatePrestigeCopy();
            layout.infoRows = layout.infoRows.Where(fit => fit.layout && fit.copy).ToArray();
            ui.textBindings = texts.ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(layout);
            Canvas.ForceUpdateCanvases();
            layout.Apply();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main");
        }

        static void AuthorPrestigePopup(ClassicView view)
        {
            var content = view.scroll.content;
            texts.RemoveAll(binding => binding.text && binding.text.transform.IsChildOf(content));
            foreach (Transform child in content.Cast<Transform>().ToArray())
                if (child.name != "Contextual guidance") Undo.DestroyObjectImmediate(child.gameObject);
            var guidance = content.Find("Contextual guidance");
            if (guidance) guidance.gameObject.SetActive(false);
            var duplicate = view.window.Find("Prestige consequence summary");
            if (duplicate) Undo.DestroyObjectImmediate(duplicate.gameObject);

            FitPrestigeHeader(view);
            var scroll = (RectTransform)view.scroll.transform;
            scroll.offsetMin = new Vector2(10, 112);
            scroll.offsetMax = new Vector2(-10, -PrestigeHeaderHeight);
            if (view.scroll.verticalScrollbar)
            {
                var scrollbar = view.scroll.verticalScrollbar;
                view.scroll.verticalScrollbar = null;
                Undo.DestroyObjectImmediate(scrollbar.gameObject);
            }
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(7, 7, 3, 5);
            flow.spacing = 8;
            view.preferredHeight = 636;

            var journey = New("Stall journey", content);
            Height(journey, 190);
            Picture("", Fill("Painted stalls", journey), PrestigeSprite("stall-journey"));

            var summary = PrestigeCard(content, "Next run bonuses", 97);
            string[] icons = { "product-income", "tap-earnings", "talent-draws" };
            string[] labels = { "Product income", "Tap earnings", "Free Talent draws" };
            for (int i = 0; i < labels.Length; i++)
            {
                var tile = Region(labels[i], summary, i / 3f, 0, (i + 1) / 3f, 1);
                Picture("", Region("Artwork", tile, .24f, .47f, .76f, .94f), PrestigeSprite(icons[i]));
                PrestigeLabel("prestige-" + icons[i], Region("Amount", tile, .045f, .21f, .955f, .52f),
                    "—", 22, 14, true, Ink, TextAlignmentOptions.Center);
                PrestigeLabel("", Region("Caption", tile, .03f, .05f, .97f, .26f),
                    labels[i], 11.5f, 9, false, Ink, TextAlignmentOptions.Center);
                if (i > 0) Face(Region("Gold divider", tile, 0, .14f, .006f, .84f), PrestigeGold);
            }

            var locked = PrestigeCard(content, "Run progress", 97);
            PrestigeLabel("", Region("Heading", locked, .04f, .59f, .96f, .91f),
                "Earn to begin again", 20, 16, true, Ink, TextAlignmentOptions.Center, serif);
            PrestigeLabel("prestige-progress", Region("Earnings", locked, .06f, .22f, .94f, .64f),
                "—", 16, 11, true, Ink, TextAlignmentOptions.Center);
            CreatePrestigeProgressBar(locked);
            locked.gameObject.SetActive(false);

            PrestigeConsequence(content, "Resets", "Cash, levels, upgrades, skills & effects", "resets", 64);
            PrestigeConsequence(content, "Keeps", "Talent, Kaju Katli, free draws, discoveries & décor", "keeps", 70);
            if (guidance) guidance.SetAsLastSibling();
            FitPrestigeButton(view, "Begin again", true, 45, 60);
            FitPrestigeButton(view, "Keep growing", false, 44, 12);
        }

        static void CreatePrestigeProgressBar(RectTransform card)
        {
            var earnings = (RectTransform)card.Find("Earnings");
            Undo.RecordObject(earnings, "Fit Prestige earnings above the progress bar");
            Put(earnings, .06f, .29f, .94f, .64f);
            var track = Region("Prestige progress track", card, .09f, .12f, .91f, .24f);
            Face(track, new Color32(174, 142, 86, 255));
            var inset = Fill("Track inset", track, 1);
            Face(inset, new Color32(231, 214, 177, 255));
            var fill = Face(Fill("Fill", inset), new Color32(42, 127, 117, 255));
            ConfigureProgressFill(fill);
            fill.fillAmount = 0;
            Undo.RegisterCreatedObjectUndo(track.gameObject, "Add Prestige progress bar");
        }

        internal static void FitPrestigeHeader(ClassicView view)
        {
            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(0, PrestigeHeaderHeight);
            foreach (var name in new[] { "Rule", "Red title ribbon" })
                if (header.Find(name)) header.Find(name).gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            StatisticsBox(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(13, 6), new Vector2(-65, -6));
            StatisticsText(title, 23, 16, TextAlignmentOptions.Center, Ink);
            title.font = serif ? serif : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.text = "A brighter beginning";
            var close = (RectTransform)header.Find("Close");
            StatisticsBox(close, Vector2.one, Vector2.one, new Vector2(-60, -57), new Vector2(-12, -9));
        }

        static void FitPrestigeButton(ClassicView view, string name, bool primaryAction, float height, float bottom)
        {
            var rect = (RectTransform)view.window.Find(name);
            StatisticsBox(rect, Vector2.zero, Vector2.right, new Vector2(14, bottom), new Vector2(-14, bottom + height));
            var button = rect.GetComponent<Button>();
            var image = button.targetGraphic as Image;
            image.sprite = primaryAction ? ui.blueButton : ui.ivoryButton;
            image.overrideSprite = null;
            image.color = Color.white;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 3;
            rect.GetComponent<ClassicControl>().htmlStyle = 0;
            StatisticsText(rect.GetComponentInChildren<TMP_Text>(true), 16, 13, TextAlignmentOptions.Center,
                primaryAction ? Cream : Ink);
        }

        static RectTransform PrestigeCard(Transform parent, string name, float height)
        {
            var card = New(name, parent);
            Height(card, height);
            var surface = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/skills-list-row.png");
            StatisticsSkin(Face(card, Color.white), surface);
            return card;
        }

        static void PrestigeConsequence(Transform parent, string title, string copy, string icon, float height)
        {
            var card = PrestigeCard(parent, title, height);
            Picture("", Region("Artwork", card, .035f, .17f, .16f, .83f), PrestigeSprite(icon));
            Face(Region("Gold divider", card, .18f, .19f, .182f, .81f), PrestigeGold);
            PrestigeLabel("", Region("Heading", card, .21f, .49f, .96f, .93f),
                title, 18.5f, 16, true, Ink, TextAlignmentOptions.MidlineLeft, serif);
            PrestigeLabel("", Region("Copy", card, .21f, .08f, .96f, .53f),
                copy, 12.5f, 10, false, Ink, TextAlignmentOptions.MidlineLeft);
        }

        static void PrestigeLabel(string key, RectTransform rect, string value, float size, float min,
            bool heavy, Color color, TextAlignmentOptions align, TMP_FontAsset font = null)
        {
            var text = Label(key, rect, value, size, heavy, color, align, font);
            StatisticsText(text, size, min, align, color);
            text.overflowMode = TextOverflowModes.Ellipsis;
            if (font && heavy) text.fontStyle = FontStyles.Bold;
        }

        static Sprite PrestigeSprite(string name)
        {
            string path = PrestigeArt + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Missing approved Prestige art: " + path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void UpdatePrestigeCopy()
        {
            foreach (var binding in texts.Where(binding => binding.key == "fame"))
            {
                binding.key = "prestige-perks";
                binding.text.name = "Prestige bonuses";
                binding.text.text = "Products ×1 · taps ×1";
            }
            foreach (var label in ui.GetComponentsInChildren<TMP_Text>(true))
            {
                label.text = label.text
                    .Replace("keeping Fame, Talent, KK, free credits, discoveries and decorations", "keeping Talent, Kaju Katli, free draws, discoveries and décor")
                    .Replace("Talent, Fame and lifetime discoveries", "Talent and lifetime discoveries")
                    .Replace("cards, Fame and settings", "cards, Prestige progress and settings");
            }
            if (!ui.guidance) return;
            foreach (var topic in ui.guidance.topics)
            {
                topic.brief = topic.brief.Replace("Fame, cards and shop progress stay.", "Cards and shop progress stay.");
                topic.body = topic.body.Replace("never Fame or completed prestiges", "regardless of completed Prestiges")
                    .Replace("Fame, Talent, unique purchases and decorations stay.", "Talent, discoveries and decorations stay.")
                    .Replace("Fame and cards improve this rebuild.", "Prestige bonuses and cards improve this rebuild.")
                    .Replace("Fame raises income; free draw credits and KK are separate balances.", "Free draws and Kaju Katli are separate balances.");
            }
            EditorUtility.SetDirty(ui.guidance);
        }
    }
}
