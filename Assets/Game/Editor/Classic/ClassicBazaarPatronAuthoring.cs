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
        static readonly Color32 PatronTeal = new Color32(27, 81, 83, 255);
        static readonly Color32 PatronPaper = new Color32(255, 242, 215, 255);
        static readonly Color32 PatronGold = new Color32(194, 147, 76, 255);
        static readonly Color32 PatronChip = new Color32(245, 212, 139, 255);

        [MenuItem("Rocket Raja/Classic/Author Bazaar Patron")]
        public static string AuthorBazaarPatron()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode before authoring the Bazaar Patron.");

            ui = scene.GetRootGameObjects().Single(g => g.name == RootName).GetComponent<ClassicUI>();
            var layout = ui.GetComponent<ClassicLayout>();
            var video = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/rewarded-ad-video.png");
            if (!video) throw new InvalidOperationException("The shared rewarded-ad video sprite is missing.");
            if (ui.bazaarPatron && ui.dialogs.Count(view => view.route == ClassicBazaarPatron.Route) == 1)
            {
                var icon = ui.bazaarPatron.watch.transform.Find("Play icon")?.GetComponent<Image>();
                if (!icon) throw new InvalidOperationException("The Bazaar Patron video icon image is missing.");
                if (icon.sprite != video)
                {
                    Undo.RecordObjects(new UnityEngine.Object[] { icon, icon.rectTransform }, "Update Bazaar Patron video icon");
                    ApplyPatronVideoIcon(icon, video);
                    SaveBazaarPatron(scene);
                }
                return "Bazaar Patron uses the shared video ad icon.";
            }
            if (ui.bazaarPatron || ui.dialogs.Any(view => view.route == ClassicBazaarPatron.Route))
                throw new InvalidOperationException("Main contains an incomplete Bazaar Patron hierarchy.");
            if (!layout || !layout.world || !layout.income || !layout.income.Find("Earning now"))
                throw new InvalidOperationException("The Classic Home and earnings owners are missing.");

            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Heading SDF.asset");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var merchant = PatronSprite();
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/ring.png");
            if (!body || !bold || !heading || !merchant || !ring)
                throw new InvalidOperationException("The Bazaar Patron artwork or Classic font assets are missing.");

            Undo.RegisterCompleteObjectUndo(ui, "Author Bazaar Patron");
            Undo.RegisterCompleteObjectUndo(layout, "Author Bazaar Patron");
            var presenter = Undo.AddComponent<ClassicBazaarPatron>(ui.gameObject);
            presenter.ui = ui;
            presenter.world = layout.world;
            ui.bazaarPatron = presenter;
            var invite = BuildPatronInvitation(presenter, merchant);
            var view = BuildPatronOffer(presenter, merchant, video, ring);
            ui.dialogs = ui.dialogs.Concat(new[] { view }).ToArray();
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Append(invite.targetGraphic).Distinct().ToArray();
            BuildPatronCountdown(presenter, layout.income);
            BuildPatronPrestigeLabel(presenter);

            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(layout);
            EditorUtility.SetDirty(presenter);
            SaveBazaarPatron(scene);
            return "Saved the Bazaar Patron visit, offer, countdown and motion curves in Main.";
        }

        static void SaveBazaarPatron(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main.");
        }

        static Button BuildPatronInvitation(ClassicBazaarPatron presenter, Sprite merchant)
        {
            var invite = New("Bazaar Patron invitation", presenter.world);
            invite.anchorMin = invite.anchorMax = invite.pivot = Vector2.zero;
            invite.anchoredPosition = new Vector2(4, 1);
            invite.sizeDelta = new Vector2(76, 80);
            var button = Button(invite, "PatronReview", "", "", "");
            var target = (Image)button.targetGraphic;
            target.sprite = null;
            target.type = Image.Type.Simple;
            target.color = Color.clear;
            button.transition = Selectable.Transition.None;
            presenter.invitation = invite;

            var portrait = New("Approaching merchant", invite);
            portrait.anchorMin = portrait.anchorMax = Vector2.zero;
            portrait.pivot = new Vector2(.42f, .04f);
            portrait.sizeDelta = new Vector2(69, 65);
            portrait.anchoredPosition = new Vector2(30.98f, 17.6f);
            Picture("", portrait, merchant);
            presenter.portrait = portrait;

            var chip = Bottom("Offer chip", invite, 25);
            chip.offsetMin = new Vector2(3, 0);
            chip.offsetMax = new Vector2(-3, 25);
            Face(chip, new Color32(99, 65, 32, 255), rounded);
            Face(Fill("Painted gold face", chip, 1.5f), PatronChip, rounded);
            PatronLabel(Fill("Offer duration", chip, 2), "2× · 2h", 14, 12, Ink, TextAlignmentOptions.Center);
            presenter.chip = chip;
            var group = chip.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            presenter.chipGroup = group;
            invite.GetComponent<ClassicControl>().motionTarget = chip;
            invite.gameObject.SetActive(false);

            presenter.approach = PatronCurve((0, -86), (.28f, -49), (.43f, -37), (.68f, -8), (.84f, 1), (1, 0));
            presenter.strideHeight = PatronCurve((0, -3), (.23f, 4), (.43f, -1), (.65f, 3), (.84f, -1), (1, 0));
            presenter.strideAngle = PatronCurve((0, 7), (.23f, 5), (.43f, -.5f), (.65f, 4), (.84f, -2), (1, 0));
            presenter.strideScale = PatronCurve((0, .98f), (.23f, 1.035f), (.43f, .96f), (.65f, 1.025f), (.84f, .975f), (1, 1));
            presenter.idleAngle = PatronCurve((0, 0), (.18f, 1.2f), (.36f, 0), (.48f, -2.8f), (.56f, -1.5f), (.71f, 0), (.86f, 1.2f), (1, 0));
            presenter.idleScale = PatronCurve((0, 1), (.18f, 1.027f), (.36f, 1), (.48f, .985f), (.56f, .995f), (.71f, 1), (.86f, 1.027f), (1, 1));
            return button;
        }

        static ClassicView BuildPatronOffer(ClassicBazaarPatron presenter, Sprite merchant, Sprite video, Sprite ring)
        {
            var host = ui.dialogs.First().root.transform.parent;
            var view = Dialog(host, ClassicBazaarPatron.Route, "Bazaar Patron", out var content, footerButtons: 0);
            views.Remove(view);
            view.preferredHeight = 394;
            view.root.GetComponent<Image>().color = new Color32(23, 23, 37, 150);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(18, 12);
            area.offsetMax = new Vector2(-18, -12);
            var frame = view.window.GetComponent<Image>();
            frame.color = PatronGold;
            frame.pixelsPerUnitMultiplier = .42f;
            var paper = Face(Fill("Parchment inset", view.window, 2), PatronPaper, rounded);
            paper.pixelsPerUnitMultiplier = .47f;
            paper.transform.SetAsFirstSibling();
            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(-4, 54);
            header.anchoredPosition = new Vector2(0, -2);
            Face(header, PatronTeal, rounded).pixelsPerUnitMultiplier = .45f;
            header.Find("Rule").gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            title.text = "Bazaar Patron";
            title.color = Cream;
            title.fontSize = 22;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-2, -3);
            close.sizeDelta = new Vector2(48, 48);
            var closeFace = (Image)close.GetComponent<Button>().targetGraphic;
            closeFace.sprite = null;
            closeFace.type = Image.Type.Simple;
            closeFace.color = Color.clear;
            var ringArt = Picture("", Fill("Close ring", close, 9), ring);
            ringArt.color = PatronChip;
            ringArt.transform.SetAsFirstSibling();
            close.Find("Label").gameObject.SetActive(false);
            foreach (float angle in new[] { -45f, 45f })
            {
                var stroke = New("Close stroke", close);
                stroke.anchorMin = stroke.anchorMax = new Vector2(.5f, .5f);
                stroke.sizeDelta = new Vector2(12, 1.75f);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                Face(stroke, Cream);
            }

            var scrollRect = (RectTransform)view.scroll.transform;
            scrollRect.offsetMin = new Vector2(15, 73);
            scrollRect.offsetMax = new Vector2(-15, -61);
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(0, 0, 0, 2);
            flow.spacing = 0;
            var hero = New("Reward hero", content);
            Height(hero, 100);
            PatronLabel(Region("Reward title", hero, 0, .59f, .72f, .98f), "2× all rewards", 26, 21,
                Ink, TextAlignmentOptions.MidlineLeft, heading);
            PatronLabel(Region("Duration", hero, 0, .37f, .72f, .64f), "For 2 hours", 16, 14, Ink);
            PatronLabel(Region("Ad disclosure", hero, 0, .10f, .72f, .43f), "Complete one ad to start.", 12.5f, 11, Ink);
            Picture("", Region("Patron portrait", hero, .735f, 0, .997f, .99f), merchant);
            PatronRewardRow(content, "Cash earnings", "Sales, taps, skill payouts and offline earnings");
            PatronRewardRow(content, "Achievement rewards", "Kaju Katli");
            PatronRewardRow(content, "Prestige rewards", "Fame, free Talent draws and Kaju Katli gifts");
            var status = New("Ad status", content);
            Height(status, 33);
            presenter.status = PatronLabel(status, "", 12, 11, new Color32(113, 61, 36, 255));
            status.gameObject.SetActive(false);

            var footer = Bottom("Offer actions", view.window, 50, 13);
            footer.offsetMin = new Vector2(15, footer.offsetMin.y);
            footer.offsetMax = new Vector2(-15, footer.offsetMax.y);
            var secondary = Region("Not now", footer, 0, 0, .466f, 1);
            PatronButtonFace(Button(secondary, "Close", "", "", "Not now", rounded, 16),
                new Color32(246, 221, 169, 255));
            secondary.Find("Label").GetComponent<TMP_Text>().color = Ink;
            var primary = Region("Watch ad", footer, .5f, 0, 1, 1);
            presenter.watch = Button(primary, "PatronWatch", "", "", "Watch ad", rounded, 16);
            PatronButtonFace(presenter.watch, PatronTeal);
            presenter.watchLabel = primary.Find("Label").GetComponent<TMP_Text>();
            presenter.watchLabel.rectTransform.offsetMin = new Vector2(25, 6);
            ApplyPatronVideoIcon(Picture("", New("Play icon", primary), video), video);
            view.root.SetActive(false);
            return view;
        }

        static void ApplyPatronVideoIcon(Image icon, Sprite video)
        {
            Put(icon.rectTransform, .075f, .25f, .245f, .75f);
            icon.sprite = video;
            icon.color = Color.white;
        }

        static void PatronButtonFace(Button button, Color32 tint)
        {
            var frame = (Image)button.targetGraphic;
            frame.color = PatronGold;
            frame.pixelsPerUnitMultiplier = .63f;
            var inset = Face(Fill("Button inset", button.transform, 1.75f), tint, rounded);
            inset.pixelsPerUnitMultiplier = .72f;
            inset.transform.SetAsFirstSibling();
            button.targetGraphic = inset;
        }

        static void PatronRewardRow(Transform parent, string label, string copy)
        {
            var row = New(label, parent);
            Height(row, 46);
            Face(Top("Gold rule", row, 1), new Color32(185, 146, 91, 120));
            PatronLabel(Region("Heading", row, 0, .50f, 1, .97f), label, 14, 12, Ink);
            PatronLabel(Region("Reward detail", row, 0, .07f, 1, .56f), copy, 12, 10, Ink);
        }

        static void BuildPatronCountdown(ClassicBazaarPatron presenter, RectTransform income)
        {
            presenter.incomeHeading = income.Find("Earning now").gameObject;
            var chart = income.Find("Rising earnings chart");
            if (chart) presenter.incomeIcon = chart.gameObject;
            var badge = Region("Bazaar Patron countdown", income, .56f, .57f, .982f, .91f);
            Face(badge, new Color32(131, 151, 129, 255), rounded);
            Face(Fill("Sage face", badge, 1), new Color32(232, 236, 219, 255), rounded);
            presenter.countdownBadge = badge.gameObject;
            presenter.countdown = PatronLabel(Fill("Time remaining", badge, 2), "2× rewards · 2h 0m", 10, 8,
                new Color32(39, 76, 69, 255), TextAlignmentOptions.Center);
            badge.gameObject.SetActive(false);
        }

        static void BuildPatronPrestigeLabel(ClassicBazaarPatron presenter)
        {
            var content = ui.dialogs.Single(view => view.route == "Prestige").scroll.content;
            var summary = content.Find("Next run bonuses");
            var row = New("Bazaar Patron Fame award", content);
            if (summary) row.SetSiblingIndex(summary.GetSiblingIndex() + 1);
            Height(row, 26);
            Face(row, new Color32(232, 236, 219, 255), rounded);
            presenter.prestigeFame = PatronLabel(Fill("Award", row, 3), "+2 Fame  ·  2× rewards", 12, 10,
                new Color32(39, 76, 69, 255), TextAlignmentOptions.Center);
            row.gameObject.SetActive(false);
        }

        static TMP_Text PatronLabel(RectTransform rect, string text, float size, float min, Color tint,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, TMP_FontAsset font = null)
        {
            var label = Label("", rect, text, size, true, tint, alignment, font);
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = min;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        static AnimationCurve PatronCurve(params (float time, float value)[] points) =>
            new AnimationCurve(points.Select(point => new Keyframe(point.time, point.value, 0, 0)).ToArray());

        static Sprite PatronSprite()
        {
            const string path = Local + "Bazaar Patron/merchant.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Import the approved Bazaar Patron merchant art first.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
