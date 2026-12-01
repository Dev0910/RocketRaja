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
        const string CourierArtPath = Local + "Rocket Courier/";

        [MenuItem("Rocket Raja/Classic/Author Rocket Courier")]
        public static void AuthorRocketCourier()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play before authoring Rocket Courier.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded && Application.isBatchMode) scene = EditorSceneManager.OpenScene(ScenePath);
            if (!scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode before authoring Rocket Courier.");

            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            int routeCount = ui.dialogs.Count(view => view.route == ClassicRocketCourier.Route);
            if (routeCount > 1 || (routeCount == 1) != (ui.rocketCourier != null))
                throw new InvalidOperationException("Main has an incomplete Rocket Courier hierarchy.");
            var existing = ui.dialogs.SingleOrDefault(view => view.route == ClassicRocketCourier.Route);
            if (existing != null && existing.window.Find("Header/Midnight sky")) return;

            var layout = ui.GetComponent<ClassicLayout>();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Heading SDF.asset");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var boy = CourierSprite("boy-and-rocket");
            var token = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Revision20261025/kaju-katli.png");
            var cash = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Daily Login/cash-note.png");
            if (!layout || !layout.world || !body || !bold || !heading || !token || !cash)
                throw new InvalidOperationException("Rocket Courier needs the Classic layout, fonts and reward artwork.");

            Undo.RegisterCompleteObjectUndo(ui, "Author Rocket Courier");
            Undo.RegisterCompleteObjectUndo(layout, "Author Rocket Courier");
            var courier = ui.rocketCourier;
            var view = existing;
            if (!courier)
            {
                courier = Undo.AddComponent<ClassicRocketCourier>(ui.gameObject);
                courier.ui = ui;
                ui.rocketCourier = courier;
                var invite = AuthorCourierFlight(courier, layout.world, boy);
                layout.touchGraphics = layout.touchGraphics.Append(invite.targetGraphic).ToArray();
                view = Dialog(ui.dialogs.First().root.transform.parent, ClassicRocketCourier.Route,
                    "Rocket Courier", out _, footerButtons: 0);
                views.Remove(view);
                ui.dialogs = ui.dialogs.Append(view).ToArray();
            }
            Undo.RegisterCompleteObjectUndo(courier, "Author Rocket Courier");
            courier.cashArt = cash;
            courier.kajuArt = token;
            AuthorCourierDialog(view, courier, boy);
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Distinct().ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(layout);
            EditorUtility.SetDirty(courier);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Rocket Courier in Main.");
            Debug.Log("Saved the Midnight Delivery popup in Main.");
        }

        static Sprite CourierSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(CourierArtPath + name + ".png")
            ?? throw new InvalidOperationException("Missing Rocket Courier artwork: " + name);

        static Button AuthorCourierFlight(ClassicRocketCourier courier, RectTransform world, Sprite boy)
        {
            var sky = Fill("Rocket Courier flight", world);
            sky.gameObject.AddComponent<RectMask2D>();
            courier.sky = sky;
            courier.sparks = new Image[ClassicRocketCourier.SparkCount];
            for (int i = 0; i < courier.sparks.Length; i++)
            {
                var spark = New("Exhaust spark " + (i + 1), sky);
                spark.anchorMin = spark.anchorMax = Vector2.up;
                var image = Face(spark, Color.white, rounded);
                image.pixelsPerUnitMultiplier = 5;
                image.enabled = false;
                courier.sparks[i] = image;
            }

            var invite = New("Rocket Courier parcel", sky);
            invite.anchorMin = invite.anchorMax = Vector2.up;
            invite.pivot = new Vector2(.5f, .5f);
            invite.sizeDelta = new Vector2(118, 91);
            var button = Button(invite, "CourierReview", "", "", "");
            var target = (Image)button.targetGraphic;
            target.sprite = null;
            target.type = Image.Type.Simple;
            target.color = Color.clear;
            button.transition = Selectable.Transition.None;
            courier.invitation = invite;

            courier.portrait = New("Rider and rocket", invite);
            courier.portrait.sizeDelta = new Vector2(118, 71);
            courier.portrait.anchoredPosition = Vector2.up * 4;
            Picture("", courier.portrait, boy);

            var chip = Fixed("Parcel label", invite, 49, 69, 62, 22);
            Face(chip, PatronGold, rounded);
            Face(Fill("Cobalt inset", chip, 1.5f), new Color32(32, 62, 105, 255), rounded);
            PatronLabel(Fill("Caption", chip, 2), "Parcel", 13, 11, Cream, TextAlignmentOptions.Center);
            invite.GetComponent<ClassicControl>().motionTarget = chip;
            sky.gameObject.SetActive(false);
            return button;
        }

        static void AuthorCourierDialog(ClassicView view, ClassicRocketCourier courier, Sprite boy)
        {
            var shell = CourierSprite("midnight-shell");
            var skyArt = CourierSprite("midnight-sky");
            var closeArt = CourierSprite("midnight-close");
            var claimArt = CourierSprite("midnight-claim");
            var video = CourierSprite("midnight-video");
            var header = (RectTransform)view.window.Find("Header");
            var content = view.scroll.content;
            foreach (var previous in new[] { view.window.Find("Parchment inset"), header.Find("Rider and rocket"),
                content.Find("Delivery hero"), content.Find("Reward choices"), content.Find("Parcel reward"),
                content.Find("Claim status"), view.window.Find("Offer actions"), view.window.Find("Claim parcel") })
                if (previous) Undo.DestroyObjectImmediate(previous.gameObject);
            if (header.TryGetComponent<Image>(out var oldHeaderFace)) Undo.DestroyObjectImmediate(oldHeaderFace);

            view.preferredHeight = 356;
            view.window.anchorMin = new Vector2(0, .5f);
            view.window.anchorMax = new Vector2(1, .5f);
            view.window.sizeDelta = new Vector2(0, view.preferredHeight);
            view.window.anchoredPosition = Vector2.zero;
            view.root.GetComponent<Image>().color = new Color32(17, 24, 43, 161);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(18, 12);
            area.offsetMax = new Vector2(-18, -12);
            var frame = view.window.GetComponent<Image>();
            frame.sprite = shell;
            frame.type = Image.Type.Sliced;
            frame.color = Color.white;
            frame.pixelsPerUnitMultiplier = 1;

            header.sizeDelta = new Vector2(0, 185);
            header.anchoredPosition = Vector2.zero;
            header.Find("Rule").gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            Put(title.rectTransform, .16f, .72f, .84f, .96f);
            title.color = Cream;
            title.enableAutoSizing = true;
            title.fontSizeMin = 19;
            title.fontSizeMax = 27;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.alignment = TextAlignmentOptions.Center;
            var skyRect = Top("Midnight sky", header, 129, 57);
            skyRect.offsetMin = new Vector2(20, skyRect.offsetMin.y);
            skyRect.offsetMax = new Vector2(-20, skyRect.offsetMax.y);
            Picture("", skyRect, skyArt);
            Picture("", Region("Rider and rocket", header, .18f, .005f, .82f, .67f), boy);
            var rule = Bottom("Gold divider", header, 1);
            rule.offsetMin = new Vector2(24, rule.offsetMin.y);
            rule.offsetMax = new Vector2(-24, rule.offsetMax.y);
            Face(rule, new Color32(237, 191, 122, 132));
            AuthorCourierClose(header, closeArt);

            var bodyRect = (RectTransform)view.scroll.transform;
            bodyRect.offsetMin = new Vector2(15, 65);
            bodyRect.offsetMax = new Vector2(-15, -187);
            var scrollBar = view.scroll.verticalScrollbar;
            view.scroll.verticalScrollbar = null;
            if (scrollBar) Undo.DestroyObjectImmediate(scrollBar.gameObject);
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset();
            flow.spacing = 2;

            var reward = New("Parcel reward", content);
            Height(reward, 78);
            var identity = Top("Reward identity", reward, 54, 3);
            var row = identity.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.spacing = 10;
            var rewardArt = New("Reward artwork", identity);
            rewardArt.sizeDelta = new Vector2(34, 34);
            var iconLayout = rewardArt.gameObject.AddComponent<LayoutElement>();
            iconLayout.minWidth = iconLayout.preferredWidth = rewardArt.sizeDelta.x;
            courier.rewardIcon = Picture("", rewardArt, courier.cashArt);
            var amount = New("Reward amount", identity);
            amount.sizeDelta = new Vector2(0, identity.sizeDelta.y);
            courier.rewardAmount = PatronLabel(amount, "₹0", 43, 23, Cream, TextAlignmentOptions.Center, heading);
            courier.rewardCaption = PatronLabel(Bottom("Reward caption", reward, 24),
                "Cash · 30 min of normal sales", 14, 11, Cream, TextAlignmentOptions.Center);

            var status = New("Claim status", content);
            Height(status, 22);
            courier.status = Label("", status, "", 12, true, new Color32(255, 211, 144, 255), TextAlignmentOptions.Center);
            courier.status.enableAutoSizing = true;
            courier.status.fontSizeMin = 10;
            courier.status.fontSizeMax = 12;
            status.gameObject.SetActive(false);

            var claim = Bottom("Claim parcel", view.window, 48, 13);
            claim.offsetMin = new Vector2(15, claim.offsetMin.y);
            claim.offsetMax = new Vector2(-15, claim.offsetMax.y);
            courier.claim = Button(claim, "CourierClaim", "", "", "Watch ad to claim", claimArt, 16);
            ((Image)courier.claim.targetGraphic).pixelsPerUnitMultiplier = 1;
            courier.claimLabel = claim.Find("Label").GetComponent<TMP_Text>();
            courier.claimLabel.color = new Color32(24, 40, 61, 255);
            var icon = Picture("", New("Play icon", claim), video);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, .5f);
            icon.rectTransform.sizeDelta = new Vector2(25, 19);
            icon.rectTransform.anchoredPosition = new Vector2(-81, 0);
            courier.adIcon = icon.gameObject;
            view.root.SetActive(false);
        }

        static void AuthorCourierClose(RectTransform header, Sprite closeArt)
        {
            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-3, -2);
            close.sizeDelta = new Vector2(48, 48);
            for (int i = close.childCount - 1; i >= 0; i--)
            {
                var child = close.GetChild(i);
                if (child.name == "Label") child.gameObject.SetActive(false);
                else Undo.DestroyObjectImmediate(child.gameObject);
            }
            var button = close.GetComponent<Button>();
            var closeFace = close.GetComponent<Image>();
            closeFace.sprite = null;
            closeFace.type = Image.Type.Simple;
            closeFace.color = Color.clear;
            button.targetGraphic = Picture("", Fill("Close artwork", close, 8), closeArt);
        }
    }
}
