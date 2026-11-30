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
        static readonly Color32 LoginInk = new Color32(20, 49, 79, 255);
        static readonly Color32 LoginGold = new Color32(187, 133, 56, 255);
        static readonly Color32 LoginPaper = new Color32(255, 241, 212, 255);
        static readonly Color32 LoginHoney = new Color32(251, 218, 150, 255);

        [MenuItem("Rocket Raja/Classic/Author Daily Login")]
        public static void AuthorDailyLogin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Daily Login authoring requires Edit Mode.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before authoring Daily Login.");

            ui = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var layout = ui.GetComponent<ClassicLayout>();
            var previous = ui.dialogs.SingleOrDefault(view => view.route == ClassicDailyLogin.Route);
            if ((previous != null) != (ui.dailyLogin != null))
                throw new InvalidOperationException("Main contains an incomplete Daily Login hierarchy.");

            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Card Serif SDF.asset");
            blue = ui.blueButton;
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Bootstrap/Art/Rounded Surface.png");

            var calendar = LoginSprite("calendar-button", 256);
            var seal = LoginSprite("festival-kaju-seal", 512);
            var flourish = LoginSprite("festival-flourish", 512);
            var clock = LoginSprite("cash-clock");
            var cash = LoginSprite("cash-note");
            var claimed = LoginSprite("state-claimed", 64);
            var missed = LoginSprite("state-missed", 64);
            var today = LoginSprite("state-today", 64);
            var locked = LoginSprite("state-locked", 64);
            var token = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Revision20261025/kaju-katli.png");
            var talent = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/shared-card-back.png");
            var play = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Offline/play.png");
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/frame.png");
            if (!layout || !layout.world || !body || !bold || !heading || !blue || !rounded || !calendar || !seal ||
                !flourish || !clock || !cash || !claimed || !missed || !today || !locked || !token || !talent || !play || !frame)
                throw new InvalidOperationException("Daily Login requires the saved Classic layout, fonts and reward sprites.");

            Undo.RecordObjects(new UnityEngine.Object[] { ui, layout }, "Author Daily Login");
            var presenter = ui.dailyLogin;
            if (presenter)
                Undo.RecordObject(presenter, "Update Daily Login view");
            else
            {
                presenter = Undo.AddComponent<ClassicDailyLogin>(ui.gameObject);
                presenter.ui = ui;
                ui.dailyLogin = presenter;
                AuthorLoginEntry(presenter, layout.world, calendar);
            }

            presenter.kajuArt = seal;
            presenter.boostArt = clock;
            presenter.cashArt = cash;
            presenter.talentArt = talent;
            presenter.claimedIcon = claimed;
            presenter.missedIcon = missed;
            presenter.todayIcon = today;
            presenter.lockedIcon = locked;
            var view = AuthorLoginDialog(presenter, frame, flourish, token, play,
                previous != null ? previous.root.transform.parent : ui.dialogs.First().root.transform.parent);
            Undo.RegisterCreatedObjectUndo(view.root, "Author Daily Login dialog");
            if (previous != null)
            {
                view.root.transform.SetSiblingIndex(previous.root.transform.GetSiblingIndex());
                ui.dialogs = ui.dialogs.Select(dialog => dialog == previous ? view : dialog).ToArray();
                Undo.DestroyObjectImmediate(previous.root);
            }
            else ui.dialogs = ui.dialogs.Append(view).ToArray();

            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(view.window.GetComponentsInChildren<Button>(true).Select(button => button.targetGraphic))
                .Append(presenter.entry.GetComponent<Button>().targetGraphic).Distinct().ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(presenter);
            EditorUtility.SetDirty(layout);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Daily Login in Main.");
            Debug.Log("Saved the Festival Daily Login view in Main.");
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

        static void AuthorLoginEntry(ClassicDailyLogin presenter, RectTransform world, Sprite calendar)
        {
            var entry = New("Daily Login calendar", world);
            var button = Button(entry, "DailyLoginOpen", "", "", "", rounded);
            button.targetGraphic.color = Color.clear;
            button.transition = Selectable.Transition.None;
            Picture("", Fill("Calendar icon", entry, 2), calendar);
            entry.anchorMin = entry.anchorMax = entry.pivot = Vector2.one;
            entry.anchoredPosition = new Vector2(-8, -6);
            entry.sizeDelta = new Vector2(48, 48);
            var dot = Fixed("Reward available", entry, 35, 4, 9, 9);
            LoginFace(dot, new Color32(187, 63, 43, 255), 7);
            presenter.entry = entry.gameObject;
            presenter.readyMarker = dot.gameObject;
            dot.gameObject.SetActive(false);
        }

        static ClassicView AuthorLoginDialog(ClassicDailyLogin presenter, Sprite frame, Sprite flourish,
            Sprite token, Sprite play, Transform parent)
        {
            var view = Dialog(parent, ClassicDailyLogin.Route, "Daily Login", out var content, footerButtons: 0);
            views.Remove(view);
            view.preferredHeight = 476;
            view.root.GetComponent<Image>().color = new Color32(16, 27, 53, 184);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(14, 8);
            area.offsetMax = new Vector2(-14, -8);
            view.window.GetComponent<Image>().color = new Color32(255, 244, 216, 255);

            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(0, 60);
            var rule = (RectTransform)header.Find("Rule");
            rule.offsetMin = new Vector2(12, 0);
            rule.offsetMax = new Vector2(-12, 1);
            rule.GetComponent<Image>().color = LoginGold;
            var title = header.Find("Title").GetComponent<TMP_Text>();
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(18, 1);
            title.rectTransform.offsetMax = new Vector2(-68, -7);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.fontSize = 27;
            title.color = LoginInk;
            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-12, -6);
            close.sizeDelta = new Vector2(48, 48);
            var closeButton = close.GetComponent<Button>();
            closeButton.GetComponent<Image>().color = Color.clear;
            closeButton.targetGraphic = Face(Fill("Painted close face", close, 6), Color.white, blue);
            close.Find("Label").gameObject.SetActive(false);
            foreach (float angle in new[] { -45f, 45f })
            {
                var stroke = Region("Close stroke", close, .5f, .5f, .5f, .5f);
                stroke.sizeDelta = new Vector2(15, 2.4f);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                Face(stroke, Cream);
            }

            var scroll = (RectTransform)view.scroll.transform;
            scroll.offsetMin = new Vector2(12, 135);
            scroll.offsetMax = new Vector2(-12, -61);
            if (view.scroll.verticalScrollbar)
            {
                var track = view.scroll.verticalScrollbar;
                view.scroll.verticalScrollbar = null;
                Undo.DestroyObjectImmediate(track.gameObject);
            }
            var flow = content.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(3, 3, 7, 3);
            flow.spacing = 5;

            AuthorLoginHero(presenter, content, flourish);
            var reset = New("Weekly calendar heading", content);
            Height(reset, 24);
            LoginLabel(Region("This week", reset, 0, 0, .37f, 1), "This week", 16, 14);
            LoginLabel(Region("UTC reset", reset, .38f, 0, 1, 1), "Resets Mon, 00:00 UTC", 11, 9,
                TextAlignmentOptions.MidlineRight);

            string[] names = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sunday" };
            string[] rewards = { "5 KK", "2× · 1h", "10 KK", "2× · 1h", "15 KK", "4h cash", "1 Talent pull" };
            Sprite[] sprites = { token, presenter.boostArt, token, presenter.boostArt, token, presenter.cashArt, presenter.talentArt };
            presenter.days = new ClassicDailyLoginTile[RedesignEngine.DailyLoginDays];
            for (int rowIndex = 0; rowIndex < 2; rowIndex++)
            {
                var row = New("Calendar row " + (rowIndex + 1), content);
                Height(row, 73);
                for (int column = 0; column < (rowIndex == 0 ? 4 : 3); column++)
                {
                    int day = rowIndex * 4 + column;
                    float left = column / 4f, right = day == 6 ? 1f : (column + 1) / 4f;
                    var tile = Region(names[day] + " reward", row, left, 0, right, 1);
                    tile.offsetMin = new Vector2(left == 0 ? 0 : 2, 0);
                    tile.offsetMax = new Vector2(right == 1 ? 0 : -2, 0);
                    presenter.days[day] = AuthorLoginTile(tile, day, names[day], rewards[day], sprites[day], presenter.lockedIcon);
                }
            }

            AuthorLoginActions(presenter, view.window, play);
            var border = Face(Fill("Painted gold and cobalt frame", view.window, -2), Color.white, frame);
            border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 7.2f;
            ClassicPopupClearanceAuthoring.ApplyBacking(view);
            view.root.SetActive(false);
            return view;
        }

        static void AuthorLoginHero(ClassicDailyLogin presenter, RectTransform content, Sprite flourish)
        {
            var hero = New("Festival reward banner", content);
            Height(hero, 84);
            LoginFace(hero, LoginGold, 7);
            LoginFace(Fill("Honey paper", hero, 1.2f), LoginHoney, 7);
            presenter.selectedIcon = Picture("", Region("Featured reward art", hero, .018f, 0, .315f, 1), presenter.kajuArt);
            Face(Region("Gold divider", hero, .319f, .12f, .323f, .88f), LoginGold);
            presenter.selectedTitle = LoginLabel(Region("Reward context", hero, .35f, .64f, .96f, .92f),
                "Today · Wednesday", 15, 12);
            presenter.selectedReward = LoginLabel(Region("Featured reward", hero, .35f, .23f, .97f, .67f),
                "10 Kaju Katli", 26, 14, font: heading);
            Picture("", Region("Painted floral flourish", hero, .45f, -.06f, .88f, .31f), flourish, false);
        }

        static ClassicDailyLoginTile AuthorLoginTile(RectTransform rect, int day, string name, string reward,
            Sprite icon, Sprite locked)
        {
            var button = Button(rect, "DailyLoginSelect", day.ToString(), "", "", rounded);
            var frame = (Image)button.targetGraphic;
            frame.color = LoginGold;
            frame.pixelsPerUnitMultiplier = 8;
            button.transition = Selectable.Transition.None;
            var selected = Fill("Selected outline", rect, -.8f);
            LoginFace(selected, LoginInk, 8);
            LoginFace(Fill("Gold keyline", selected, 1.5f), LoginGold, 8);
            selected.gameObject.SetActive(false);
            var face = LoginFace(Fill("Reward paper", rect, 1.2f), LoginPaper, 8);

            LoginLabel(LoginLine("Day", rect, .65f, .98f, 6), name, 14.5f, 12, font: heading);
            Picture("", Fixed("Reward icon", rect, 6, 26, day == 6 ? 15 : 14, 15), icon);
            var amount = LoginLabel(LoginLine("Amount", rect, .36f, .67f, 23), reward, 12, 10);
            var stateIcon = Picture("", Fixed("State symbol", rect, 6, 51, 13, 13), locked);
            var state = LoginLabel(LoginLine("Day state", rect, .057f, .36f, 23), "Locked", 12, 10);
            return new ClassicDailyLoginTile { button = button, face = face, selected = selected.gameObject,
                phaseIcon = stateIcon, reward = amount, phase = state };
        }

        static RectTransform LoginLine(string name, RectTransform parent, float low, float high, float left)
        {
            var rect = Region(name, parent, 0, low, 1, high);
            rect.offsetMin = new Vector2(left, 0);
            rect.offsetMax = new Vector2(-4, 0);
            return rect;
        }

        static void AuthorLoginActions(ClassicDailyLogin presenter, RectTransform window, Sprite play)
        {
            var footer = Bottom("Daily Login actions", window, 135);
            footer.offsetMin = new Vector2(15, 0);
            footer.offsetMax = new Vector2(-15, 135);
            Face(Bottom("Action divider", footer, 1, 133), LoginGold);
            presenter.status = LoginLabel(Bottom("Claim feedback", footer, 20, 112), "", 11.5f, 9,
                TextAlignmentOptions.Center);
            var today = Fill("Today's claim choices", footer);
            var past = Fill("Missed-day recovery choice", footer);
            presenter.todayActions = today.gameObject;
            presenter.pastActions = past.gameObject;
            presenter.collect = AuthorLoginButton(Bottom("Collect free", today, 48, 63), DailyLoginMode.Free,
                "Collect free", play, out presenter.collectLabel, out presenter.freeAmount, out _);
            presenter.doubleAd = AuthorLoginButton(Bottom("Double reward", today, 48, 11), DailyLoginMode.Double,
                "Ad unavailable", play, out presenter.adLabel, out presenter.adAmount, out presenter.adIcon);
            presenter.recover = AuthorLoginButton(Bottom("Watch recovery ad", past, 48, 49), DailyLoginMode.Recover,
                "Watch ad to recover", play, out presenter.recoveryLabel, out _, out presenter.recoveryIcon);
            past.gameObject.SetActive(false);
        }

        static Button AuthorLoginButton(RectTransform rect, DailyLoginMode mode, string text, Sprite play,
            out TMP_Text label, out TMP_Text amount, out Image icon)
        {
            bool free = mode == DailyLoginMode.Free, recovery = mode == DailyLoginMode.Recover;
            var button = Button(rect, "DailyLoginClaim", mode.ToString(), "", "", free ? blue : ui.disabledButton);
            button.transition = Selectable.Transition.None;
            icon = free ? null : Picture("", Fixed("Play symbol", rect, 15, 16, 16, 16), play);
            label = LoginLabel(Region("Action label", rect, free ? .05f : .14f, .05f, recovery ? .96f : .62f, .95f),
                text, 16, 12, tint: Cream);
            amount = recovery ? null : LoginLabel(Region("Reward amount", rect, .63f, .06f, .95f, .94f),
                free ? "10 KK" : "20 KK · 2×", 16, 11, TextAlignmentOptions.MidlineRight, Cream);
            return button;
        }

        static Image LoginFace(RectTransform rect, Color tint, float scale)
        {
            var image = Face(rect, tint, rounded);
            image.pixelsPerUnitMultiplier = scale;
            return image;
        }

        static TMP_Text LoginLabel(RectTransform rect, string text, float size, float min,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, Color? tint = null, TMP_FontAsset font = null)
        {
            return PatronLabel(rect, text, size, min, tint ?? LoginInk, alignment, font);
        }
    }
}
