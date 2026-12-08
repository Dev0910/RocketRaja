using System;
using System.Collections.Generic;
using System.Linq;
using RocketRaja.Classic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    public static class ClassicKeeperAnimationAuthoring
    {
        const string IdleSheet = "Assets/Game/ClassicUI/Shopkeeper Motion.png";
        const string GestureSheet = "Assets/Game/ClassicUI/Shopkeeper Dialogue and Celebration.png";
        const string RepertoireSheet = "Assets/Game/ClassicUI/Shopkeeper Repertoire.png";
        const int CellWidth = 184, CellHeight = 194, Gutter = 2;
        static readonly int[] IdleMilliseconds = { 580, 340, 330, 330, 380, 60, 90, 70, 340, 370, 430 };
        static readonly int[] MilestoneMilliseconds = { 100, 115, 330, 150, 160 };
        static readonly int[] SpeechMilliseconds = { 180, 245, 165, 235, 150, 240, 205, 150, 245, 240, 270 };
        static readonly (string name, int[] timing)[] Repertoire =
        {
            ("restock", new[] { 150, 160, 290, 250, 250 }),
            ("welcome-back", new[] { 160, 330, 190, 270, 440 }),
            ("prestige", new[] { 150, 240, 420, 200, 260 }),
            ("bulk-order", new[] { 155, 115, 230, 180, 320 }),
            ("festival-rush", new[] { 145, 145, 165, 150, 220 }),
            ("quiet-fidget", new[] { 220, 260, 220, 390, 270 })
        };

        [MenuItem("Rocket Raja/Classic/Install shopkeeper sprite animations")]
        public static void Apply()
        {
            var scene = SceneManager.GetSceneByPath(BuildClassicUI.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(BuildClassicUI.ScenePath);
            var ui = ClassicImportQA.UI;
            Configure(ui.motion);
            ConfigurePresentation(ui);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        internal static void Configure(ClassicMotion motion)
        {
            var slices = Slices("milestone", MilestoneMilliseconds.Length, CellHeight)
                .Concat(Slices("tutorial-talk", SpeechMilliseconds.Length, 0)).ToArray();
            ImportSheet(GestureSheet, SpeechMilliseconds.Length, 2, slices);
            var repertoireSlices = Repertoire.SelectMany((entry, row) =>
                Slices(entry.name, entry.timing.Length, (Repertoire.Length - 1 - row) * CellHeight)).ToArray();
            ImportSheet(RepertoireSheet, Repertoire[0].timing.Length, Repertoire.Length, repertoireSlices);
            var idle = LoadSprites(IdleSheet);
            var gestures = LoadSprites(GestureSheet);
            var repertoire = LoadSprites(RepertoireSheet);
            motion.keeperIdle = Bind(idle, "idle", IdleMilliseconds);
            motion.keeperMilestone = Bind(gestures, "milestone", MilestoneMilliseconds);
            motion.keeperSpeech = Bind(gestures, "tutorial-talk", SpeechMilliseconds);
            var clips = Repertoire.ToDictionary(entry => entry.name, entry => Bind(repertoire, entry.name, entry.timing));
            motion.keeperRestock = clips["restock"];
            motion.keeperWelcome = clips["welcome-back"];
            motion.keeperPrestige = clips["prestige"];
            motion.keeperBulkOrder = clips["bulk-order"];
            motion.keeperFestivalRush = clips["festival-rush"];
            motion.keeperQuiet = clips["quiet-fidget"];
        }

        internal static void ConfigurePresentation(ClassicUI ui)
        {
            var motion = ui.motion;
            motion.keeperSkillPortrait = ui.imageBindings?.FirstOrDefault(binding => binding.key == "skill-art")?.image;
            EditorUtility.SetDirty(motion);

            // Keep the shopkeeper above the stall's festival effects and below tutorial dialogue.
            var festival = ui.festivalFeel;
            if (festival && festival.scene.parent == motion.keeper.parent &&
                motion.keeper.GetSiblingIndex() < festival.scene.GetSiblingIndex())
                motion.keeper.SetSiblingIndex(festival.scene.GetSiblingIndex());

            var offline = ui.offlineView;
            if (!offline || !offline.amount || offline.keeperPortrait || motion.keeperWelcome.Length == 0) return;
            var portrait = offline.amount.transform.parent.Find("Coins")?.GetComponent<Image>();
            if (!portrait) throw new InvalidOperationException("The offline earnings artwork slot was not found.");
            offline.keeperPortrait = portrait;
            portrait.sprite = motion.keeperWelcome[motion.keeperWelcome.Length - 1].sprite;
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            EditorUtility.SetDirty(offline);
            EditorUtility.SetDirty(portrait);
        }

        static void ImportSheet(string path, int columns, int rows, SpriteMetaData[] slices)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Missing shopkeeper sprite sheet: " + path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != CellWidth * columns || height != rows * CellHeight)
                throw new InvalidOperationException("Shopkeeper sprite sheet dimensions do not match the frame grid: " + path);

#pragma warning disable 0618
            if (importer.spriteImportMode != SpriteImportMode.Multiple ||
                !importer.spritesheet.Select(sprite => sprite.name).SequenceEqual(slices.Select(sprite => sprite.name)))
            {
                importer.textureType = TextureImporterType.Sprite;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = slices;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
#pragma warning restore 0618
        }

        static Dictionary<string, Sprite> LoadSprites(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .ToDictionary(sprite => sprite.name, StringComparer.Ordinal);

        static ClassicMotion.KeeperFrame[] Bind(Dictionary<string, Sprite> sprites, string animation, int[] timings) =>
            timings.Select((ms, i) =>
                new ClassicMotion.KeeperFrame { sprite = sprites[FrameName(animation, i)], milliseconds = ms }).ToArray();

        static SpriteMetaData[] Slices(string animation, int count, int bottom) =>
            Enumerable.Range(0, count).Select(i => new SpriteMetaData
            {
                name = FrameName(animation, i),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(.5f, .5f),
                rect = new Rect(i * CellWidth + Gutter, bottom + Gutter,
                    CellWidth - 2 * Gutter, CellHeight - 2 * Gutter)
            }).ToArray();

        static string FrameName(string animation, int index) => $"keeper-{animation}-{index + 1:00}";
    }
}
