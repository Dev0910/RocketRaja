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
        static readonly Color32 LoginInk = new Color32(20, 40, 71, 255);
        static readonly Color32 LoginGold = new Color32(189, 136, 59, 255);
        static readonly Color32 LoginTeal = new Color32(26, 81, 75, 255);

        [MenuItem("Rocket Raja/Classic/Author Daily Login")]
        public static string AuthorDailyLogin()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("The Daily Login authoring target must be saved Main in Edit Mode.");
            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            if (ui.dailyLogin && ui.dialogs.Count(view => view.route == ClassicDailyLogin.Route) == 1)
                return UpdateLoginEntry(scene);
            if (ui.dailyLogin || ui.dialogs.Any(view => view.route == ClassicDailyLogin.Route))
                throw new InvalidOperationException("Main contains an incomplete Daily Login hierarchy.");

            var layout = ui.GetComponent<ClassicLayout>();
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Heading SDF.asset");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var calendar = LoginSprite("calendar-button", 256);
            var clock = LoginSprite("cash-clock");
            var cash = LoginSprite("cash-note");
            var token = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Revision20261025/kaju-katli.png");
            var talent = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/shared-card-back.png");
            var video = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/rewarded-ad-video.png");
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/ring.png");
            if (!layout || !layout.world || !body || !bold || !heading ||
                !calendar || !clock || !cash || !token || !talent || !video || !ring)
                throw new InvalidOperationException("Daily Login requires the saved Classic layout, fonts and reward sprites.");

            Undo.RegisterCompleteObjectUndo(ui, "Author Daily Login");
            Undo.RegisterCompleteObjectUndo(layout, "Author Daily Login");
            var presenter = Undo.AddComponent<ClassicDailyLogin>(ui.gameObject);
            presenter.ui = ui;
            ui.dailyLogin = presenter;
            var entry = AuthorLoginEntry(presenter, layout.world, calendar);
            var view = AuthorLoginDialog(presenter, token, clock, cash, talent, video, ring);
            ui.dialogs = ui.dialogs.Concat(new[] { view }).ToArray();
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Append(entry.targetGraphic).Distinct().ToArray();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main.");
            return "Saved Daily Login calendar, seven reward tiles, and three claim actions in Main.";
        }

        static Sprite LoginSprite(string name, int maxSize = 0)
        {
            string path = Local + "Daily Login/" + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return null;
            if (importer.textureType != TextureImporterType.Sprite || !importer.alphaIsTransparency ||
                importer.mipmapEnabled || (maxSize > 0 && importer.maxTextureSize != maxSize))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (maxSize > 0) importer.maxTextureSize = maxSize;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Button AuthorLoginEntry(ClassicDailyLogin presenter, RectTransform world, Sprite calendar)
        {
            var entry = New("Daily Login calendar", world);
            var button = Button(entry, "DailyLoginOpen", "", "", "", rounded);
            var target = (Image)button.targetGraphic;
            target.color = Color.clear;
            button.transition = Selectable.Transition.None;
            var icon = Picture("", Fill("Calendar icon", entry), calendar);
            SetLoginEntryAppearance(entry, icon, calendar);
            var dot = Fixed("Reward available", entry, 35, 4, 9, 9);
            LoginFace(dot, new Color32(187, 63, 43, 255), .7f);
            presenter.entry = entry.gameObject;
            presenter.readyMarker = dot.gameObject;
            dot.gameObject.SetActive(false);
            return button;
        }

        static string UpdateLoginEntry(Scene scene)
        {
            var entry = (RectTransform)ui.dailyLogin.entry.transform;
            var icon = entry.Find("Calendar icon").GetComponent<Image>();
            var calendar = LoginSprite("calendar-button", 256);
            if (!calendar) throw new InvalidOperationException("Daily Login calendar button art is missing.");

            if (entry.anchorMin == Vector2.one && icon.sprite == calendar)
                return "Daily Login already has the top-right calendar button.";

            Undo.RecordObjects(new UnityEngine.Object[] { entry, icon, icon.rectTransform }, "Update Daily Login button");
            SetLoginEntryAppearance(entry, icon, calendar);
            foreach (string name in new[] { "Gold calendar border", "Calendar face" })
            {
                var layer = entry.Find(name);
                if (layer) Undo.DestroyObjectImmediate(layer.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main.");
            return "Saved the painted Daily Login button at the top right of Home.";
        }

        static void SetLoginEntryAppearance(RectTransform entry, Image icon, Sprite calendar)
        {
            entry.anchorMin = entry.anchorMax = entry.pivot = Vector2.one;
            entry.anchoredPosition = new Vector2(-8, -6);
            entry.sizeDelta = new Vector2(48, 48);
            icon.rectTransform.offsetMin = Vector2.one * 2;
            icon.rectTransform.offsetMax = -Vector2.one * 2;
            icon.sprite = calendar;
            icon.raycastTarget = false;
        }

        static ClassicView AuthorLoginDialog(ClassicDailyLogin presenter, Sprite token, Sprite clock,
            Sprite cash, Sprite talent, Sprite video, Sprite ring)
        {
            var view = Dialog(ui.dialogs.First().root.transform.parent, ClassicDailyLogin.Route, "Daily Login", out var content, footerButtons: 0);
            views.Remove(view);
            view.preferredHeight = 426;
            view.root.GetComponent<Image>().color = new Color32(25, 20, 41, 153);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(14, 9);
            area.offsetMax = new Vector2(-14, -9);
            var frame = view.window.GetComponent<Image>();
            frame.color = LoginGold;
            frame.pixelsPerUnitMultiplier = .42f;
            LoginFace(Fill("Parchment inset", view.window, 2), new Color32(255, 241, 214, 255), .47f)
                .transform.SetAsFirstSibling();
            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(-4, 51);
            header.anchoredPosition = new Vector2(0, -2);
            LoginFace(header, LoginTeal, .46f);
            header.Find("Rule").gameObject.SetActive(false);
            var title = header.Find("Title").GetComponent<TMP_Text>();
            title.color = Cream;
            title.fontSize = 23;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            StyleLoginClose((RectTransform)header.Find("Close"), ring);

            var scroll = (RectTransform)view.scroll.transform;
            scroll.offsetMin = new Vector2(10, 126);
            scroll.offsetMax = new Vector2(-10, -56);
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(2, 2, 0, 2);
            flow.spacing = 6;
            var rules = New("Calendar rules", content);
            Height(rules, 33);
            LoginLabel(Fill("Instructions", rules, 1), "Collect today for free.\nMissed a day? Watch an ad to recover it.", 12, 11);

            string[] names = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sunday" };
            string[] rewards = { "5 KK", "2× for 1h", "10 KK", "2× for 1h", "15 KK", "4h cash", "1 free pull" };
            Sprite[] sprites = { token, clock, token, clock, token, cash, talent };
            presenter.days = new ClassicDailyLoginTile[RedesignEngine.DailyLoginDays];
            for (int rowIndex = 0; rowIndex < 3; rowIndex++)
            {
                var row = New(rowIndex == 2 ? "Sunday row" : "Weekday row " + (rowIndex + 1), content);
                Height(row, 62);
                for (int column = 0; column < (rowIndex == 2 ? 1 : 3); column++)
                {
                    int day = rowIndex * 3 + column;
                    var tile = day == 6 ? Fill("Sunday reward", row)
                        : Region(names[day] + " reward", row, column / 3f, 0, (column + 1) / 3f, 1);
                    if (day != 6)
                    {
                        tile.offsetMin = new Vector2(column == 0 ? 0 : 2.5f, 0);
                        tile.offsetMax = new Vector2(column == 2 ? 0 : -2.5f, 0);
                    }
                    presenter.days[day] = AuthorLoginTile(tile, day, names[day], rewards[day], sprites[day]);
                }
            }
            AuthorLoginActions(presenter, view.window, video);
            view.root.SetActive(false);
            return view;
        }

        static ClassicDailyLoginTile AuthorLoginTile(RectTransform rect, int day, string name, string reward, Sprite icon)
        {
            var button = Button(rect, "DailyLoginSelect", day.ToString(), "", "", rounded);
            var frame = (Image)button.targetGraphic;
            frame.color = day == 6 ? LoginGold : new Color32(184, 161, 120, 255);
            frame.pixelsPerUnitMultiplier = .58f;
            button.transition = Selectable.Transition.None;
            var selected = LoginFace(Fill("Selected outline", rect), LoginTeal, .58f);
            selected.enabled = false;
            var face = LoginFace(Fill("Reward paper", rect, 1.7f), new Color32(246, 229, 198, 255), .63f);
            bool sunday = day == 6;
            var nameRect = sunday ? Region("Day", rect, .16f, .50f, .6f, .85f)
                : Region("Day", rect, .08f, .64f, .9f, .98f);
            LoginLabel(nameRect, name, 13.5f, 12);
            Picture("", sunday ? Region("Reward icon", rect, .038f, .21f, .13f, .79f)
                : Region("Reward icon", rect, .075f, .33f, .25f, .64f), icon);
            var amount = LoginLabel(sunday ? Region("Amount", rect, .53f, .17f, .965f, .83f)
                : Region("Amount", rect, .29f, .32f, .96f, .65f), reward, sunday ? 18 : 12, sunday ? 14 : 9.5f,
                sunday ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
            var phase = LoginLabel(sunday ? Region("State", rect, .16f, .19f, .6f, .49f)
                : Region("State", rect, .08f, .075f, .95f, .34f), "Upcoming", 11, 10);

            var check = Region("Collected mark", rect, .84f, .66f, .95f, .91f);
            var shortStroke = Fixed("Short stroke", check, 0, 6, 5, 1.7f);
            shortStroke.localRotation = Quaternion.Euler(0, 0, -40);
            Face(shortStroke, LoginTeal);
            var longStroke = Fixed("Long stroke", check, 3, 9, 9, 1.7f);
            longStroke.localRotation = Quaternion.Euler(0, 0, 48);
            Face(longStroke, LoginTeal);
            check.gameObject.SetActive(false);
            return new ClassicDailyLoginTile { button = button, face = face, selected = selected,
                check = check.gameObject, reward = amount, phase = phase };
        }

        static void AuthorLoginActions(ClassicDailyLogin presenter, RectTransform window, Sprite video)
        {
            var detail = Bottom("Selected reward", window, 85, 34);
            detail.offsetMin = new Vector2(12, detail.offsetMin.y);
            detail.offsetMax = new Vector2(-12, detail.offsetMax.y);
            LoginFace(detail, new Color32(174, 189, 167, 255), .62f);
            LoginFace(Fill("Selected reward paper", detail, 1.2f), new Color32(233, 236, 216, 255), .65f);
            presenter.selectedTitle = LoginLabel(Region("Selected title", detail, .03f, .70f, .97f, .97f),
                "Wednesday reward", 15, 12);
            presenter.selectedReward = LoginLabel(Region("Selected reward", detail, .03f, .28f, .58f, .71f),
                "10 Kaju Katli", 13, 10);
            var today = Fill("Today's claim choices", detail);
            var past = Fill("Missed-day claim choice", detail);
            presenter.todayActions = today.gameObject;
            presenter.pastActions = past.gameObject;
            presenter.collect = AuthorLoginButton(Region("Collect free", today, .025f, .08f, .49f, .66f),
                DailyLoginMode.Free, "Collect free", video, out presenter.freeAmount);
            presenter.doubleAd = AuthorLoginButton(Region("Watch ad to double", today, .51f, .08f, .975f, .66f),
                DailyLoginMode.Double, "Watch ad · 2×", video, out presenter.adAmount);
            presenter.recover = AuthorLoginButton(Region("Watch recovery ad", past, .60f, .10f, .975f, .68f),
                DailyLoginMode.Recover, "Watch ad", video, out _);
            past.gameObject.SetActive(false);
            var footer = Bottom("Calendar week status", window, 31, 2);
            presenter.status = LoginLabel(Region("Claim status", footer, .035f, .50f, .965f, .995f), "", 10, 9,
                TextAlignmentOptions.Center);
            LoginLabel(Region("UTC reset", footer, .035f, .03f, .965f, .51f),
                "Resets Monday at 00:00 UTC", 10.5f, 9, TextAlignmentOptions.Center);
        }

        static Button AuthorLoginButton(RectTransform rect, DailyLoginMode mode, string text, Sprite video, out TMP_Text amount)
        {
            var button = Button(rect, "DailyLoginClaim", mode.ToString(), "", "", rounded);
            bool free = mode == DailyLoginMode.Free, recovery = mode == DailyLoginMode.Recover;
            var frame = (Image)button.targetGraphic;
            frame.color = LoginGold;
            frame.pixelsPerUnitMultiplier = .66f;
            var face = LoginFace(Fill("Button face", rect, 1.5f),
                free ? new Color32(251, 231, 183, 255) : LoginTeal, .68f);
            button.targetGraphic = face;
            LoginLabel(Region("Label", rect, free ? .03f : .23f, recovery ? .10f : .46f, .97f, .92f),
                text, 13, 11, TextAlignmentOptions.Center, free ? (Color)LoginInk : Cream);
            if (!free)
                Picture("", Region("Video ad icon", rect, .04f, recovery ? .27f : .47f, .25f, recovery ? .73f : .91f), video);
            amount = recovery ? null : LoginLabel(Region("Reward amount", rect, .02f, .06f, .98f, .48f),
                free ? "10 KK" : "20 KK", 11, 9, TextAlignmentOptions.Center, free ? (Color)LoginInk : Cream);
            return button;
        }

        static void StyleLoginClose(RectTransform close, Sprite ring)
        {
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-2, -1);
            close.sizeDelta = new Vector2(48, 48);
            var image = (Image)close.GetComponent<Button>().targetGraphic;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = Color.clear;
            close.Find("Label").gameObject.SetActive(false);
            Picture("", Fill("Close ring", close, 9), ring).color = new Color32(241, 198, 115, 255);
            foreach (float angle in new[] { -45f, 45f })
            {
                var stroke = Region("Close stroke", close, .5f, .5f, .5f, .5f);
                stroke.sizeDelta = new Vector2(12, 1.75f);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                Face(stroke, Cream);
            }
        }

        static Image LoginFace(RectTransform rect, Color tint, float scale)
        {
            var image = Face(rect, tint, rounded);
            image.pixelsPerUnitMultiplier = scale;
            return image;
        }

        static TMP_Text LoginLabel(RectTransform rect, string text, float size, float min,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, Color? tint = null)
        {
            var label = PatronLabel(rect, text, size, min, tint ?? LoginInk, alignment);
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }
    }
}
