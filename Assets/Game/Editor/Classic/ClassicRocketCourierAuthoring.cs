using System;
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
            if (ui.rocketCourier && routeCount == 1)
            {
                var existing = ui.dialogs.Single(view => view.route == ClassicRocketCourier.Route);
                if (existing.window.Find("Header/Close/Close stroke")) return;
                RefineCourierOffer(existing);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Courier layout.");
                return;
            }
            if (ui.rocketCourier || routeCount != 0)
                throw new InvalidOperationException("Main has an incomplete Rocket Courier hierarchy.");

            var layout = ui.GetComponent<ClassicLayout>();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Heading SDF.asset");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var boy = ImportCourierArt();
            var video = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/rewarded-ad-video.png");
            var token = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Revision20261025/kaju-katli.png");
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/ring.png");
            if (!layout || !layout.world || !body || !bold || !heading || !boy || !video || !token || !ring)
                throw new InvalidOperationException("Rocket Courier needs the Classic layout, fonts and reward artwork.");

            Undo.RegisterCompleteObjectUndo(ui, "Author Rocket Courier");
            Undo.RegisterCompleteObjectUndo(layout, "Author Rocket Courier");
            var courier = Undo.AddComponent<ClassicRocketCourier>(ui.gameObject);
            courier.ui = ui;
            ui.rocketCourier = courier;
            var invite = AuthorCourierFlight(courier, layout.world, boy);
            var view = AuthorCourierDialog(courier, boy, token, video, ring);
            ui.dialogs = ui.dialogs.Append(view).ToArray();
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Append(invite.targetGraphic).Distinct().ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(layout);
            EditorUtility.SetDirty(courier);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Rocket Courier in Main.");
            Debug.Log("Saved Rocket Courier flight, spark pool and reward picker in Main.");
        }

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

        static ClassicView AuthorCourierDialog(ClassicRocketCourier courier, Sprite boy, Sprite token, Sprite video, Sprite ring)
        {
            var view = Dialog(ui.dialogs.First().root.transform.parent, ClassicRocketCourier.Route,
                "Rocket Courier", out var content, footerButtons: 0);
            views.Remove(view);
            view.root.GetComponent<Image>().color = new Color32(24, 23, 37, 170);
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
            header.anchoredPosition = Vector2.down * 2;
            Face(header, PatronTeal, rounded).pixelsPerUnitMultiplier = .45f;
            header.Find("Rule").gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            Put(title.rectTransform, .14f, .08f, .86f, .96f);
            title.color = Cream;
            title.fontSize = 23;
            title.alignment = TextAlignmentOptions.Center;
            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-2, -3);
            close.sizeDelta = new Vector2(48, 48);
            var closeFace = (Image)close.GetComponent<Button>().targetGraphic;
            closeFace.sprite = null;
            closeFace.type = Image.Type.Simple;
            closeFace.color = Color.clear;
            var closeRing = Picture("", Fill("Close ring", close, 9), ring);
            closeRing.color = PatronChip;
            closeRing.transform.SetAsFirstSibling();
            close.Find("Label").GetComponent<TMP_Text>().color = Ink;

            var bodyRect = (RectTransform)view.scroll.transform;
            bodyRect.offsetMin = new Vector2(15, 72);
            bodyRect.offsetMax = new Vector2(-15, -62);
            var scrollBar = view.scroll.verticalScrollbar;
            view.scroll.verticalScrollbar = null;
            if (scrollBar) Undo.DestroyObjectImmediate(scrollBar.gameObject);
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(0, 0, 0, 2);
            flow.spacing = 6;

            var hero = New("Delivery hero", content);
            Height(hero, 91);
            Picture("", Region("Rider and rocket", hero, 0, 0, .45f, 1), boy);
            Label("", Region("Delivery title", hero, .48f, .47f, 1, .95f), "A delivery for your stall",
                16, true, Ink, TextAlignmentOptions.MidlineLeft, heading);
            courier.disclosure = Label("", Region("Claim instructions", hero, .48f, .05f, 1, .5f),
                "Pick one reward and watch an ad.", 12, true, Ink, TextAlignmentOptions.MidlineLeft);

            var choices = New("Reward choices", content);
            Height(choices, 66);
            var cash = Region("Cash reward", choices, 0, 0, .485f, 1);
            var kaju = Region("Kaju Katli reward", choices, .515f, 0, 1, 1);
            courier.cashChoice = AuthorCourierChoice(cash, "CourierCash", out courier.cashMarker);
            courier.kajuChoice = AuthorCourierChoice(kaju, "CourierKaju", out courier.kajuMarker);
            courier.cash = PatronLabel(Region("Cash amount", cash, .06f, .44f, .94f, .89f), "₹0", 20, 12,
                Ink, TextAlignmentOptions.Center, heading);
            PatronLabel(Region("Cash caption", cash, .02f, .13f, .98f, .45f), "30 min of normal sales", 11, 9,
                Ink, TextAlignmentOptions.Center);
            Picture("", Region("Kaju Katli icon", kaju, .18f, .47f, .40f, .86f), token);
            PatronLabel(Region("Kaju Katli amount", kaju, .41f, .44f, .84f, .89f),
                RedesignEngine.RocketCourierKajuKatli.ToString(), 20, 12, Ink, TextAlignmentOptions.Center, heading);
            PatronLabel(Region("Kaju Katli caption", kaju, .08f, .13f, .92f, .45f), "Kaju Katli", 11, 9,
                Ink, TextAlignmentOptions.Center);

            var status = New("Claim status", content);
            Height(status, 28);
            courier.status = Label("", status, "", 12, true, new Color32(113, 61, 36, 255),
                TextAlignmentOptions.MidlineLeft);
            status.gameObject.SetActive(false);

            var footer = Bottom("Offer actions", view.window, 48, 13);
            footer.offsetMin = new Vector2(15, footer.offsetMin.y);
            footer.offsetMax = new Vector2(-15, footer.offsetMax.y);
            var decline = Region("Not now", footer, 0, 0, .46f, 1);
            PatronButtonFace(Button(decline, "Close", "", "", "Not now", rounded, 15), new Color32(246, 221, 169, 255));
            decline.Find("Label").GetComponent<TMP_Text>().color = Ink;
            var claim = Region("Claim parcel", footer, .495f, 0, 1, 1);
            courier.claim = Button(claim, "CourierClaim", "", "", "Watch ad", rounded, 15);
            PatronButtonFace(courier.claim, new Color32(25, 68, 122, 255));
            courier.claimLabel = claim.Find("Label").GetComponent<TMP_Text>();
            var icon = Picture("", New("Play icon", claim), video);
            ApplyPatronVideoIcon(icon, video);
            courier.adIcon = icon.gameObject;
            RefineCourierOffer(view);
            view.root.SetActive(false);
            return view;
        }

        static void RefineCourierOffer(ClassicView view)
        {
            view.preferredHeight = 327;
            var hero = view.scroll.content.Find("Delivery hero");
            var heroHeight = hero.GetComponent<LayoutElement>();
            heroHeight.minHeight = heroHeight.preferredHeight = 85;
            var title = hero.Find("Delivery title").GetComponent<TMP_Text>();
            title.text = "A delivery for\nyour stall";
            title.enableAutoSizing = true;
            title.fontSizeMax = 16;
            title.fontSizeMin = 14;
            Put(title.rectTransform, .48f, .45f, 1, 1);
            Put(hero.Find("Claim instructions").GetComponent<RectTransform>(), .48f, .01f, 1, .47f);

            var close = view.window.Find("Header/Close");
            close.Find("Label").gameObject.SetActive(false);
            var disc = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var inset = Picture("", Fill("Close ivory face", close, 11), disc);
            inset.color = PatronPaper;
            foreach (float angle in new[] { -45f, 45f })
            {
                var stroke = New("Close stroke", close);
                stroke.sizeDelta = new Vector2(11, 2);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                Face(stroke, Ink);
            }
        }

        static Button AuthorCourierChoice(RectTransform rect, string action, out Image marker)
        {
            var choice = Button(rect, action, "", "", "", rounded);
            PatronButtonFace(choice, new Color32(236, 239, 227, 255));
            marker = Face(Bottom("Selected underline", rect, 4, 2), PatronTeal, rounded);
            marker.rectTransform.offsetMin = new Vector2(5, 2);
            marker.rectTransform.offsetMax = new Vector2(-5, 6);
            return choice;
        }

        static Sprite ImportCourierArt()
        {
            const string path = Local + "Rocket Courier/boy-and-rocket.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return null;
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
