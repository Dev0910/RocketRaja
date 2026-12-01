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
        static readonly Color32 PatronGold = new Color32(194, 147, 76, 255);
        static readonly Color32 PatronChip = new Color32(245, 212, 139, 255);
        static readonly Color32 SpotlightGold = new Color32(255, 224, 156, 255);

        [MenuItem("Rocket Raja/Classic/Author Bazaar Patron")]
        public static string AuthorBazaarPatron()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode before authoring the Bazaar Patron.");

            ui = scene.GetRootGameObjects().Single(g => g.name == RootName).GetComponent<ClassicUI>();
            var layout = ui.GetComponent<ClassicLayout>();
            int routeCount = ui.dialogs.Count(view => view.route == ClassicBazaarPatron.Route);
            if (routeCount > 1 || (routeCount == 1) != (ui.bazaarPatron != null))
                throw new InvalidOperationException("Main contains an incomplete Bazaar Patron hierarchy.");
            var view = ui.dialogs.SingleOrDefault(dialog => dialog.route == ClassicBazaarPatron.Route);
            if (view != null && view.window.Find("Header/Spotlight arch")) return "Main uses Festival Spotlight.";
            if (!layout || !layout.world || !layout.income || !layout.income.Find("Earning now"))
                throw new InvalidOperationException("The Classic Home and earnings owners are missing.");

            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Heading SDF.asset");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var merchant = PatronArt("merchant");
            if (!body || !bold || !heading)
                throw new InvalidOperationException("The Bazaar Patron artwork or Classic font assets are missing.");

            Undo.RegisterCompleteObjectUndo(ui, "Author Bazaar Patron");
            Undo.RegisterCompleteObjectUndo(layout, "Author Bazaar Patron");
            var presenter = ui.bazaarPatron;
            if (!presenter)
            {
                presenter = Undo.AddComponent<ClassicBazaarPatron>(ui.gameObject);
                presenter.ui = ui;
                presenter.world = layout.world;
                ui.bazaarPatron = presenter;
                var invite = BuildPatronInvitation(presenter, merchant);
                layout.touchGraphics = layout.touchGraphics.Append(invite.targetGraphic).ToArray();
                view = Dialog(ui.dialogs.First().root.transform.parent, ClassicBazaarPatron.Route,
                    "Bazaar Patron", out _, footerButtons: 0);
                views.Remove(view);
                ui.dialogs = ui.dialogs.Append(view).ToArray();
                BuildPatronCountdown(presenter, layout.income);
                BuildPatronPrestigeLabel(presenter);
            }
            Undo.RegisterCompleteObjectUndo(presenter, "Author Festival Spotlight");
            BuildPatronOffer(view, presenter, merchant);
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Distinct().ToArray();

            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(layout);
            EditorUtility.SetDirty(presenter);
            SaveBazaarPatron(scene);
            return "Saved Festival Spotlight in Main.";
        }

        static Sprite PatronArt(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Bazaar Patron/" + name + ".png")
            ?? throw new InvalidOperationException("Missing Bazaar Patron artwork: " + name);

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

        static void BuildPatronOffer(ClassicView view, ClassicBazaarPatron presenter, Sprite merchant)
        {
            var shell = PatronArt("spotlight-shell");
            var archArt = PatronArt("spotlight-arch");
            var closeArt = PatronArt("spotlight-close");
            var buttonArt = PatronArt("spotlight-claim");
            var video = PatronArt("spotlight-video");

            var content = view.scroll.content;
            for (int i = content.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(content.GetChild(i).gameObject);
            foreach (var previous in new[] { view.window.Find("Parchment inset"), view.window.Find("Offer actions") })
                if (previous) Undo.DestroyObjectImmediate(previous.gameObject);

            view.preferredHeight = ClassicBazaarPatron.OfferHeight;
            view.window.anchorMin = new Vector2(0, .5f);
            view.window.anchorMax = new Vector2(1, .5f);
            view.window.sizeDelta = new Vector2(0, view.preferredHeight);
            view.window.anchoredPosition = Vector2.zero;
            view.root.GetComponent<Image>().color = new Color32(21, 20, 38, 160);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(18, 12);
            area.offsetMax = new Vector2(-18, -12);
            var frame = view.window.GetComponent<Image>();
            frame.sprite = shell;
            frame.type = Image.Type.Sliced;
            frame.color = Color.white;
            frame.pixelsPerUnitMultiplier = 1;

            var header = (RectTransform)view.window.Find("Header");
            if (header.TryGetComponent<Image>(out var oldHeaderFace)) Undo.DestroyObjectImmediate(oldHeaderFace);
            header.sizeDelta = new Vector2(0, 297);
            header.anchoredPosition = Vector2.zero;
            header.Find("Rule").gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            Put(title.rectTransform, .16f, .845f, .84f, .977f);
            title.color = Cream;
            title.alignment = TextAlignmentOptions.Center;
            title.enableAutoSizing = true;
            title.fontSizeMin = 18;
            title.fontSizeMax = 24;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Picture("", Top("Spotlight arch", header, 121, 51), archArt);
            Picture("", Top("Patron portrait", header, 107, 56), merchant);
            PatronLabel(Top("Reward title", header, 51, 166), "2× rewards", 41, 26,
                SpotlightGold, TextAlignmentOptions.Center, heading);
            PatronLabel(Top("Duration", header, 23, 214), "For 2 hours", 17, 14, Cream, TextAlignmentOptions.Center);
            PatronLabel(Top("Reward summary", header, 21, 236), "Cash, achievements and prestige", 14, 11,
                new Color32(243, 218, 192, 255), TextAlignmentOptions.Center);

            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-3, -3);
            close.sizeDelta = new Vector2(48, 48);
            for (int i = close.childCount - 1; i >= 0; i--)
            {
                var child = close.GetChild(i);
                if (child.name == "Label") child.gameObject.SetActive(false);
                else Undo.DestroyObjectImmediate(child.gameObject);
            }
            var closeFace = close.GetComponent<Image>();
            closeFace.sprite = null;
            closeFace.type = Image.Type.Simple;
            closeFace.color = Color.clear;
            close.GetComponent<Button>().targetGraphic = Picture("", Fill("Close artwork", close, 8), closeArt);

            var toggle = Top("Reward details toggle", header, 48, 251);
            toggle.anchorMin = toggle.anchorMax = new Vector2(.5f, 1);
            toggle.sizeDelta = new Vector2(156, 48);
            var toggleButton = Button(toggle, "PatronDetails", "", "", "What doubles?", rounded, 14);
            toggleButton.targetGraphic.color = Color.clear;
            presenter.detailsLabel = toggle.Find("Label").GetComponent<TMP_Text>();
            presenter.detailsLabel.color = SpotlightGold;
            presenter.detailsLabel.rectTransform.anchoredPosition = new Vector2(-8, 0);
            var chevron = New("Details chevron", toggle);
            chevron.sizeDelta = new Vector2(10, 7);
            chevron.anchoredPosition = Vector2.right * 52;
            for (int side = -1; side <= 1; side += 2)
            {
                var stroke = New("Chevron stroke", chevron);
                stroke.sizeDelta = new Vector2(6, 1.5f);
                stroke.anchoredPosition = Vector2.right * (side * 2);
                stroke.localRotation = Quaternion.Euler(0, 0, side * 42);
                Face(stroke, SpotlightGold);
            }
            presenter.detailsChevron = chevron;

            var bodyRect = (RectTransform)view.scroll.transform;
            bodyRect.offsetMin = new Vector2(18, 83);
            bodyRect.offsetMax = new Vector2(-18, -297);
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(0, 10, 0, 2);
            flow.spacing = 0;
            if (view.scroll.verticalScrollbar)
                view.scroll.verticalScrollbar.targetGraphic.color = new Color32(235, 199, 131, 220);
            PatronRewardRow(content, "Cash earnings", "Sales, taps, skill payouts and offline cash");
            PatronRewardRow(content, "Achievements", "Kaju Katli");
            PatronRewardRow(content, "Prestige rewards", "Fame, free Talent draws, Kaju Katli gifts");
            view.scroll.gameObject.SetActive(false);

            var status = Bottom("Claim status", view.window, 21, 62);
            status.offsetMin = new Vector2(15, status.offsetMin.y);
            status.offsetMax = new Vector2(-15, status.offsetMax.y);
            presenter.status = PatronLabel(status, "", 12, 10, SpotlightGold, TextAlignmentOptions.Center);
            status.gameObject.SetActive(false);

            var primary = Bottom("Start the boost", view.window, 48, 13);
            primary.offsetMin = new Vector2(15, primary.offsetMin.y);
            primary.offsetMax = new Vector2(-15, primary.offsetMax.y);
            presenter.watch = Button(primary, "PatronWatch", "", "", "Watch ad to start", buttonArt, 16);
            ((Image)presenter.watch.targetGraphic).pixelsPerUnitMultiplier = 1;
            presenter.watchLabel = primary.Find("Label").GetComponent<TMP_Text>();
            presenter.watchLabel.color = new Color32(57, 38, 55, 255);
            var icon = Picture("", New("Play icon", primary), video);
            icon.rectTransform.sizeDelta = new Vector2(25, 19);
            icon.rectTransform.anchoredPosition = Vector2.left * 74;
            view.root.SetActive(false);
        }

        static void PatronRewardRow(Transform parent, string label, string copy)
        {
            var row = New(label, parent);
            Height(row, 40);
            Face(Top("Gold rule", row, 1), new Color32(214, 168, 112, 103));
            PatronLabel(Region("Heading", row, 0, .50f, 1, .97f), label, 14, 12, Cream);
            PatronLabel(Region("Reward detail", row, 0, .06f, 1, .55f), copy, 12, 10,
                new Color32(243, 218, 192, 255));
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
    }
}
