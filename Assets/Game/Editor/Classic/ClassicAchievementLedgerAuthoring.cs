using System;
using System.Collections.Generic;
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
        const string LedgerAtlas = "Assets/Game/ClassicUI/Achievements/ledger-atlas.png";
        static readonly string[] LedgerNames = { "trophy", "kaju", "stall", "four-products", "eight-products", "prestige", "taps", "earnings", "upgrades" };
        // Pixel rectangles on the generated atlas, measured from its top left.
        static readonly Rect[] LedgerRects = {
            new Rect(0,80,455,315), new Rect(460,90,350,295), new Rect(820,50,410,350),
            new Rect(0,415,410,355), new Rect(425,420,390,350), new Rect(825,420,410,355),
            new Rect(0,790,410,400), new Rect(420,790,400,400), new Rect(830,790,410,400)
        };

        [MenuItem("Rocket Raja/Classic/Add new achievement tracks")]
        public static string AddAchievementTracks()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required");
            var main = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !main.isLoaded;
            if (opened) main = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (main.isDirty) throw new InvalidOperationException("Save existing Main edits before authoring achievement tracks");
                var owner = main.GetRootGameObjects().Single(g => g.name == RootName).GetComponent<ClassicUI>();
                var content = owner.dialogs.Single(v => v.route == "Achievements").scroll.content;
                var rows = owner.achievementRows.ToList();
                var known = rows.Select(r => RedesignAchievements.All.Single(a => a.Id == r.id).Metric).ToHashSet();
                var missing = RedesignAchievements.All.Where(a => !known.Contains(a.Metric))
                    .GroupBy(a => a.Metric).Select(stages => stages.First()).ToArray();
                if (missing.Length == 0) return "Every achievement track already has a ledger row.";

                var template = rows.First().claim.transform.parent.gameObject;
                var layout = owner.GetComponent<ClassicLayout>();
                const string undo = "Add achievement tracks";
                Undo.RecordObjects(new UnityEngine.Object[] { owner, layout, owner.achievementClaimedCount }, undo);
                var newTouchGraphics = new List<Graphic>();
                foreach (var definition in missing)
                {
                    var art = NewTrackArtwork(owner, definition.Metric);
                    if (!art) throw new InvalidOperationException("Missing ledger art for " + definition.Metric);
                    var card = UnityEngine.Object.Instantiate(template, content, false);
                    Undo.RegisterCreatedObjectUndo(card, undo);
                    card.name = definition.Id;
                    var root = card.transform;
                    var claim = root.Find("Claim reward").GetComponent<Button>();
                    var control = claim.GetComponent<ClassicControl>();
                    control.parameter = definition.Id;
                    var binding = new ClassicAchievementRow
                    {
                        id = definition.Id,
                        title = root.Find("Title").GetComponent<TMP_Text>(),
                        description = root.Find("Description").GetComponent<TMP_Text>(),
                        progress = root.Find("Progress").GetComponent<TMP_Text>(),
                        reward = root.Find("Reward").GetComponent<TMP_Text>(),
                        claim = claim,
                        action = claim.GetComponentInChildren<TMP_Text>(true),
                        fill = root.Find("Progress track/Fill").GetComponent<Image>(),
                        rewardIcon = root.Find("Kaju Katli artwork").GetComponent<Image>()
                    };
                    root.Find("Achievement artwork").GetComponent<Image>().sprite = art;
                    binding.title.text = definition.Title;
                    binding.description.text = "Stage 1/" + RedesignAchievements.StageCount(definition.Metric) + " · " + definition.Description;
                    binding.progress.text = "0 / " + definition.Target;
                    binding.reward.text = "+" + definition.Reward;
                    rows.Add(binding);
                    newTouchGraphics.Add(claim.targetGraphic);
                }
                owner.achievementRows = rows.ToArray();
                layout.touchGraphics = layout.touchGraphics.Concat(newTouchGraphics).ToArray();
                owner.achievementClaimedCount.text = "0 / " + RedesignAchievements.All.Count;
                EditorSceneManager.MarkSceneDirty(main);
                if (!EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Could not save achievement tracks.");
                return "Added " + missing.Length + " achievement tracks.";
            }
            finally
            {
                if (opened && !main.isDirty) EditorSceneManager.CloseScene(main, true);
            }
        }

        static Sprite NewTrackArtwork(ClassicUI owner, AchievementMetric metric)
        {
            switch (metric)
            {
                case AchievementMetric.FestivalRush: return owner.skillArt[0];
                case AchievementMetric.HelpingHands: return owner.skillArt[1];
                case AchievementMetric.BulkOrder: return owner.skillArt[2];
                case AchievementMetric.TalentCollection: return AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/shared-card-back.png");
                case AchievementMetric.RushHour: return AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Revision20261025/skill-power.png");
                case AchievementMetric.DailyLogin: return AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Daily Login/calendar-button.png");
                case AchievementMetric.RewardedAds: return AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/rewarded-ad-video.png");
                default: return null;
            }
        }

        [MenuItem("Rocket Raja/Classic/Apply achievement ledger layout")]
        public static void RefineAchievementRewardLedger()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required");
            var main = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !main.isLoaded;
            if (opened) main = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ui = main.GetRootGameObjects().Single(g => g.name == RootName).GetComponent<ClassicUI>();
            if (main.isDirty) throw new InvalidOperationException("Save existing Main edits before authoring the ledger");
            var previous = ui.dialogs.Single(v => v.route == "Achievements");
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Apply achievement ledger layout");
            var view = previous.window.Find("Header/Ledger trophy") || previous.scroll.content.Find("Ledger trophy")
                ? previous
                : CreateAchievementLedger(previous);
            StyleAchievementLedger(ui, view);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(main);
            if (!EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Could not save the achievement ledger");
            if (opened) EditorSceneManager.CloseScene(main, true);
        }

        static ClassicView CreateAchievementLedger(ClassicView previous)
        {
            var sprites = ImportLedgerAtlas();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            serif = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            heading = serif; blue = ui.blueButton; ivory = ui.ivoryButton;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            row = AssetDatabase.LoadAssetAtPath<Sprite>(SyncArt + "skills-list-row.png");
            texts.Clear(); views.Clear();
            previous.root.SetActive(false); previous.root.name = "Achievements__Legacy_20261021";
            var view = Dialog(previous.root.transform.parent, "Achievements", "Achievements", out var content, footerButtons: 0);
            StatisticsSkin(view.window.GetComponent<UnityEngine.UI.Image>(), AssetDatabase.LoadAssetAtPath<Sprite>(SyncArt + "skills-list-panel.png"));
            var oldFrame = previous.window.Find("Painted gold and cobalt frame");
            if (oldFrame) { var frame = UnityEngine.Object.Instantiate(oldFrame.gameObject, view.window, false); frame.name = oldFrame.name; frame.transform.SetAsFirstSibling(); }
            var title = view.window.Find("Header/Title").GetComponent<TMP_Text>();
            LedgerText(title, 23, 18, TextAlignmentOptions.Center); title.font = serif;
            view.root.transform.Find("Outside dismissal").GetComponent<UnityEngine.UI.Button>().interactable = true;
            var hero = New("Ledger trophy", content);
            Picture("", Fill("Trophy artwork", hero), sprites["trophy"]);
            hero.name = "Ledger trophy";
            var summary = Row("Ledger summary", content, 45); StatisticsSkin(summary.GetComponent<UnityEngine.UI.Image>(), row);
            for (int i = 1; i < 3; i++) Face(Region("Gold separator " + i, summary, i / 3f, .20f, i / 3f + .002f, .80f), new Color32(193, 148, 61, 255));
            ui.achievementClaimedCount = LedgerSummary(summary, 0, "Claimed", "0 / " + RedesignAchievements.All.Count, "claimed");
            ui.achievementReadyCount = LedgerSummary(summary, 1, "Ready", "0", "rewards ready");
            ui.achievementWallet = LedgerSummary(summary, 2, "Wallet", "0", "Kaju Katli");
            ui.achievementSummary = ui.achievementClaimedCount;

            var rows = new List<ClassicAchievementRow>();
            foreach (var definition in RedesignAchievements.All.GroupBy(a => a.Metric).Select(stages => stages.First()))
            {
                var card = Row(definition.Id, content, 144); StatisticsSkin(card.GetComponent<UnityEngine.UI.Image>(), row);
                Picture("", Region("Achievement artwork", card, .012f, .08f, .208f, .93f),
                    NewTrackArtwork(ui, definition.Metric) ?? sprites[LedgerIcon(definition)]);
                var name = Label("", Region("Title", card, .225f, .69f, .77f, .98f), definition.Title, 12, true);
                LedgerText(name, 12, 10, TextAlignmentOptions.MidlineLeft);
                var description = Label("", Region("Description", card, .225f, .33f, .626f, .71f), definition.Description, 11.5f, false, Muted);
                LedgerText(description, 11.5f, 10, TextAlignmentOptions.TopLeft);
                var track = Region("Progress track", card, .225f, .255f, .618f, .325f);
                Face(track, new Color32(218, 196, 145, 255), rounded);
                var fill = Face(Fill("Fill", track, .5f), new Color32(207, 156, 43, 255), rounded);
                ConfigureProgressFill(fill); fill.fillAmount = 0;
                var progress = Label("", Region("Progress", card, .225f, .045f, .62f, .24f), definition.Progress(RedesignState.Fresh()), 10, true);
                LedgerText(progress, 10, 9, TextAlignmentOptions.MidlineLeft);
                Picture("", Region("Kaju Katli artwork", card, .642f, .40f, .773f, .76f), sprites["kaju"]);
                var reward = Label("", Region("Reward", card, .628f, .045f, .782f, .43f), "+" + definition.Reward, 9.5f, true, Ink, TextAlignmentOptions.Center);
                LedgerText(reward, 9.5f, 8.5f, TextAlignmentOptions.Center);
                var claimRect = Region("Claim reward", card, .787f, 0, .976f, 0);
                claimRect.offsetMin = new Vector2(0, 8); claimRect.offsetMax = new Vector2(0, 56);
                var claim = Button(claimRect, "ClaimAchievement", definition.Id, "", "In progress", ivory, 13);
                var colors = claim.colors; colors.disabledColor = Color.white; claim.colors = colors;
                claim.interactable = false; var action = claim.GetComponentInChildren<TMP_Text>(true);
                action.rectTransform.offsetMin = new Vector2(3, 2); action.rectTransform.offsetMax = new Vector2(-3, -2);
                LedgerText(action, 13, 9, TextAlignmentOptions.Center);
                rows.Add(new ClassicAchievementRow { id = definition.Id, title = name, description = description,
                    progress = progress, reward = reward, action = action, claim = claim, fill = fill });
            }
            var note = Bottom("Permanent rewards note", view.window, 20, 63);
            Label("", Fill("Copy", note, 3), "Progress stays after prestige.", 10, false, Ink, TextAlignmentOptions.Center);
            ui.achievementRows = rows.ToArray();
            ui.dialogs = ui.dialogs.Select(v => v == previous ? view : v).ToArray();
            view.root.SetActive(false);
            return view;
        }

        static void StyleAchievementLedger(ClassicUI owner, ClassicView view)
        {
            var header = (RectTransform)view.window.Find("Header");
            var content = view.scroll.content;
            var trophy = (RectTransform)(header.Find("Ledger trophy") ?? content.Find("Ledger trophy"));
            trophy.SetParent(header, false);
            var summary = (RectTransform)(view.window.Find("Ledger summary") ?? content.Find("Ledger summary"));
            summary.SetParent(view.window, false);
            ClassicPopupClearanceAuthoring.ApplyView(view);
            ConfigureAchievementClose(view);

            var title = header.Find("Title").GetComponent<TMP_Text>();
            title.text = "Achievements";
            title.color = Ink;
            LedgerText(title, 23, 17, TextAlignmentOptions.Center);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            header.Find("Rule").gameObject.SetActive(false);

            StatisticsSkin(summary.GetComponent<Image>(), owner.blueButton);
            foreach (string name in new[] { "Claimed", "Ready", "Wallet" })
            {
                var cell = summary.Find(name);
                var value = cell.Find("Value").GetComponent<TMP_Text>();
                var caption = cell.Find("Caption").GetComponent<TMP_Text>();
                Put(value.rectTransform, .06f, .39f, .94f, .94f);
                Put(caption.rectTransform, .06f, .12f, .94f, .43f);
                LedgerText(value, 16, 10, TextAlignmentOptions.Center);
                LedgerText(caption, 9.5f, 8, TextAlignmentOptions.Center);
                value.textWrappingMode = caption.textWrappingMode = TextWrappingModes.NoWrap;
                value.color = new Color32(255, 216, 124, 255);
                caption.color = Cream;
            }
            summary.Find("Claimed/Caption").GetComponent<TMP_Text>().text = "Claimed";
            summary.Find("Ready/Caption").GetComponent<TMP_Text>().text = "Rewards ready";

            if (view.scroll.verticalScrollbar)
            {
                var scrollbar = view.scroll.verticalScrollbar.gameObject;
                view.scroll.verticalScrollbar = null;
                Undo.DestroyObjectImmediate(scrollbar);
            }
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(2, 2, 2, 3);
            flow.spacing = 6;
            owner.achievementRowOffset = 0;

            var rowSkin = Sprite("Ivory Row Frame");
            var token = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/ClassicUI/Revision20261025/kaju-katli.png");
            foreach (var binding in owner.achievementRows)
                StyleAchievementRow(binding, rowSkin, owner.blueButton, token);

            var note = (RectTransform)view.window.Find("Permanent rewards note");
            Put(note, 0, 0, 1, 0);
            note.offsetMin = new Vector2(13, 9);
            note.offsetMax = new Vector2(-13, 32);
            var copy = note.Find("Copy").GetComponent<TMP_Text>();
            LedgerText(copy, 10, 9, TextAlignmentOptions.Center);
            copy.color = Muted;
            if (view.window.Find("Back to your stall") is RectTransform back)
            {
                var layout = owner.GetComponent<ClassicLayout>();
                var graphic = back.GetComponent<Graphic>();
                layout.touchGraphics = layout.touchGraphics.Where(g => g != graphic).ToArray();
                Undo.DestroyObjectImmediate(back.gameObject);
            }
        }

        static void StyleAchievementRow(ClassicAchievementRow binding, Sprite rowSkin, Sprite buttonSkin, Sprite token)
        {
            var card = (RectTransform)binding.claim.transform.parent;
            var size = card.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 98;
            StatisticsSkin(card.GetComponent<Image>(), rowSkin);

            Put((RectTransform)card.Find("Achievement artwork"), .026f, .17f, .175f, .84f);
            Put(binding.title.rectTransform, .206f, .73f, .735f, .94f);
            LedgerText(binding.title, 13, 10.5f, TextAlignmentOptions.MidlineLeft);
            binding.title.textWrappingMode = TextWrappingModes.NoWrap;
            Put(binding.description.rectTransform, .206f, .34f, .735f, .72f);
            LedgerText(binding.description, 10.5f, 9, TextAlignmentOptions.TopLeft);
            binding.description.color = Muted;

            var track = (RectTransform)binding.fill.transform.parent;
            Put(track, .206f, .225f, .725f, .295f);
            track.GetComponent<Image>().color = new Color32(230, 214, 178, 255);
            Put(binding.progress.rectTransform, .206f, .05f, .735f, .217f);
            LedgerText(binding.progress, 10, 8.5f, TextAlignmentOptions.MidlineLeft);
            binding.progress.textWrappingMode = TextWrappingModes.NoWrap;

            binding.rewardIcon = card.Find("Kaju Katli artwork").GetComponent<Image>();
            if (token) binding.rewardIcon.sprite = token;
            Put(binding.rewardIcon.rectTransform, .782f, .705f, .845f, .935f);
            Put(binding.reward.rectTransform, .852f, .705f, .966f, .935f);
            LedgerText(binding.reward, 11, 8.5f, TextAlignmentOptions.MidlineLeft);
            binding.reward.textWrappingMode = TextWrappingModes.NoWrap;
            if (binding.readyBadge)
            {
                Undo.DestroyObjectImmediate(binding.readyBadge);
                binding.readyBadge = null;
            }

            var action = (RectTransform)binding.claim.transform;
            Put(action, .752f, 0, .971f, 0);
            action.offsetMin = new Vector2(0, 14);
            action.offsetMax = new Vector2(0, 62);
            var face = (Image)binding.claim.targetGraphic;
            StatisticsSkin(face, buttonSkin);
            face.enabled = false;
            binding.claim.interactable = false;
            binding.action.text = "In progress";
            binding.action.color = Muted;
            LedgerText(binding.action, 11, 9, TextAlignmentOptions.Center);
            binding.action.textWrappingMode = TextWrappingModes.NoWrap;
            binding.action.rectTransform.offsetMin = new Vector2(3, 2);
            binding.action.rectTransform.offsetMax = new Vector2(-3, -2);
        }

        static TMP_Text LedgerSummary(RectTransform parent, int column, string name, string value, string caption)
        {
            var cell = Region(name, parent, column / 3f, 0, (column + 1) / 3f, 1);
            var count = Label("", Region("Value", cell, .02f, .38f, .98f, .94f), value, 16, true, Ink, TextAlignmentOptions.Center);
            LedgerText(count, 16, 11, TextAlignmentOptions.Center);
            var label = Label("", Region("Caption", cell, .02f, .04f, .98f, .43f), caption, 9, true, Ink, TextAlignmentOptions.Center);
            LedgerText(label, 9, 8.5f, TextAlignmentOptions.Center); return count;
        }
        static void LedgerText(TMP_Text text, float size, float minimum, TextAlignmentOptions alignment)
        {
            text.fontSize = text.fontSizeMax = size; text.fontSizeMin = minimum; text.enableAutoSizing = true;
            text.alignment = alignment; text.margin = Vector4.zero; text.overflowMode = TextOverflowModes.Ellipsis;
        }
        static string LedgerIcon(AchievementDefinition a) => a.Metric == AchievementMetric.Taps ? "taps" : a.Metric == AchievementMetric.Earnings ? "earnings"
            : a.Metric == AchievementMetric.Upgrades ? "upgrades" : a.Metric == AchievementMetric.Prestiges ? "prestige"
            : a.Target == 1 ? "stall" : a.Target == 4 ? "four-products" : "eight-products";
        static Dictionary<string, Sprite> ImportLedgerAtlas()
        {
            AssetDatabase.ImportAsset(LedgerAtlas, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(LedgerAtlas);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048;
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
#pragma warning disable 0618
            importer.spritesheet = LedgerNames.Select((name, i) => new SpriteMetaData { name = name, alignment = 9, pivot = new Vector2(.5f, .5f),
                rect = new Rect(LedgerRects[i].x, sourceHeight - LedgerRects[i].y - LedgerRects[i].height, LedgerRects[i].width, LedgerRects[i].height) }).ToArray();
#pragma warning restore 0618
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(LedgerAtlas).OfType<Sprite>().ToDictionary(s => s.name, StringComparer.Ordinal);
        }
    }
}
