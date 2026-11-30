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
        const float HudTargetSize = 48;
        const float HudEdge = 8;
        const float HudTop = 7;

        [MenuItem("Rocket Raja/Classic/Author Home HUD shortcuts")]
        public static void AuthorHomeHudShortcuts()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Edit Mode required when authoring HUD shortcuts.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before authoring HUD shortcuts.");

            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var world = ui.GetComponent<ClassicLayout>().world;
            if (world.Find("Right HUD shortcuts")) return;
            var settings = world.Find("Settings").GetComponent<Button>();
            var daily = ui.dailyLogin.entry.GetComponent<Button>();
            var ranks = ui.leaderboards.home;
            var marker = (RectTransform)ui.dailyLogin.readyMarker.transform;
            var cash = ui.textBindings.Single(binding => binding.key == "cash").text;
            var cashCaption = world.Find("Cash caption").GetComponent<TMP_Text>();
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            if (!settings || !daily || !ranks || !marker || !cash || !cashCaption || !bold)
                throw new InvalidOperationException("Main is missing a saved HUD shortcut or cash label.");
            var sprites = ImportHudShortcuts();

            var gear = (RectTransform)settings.transform;
            Undo.RecordObject(gear, "Align Settings with the HUD");
            gear.anchorMin = gear.anchorMax = gear.pivot = Vector2.up;
            gear.anchoredPosition = new Vector2(HudEdge, -HudTop);

            const float gap = 4;
            var right = New("Right HUD shortcuts", world);
            right.anchorMin = right.anchorMax = right.pivot = Vector2.one;
            right.sizeDelta = new Vector2(2 * HudTargetSize + gap, HudTargetSize);
            right.anchoredPosition = new Vector2(-HudEdge, -HudTop);
            var group = Undo.AddComponent<HorizontalLayoutGroup>(right.gameObject);
            group.spacing = gap;
            group.childAlignment = TextAnchor.UpperRight;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.childControlWidth = group.childControlHeight = false;
            Undo.SetTransformParent(daily.transform, right, "Group Daily Login with Ranks");
            Undo.SetTransformParent(ranks.transform, right, "Group Ranks with Daily Login");

            PaintHudShortcut(settings, sprites[0], sprites[1], "Settings", "Gear");
            PaintHudShortcut(daily, sprites[0], sprites[2], "Daily", "Calendar icon");
            PaintHudShortcut(ranks, sprites[0], sprites[3], "Ranks", "Rank chart", "Ranks label");
            Undo.RecordObject(marker, "Fit the Daily Login reward indicator");
            marker.anchorMin = marker.anchorMax = marker.pivot = Vector2.one;
            marker.anchoredPosition = new Vector2(-4, 0);
            marker.sizeDelta = Vector2.one * 8;
            marker.SetAsLastSibling();

            FitHudBalance(cash, 38, 4);
            FitHudBalance(cashCaption, 52, 36);
            cash.enableAutoSizing = true;
            cash.fontSize = cash.fontSizeMax = 31;
            cash.fontSizeMin = 15;
            cash.textWrappingMode = TextWrappingModes.NoWrap;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Home HUD shortcuts.");
            Debug.Log("Saved the aligned Home HUD shortcuts in Main.");
        }

        static void PaintHudShortcut(Button button, Sprite tile, Sprite symbol, string caption, params string[] oldParts)
        {
            var rect = (RectTransform)button.transform;
            var hit = button.GetComponent<Image>();
            var control = button.GetComponent<ClassicControl>();
            Undo.RecordObjects(new UnityEngine.Object[] { rect, button, hit, control }, "Paint the HUD shortcut");
            rect.sizeDelta = Vector2.one * HudTargetSize;
            hit.color = Color.clear;
            hit.sprite = null;
            hit.type = Image.Type.Simple;
            hit.raycastTarget = true;
            foreach (var name in oldParts)
            {
                var oldPart = rect.Find(name);
                if (oldPart) Undo.DestroyObjectImmediate(oldPart.gameObject);
            }

            var artwork = Fill("Painted shortcut", rect);
            var frame = Fixed("Painted tile", artwork, 5, 0, 38, 38);
            button.targetGraphic = Picture("", frame, tile, contain:false);
            button.transition = Selectable.Transition.ColorTint;
            var icon = Region("Centered symbol", frame, .5f, .5f, .5f, .5f);
            icon.sizeDelta = Vector2.one * 24;
            Picture("", icon, symbol);
            var text = Label("", Bottom("Shortcut label", artwork, 13, -1), caption, 10, true,
                Cream, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 8;
            text.fontSizeMax = 10;

            control.htmlStyle = 3;
            control.motionTarget = artwork;
        }

        static void FitHudBalance(TMP_Text label, float bottom, float top)
        {
            var rect = label.rectTransform;
            Undo.RecordObjects(new UnityEngine.Object[] { label, rect }, "Fit cash inside the HUD");
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(89, -bottom);
            rect.offsetMax = new Vector2(-114, -top);
            label.alignment = TextAlignmentOptions.Center;
        }

        static Sprite[] ImportHudShortcuts()
        {
            const string path = Local + "Home HUD/shortcuts.png";
            var names = new[] { "tile", "settings", "daily", "ranks" };
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            if (names.All(sprites.ContainsKey)) return names.Select(name => sprites[name]).ToArray();

            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("The Home HUD artwork is missing.");
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != 2172 || height != 724) throw new InvalidOperationException("Unexpected HUD sprite-sheet dimensions.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // Keep equal clear padding on each side of the measured silhouette.
            var slices = new[]
            {
                new Rect(54, 124, 509, 514), new Rect(672, 206, 365, 350),
                new Rect(1183, 214, 365, 350), new Rect(1694, 216, 397, 324)
            };
#pragma warning disable 0618
            importer.spritesheet = names.Select((name, i) => new SpriteMetaData
            {
                name = name, rect = slices[i]
            }).ToArray();
#pragma warning restore 0618
            importer.SaveAndReimport();
            sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            return names.Select(name => sprites[name]).ToArray();
        }
    }
}
