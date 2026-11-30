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
        static readonly Color32 RankInk = new Color32(22, 60, 102, 255);
        static readonly Color32 RankMuted = new Color32(56, 83, 103, 255);
        static readonly Color32 RankLine = new Color32(205, 168, 101, 255);
        static readonly Color32 RankPaper = new Color32(255, 245, 222, 255);
        static readonly Color32 RankMint = new Color32(220, 235, 224, 255);

        [MenuItem("Rocket Raja/Classic/Author Leaderboards")]
        public static void AuthorLeaderboards()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode before authoring Leaderboards.");
            ui = scene.GetRootGameObjects().Single(root => root.activeSelf && root.GetComponent<ClassicUI>()).GetComponent<ClassicUI>();
            if (ui.leaderboards && ui.dialogs.Count(view => view.route == ClassicLeaderboards.Route) == 1)
            {
                if (ui.dialogs.Single(view => view.route == ClassicLeaderboards.Route).window.Find("Header/Close/Close stroke")) return;
                RefineRankPresentation(ui.leaderboards);
                SaveRankScene(scene);
                return;
            }
            if (ui.leaderboards || ui.dialogs.Any(view => view.route == ClassicLeaderboards.Route))
                throw new InvalidOperationException("Main contains an incomplete leaderboard hierarchy.");

            var layout = ui.GetComponent<ClassicLayout>();
            var statistics = ui.dialogs.Single(view => view.route == "Statistics");
            var lifetime = statistics.scroll.content.Find("Lifetime panel");
            if (!lifetime)
                lifetime = statistics.scroll.content.Cast<Transform>().SingleOrDefault(child =>
                    child.gameObject.activeSelf && child.GetComponentsInChildren<TMP_Text>(true).Any(text => text.text == "Lifetime earnings"));
            if (!layout || !layout.world || !lifetime) throw new InvalidOperationException("Saved Home and lifetime statistics are required.");
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = statistics.window.Find("Header/Title").GetComponent<TMP_Text>().font;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/frame.png");
            var icon = Sprite("Icon Stats");
            if (!body || !bold || !heading || !frame || !icon) throw new InvalidOperationException("A shared Classic frame, font, or stats icon is missing.");

            Undo.RecordObjects(new UnityEngine.Object[] { ui, layout }, "Author Leaderboards");
            var presenter = Undo.AddComponent<ClassicLeaderboards>(ui.gameObject);
            presenter.ui = ui;
            ui.leaderboards = presenter;

            var home = New("Home Ranks", layout.world);
            home.anchorMin = home.anchorMax = home.pivot = Vector2.one;
            home.anchoredPosition = new Vector2(-8, -58);
            home.sizeDelta = new Vector2(56, 48);
            presenter.home = Button(home, "LeaderboardOpen", "Home", "", "", ivory);
            Picture("", Fixed("Rank chart", home, 16, 4, 24, 24), icon);
            RankLabel(Fill("Ranks label", home), "Ranks", 10, true, TextAlignmentOptions.Bottom, bottom: 5);
            home.gameObject.SetActive(false);

            var entry = New("Leaderboard entry", statistics.scroll.content);
            Height(entry, 49);
            entry.SetSiblingIndex(lifetime.GetSiblingIndex() + 1);
            presenter.statistics = RankButton(entry, "LeaderboardOpen", "Statistics", "Leaderboards   ›");
            entry.gameObject.SetActive(false);

            var leaderboard = RankDialog(frame, out var nameContent);
            AuthorRankName(presenter, leaderboard, nameContent);
            AuthorRankGrid(presenter, leaderboard);
            ui.dialogs = ui.dialogs.Append(leaderboard).ToArray();
            RefineRankPresentation(presenter);

            var controls = leaderboard.window.GetComponentsInChildren<Button>(true)
                .Concat(new[] { presenter.home, presenter.statistics });
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(controls.Select(button => button.targetGraphic)).Distinct().ToArray();
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(presenter);
            EditorUtility.SetDirty(layout);
            SaveRankScene(scene);
            Debug.Log("Saved the leaderboard dialog, fifty ranking rows and two entry controls in Main.");
        }

        static void SaveRankScene(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Leaderboards in Main.");
        }

        static void RefineRankPresentation(ClassicLeaderboards presenter)
        {
            ((RectTransform)presenter.home.transform).anchoredPosition = new Vector2(-8, -6);
            var calendar = (RectTransform)ui.dailyLogin.entry.transform;
            calendar.anchorMin = calendar.anchorMax = calendar.pivot = Vector2.up;
            calendar.anchoredPosition = new Vector2(58, -6);

            var board = ui.dialogs.Single(view => view.route == ClassicLeaderboards.Route);
            var header = (RectTransform)board.window.Find("Header");
            header.Find("Rule").GetComponent<Image>().color = RankLine;
            var close = (RectTransform)header.Find("Close");
            close.Find("Label").gameObject.SetActive(false);
            foreach (float angle in new[] { -45f, 45f })
            {
                var stroke = Region("Close stroke", close, .5f, .5f, .5f, .5f);
                stroke.sizeDelta = new Vector2(13, 2.5f);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                Face(stroke, Cream);
            }
            FitRankCopy(board.scroll.content.Find("Join heading").GetComponent<TMP_Text>(), 34);
            board.preferredHeight = ClassicLeaderboards.WindowHeight;
            board.scroll.content.GetComponent<VerticalLayoutGroup>().spacing = 7;
            FitRankCopy(board.scroll.content.Find("Public enrollment notice").GetComponent<TMP_Text>(), 42);
            FitRankCopy(board.scroll.content.Find("Sync notes").GetComponent<TMP_Text>(), 40);
            FitRankCopy(presenter.periodCopy, 39);
            var records = presenter.leadersRow.GetComponent<LayoutElement>();
            records.preferredHeight = records.minHeight = 37;
            presenter.leadersLabel.alignment = TextAlignmentOptions.TopLeft;
            presenter.leadersLabel.margin = new Vector4(0, 3, 0, 0);
        }

        static void FitRankCopy(TMP_Text text, float height)
        {
            var layout = text.GetComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        static ClassicView RankDialog(Sprite frame, out RectTransform content)
        {
            var view = Dialog(ui.dialogs.First().root.transform.parent, ClassicLeaderboards.Route, "Leaderboards", out content, footerButtons:0);
            views.Remove(view);
            view.preferredHeight = ClassicLeaderboards.WindowHeight;
            view.root.GetComponent<Image>().color = new Color32(16, 27, 53, 184);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(12, 8);
            area.offsetMax = new Vector2(-12, -8);
            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(0, 70);
            var headerText = header.Find("Title").GetComponent<TMP_Text>();
            Place(headerText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(16, 4), new Vector2(-68, -4));
            headerText.alignment = TextAlignmentOptions.MidlineLeft;
            headerText.fontSize = 25;
            headerText.color = RankInk;
            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-12, -9);
            close.sizeDelta = new Vector2(48, 48);
            var border = Face(Fill("Painted gold and cobalt frame", view.window, -2), Color.white, frame);
            border.type = Image.Type.Sliced;
            border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 7.2f;
            ClassicPopupClearanceAuthoring.ApplyBacking(view);
            border.transform.SetAsLastSibling();

            var group = content.GetComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(15, 15, 7, 3);
            group.spacing = 9;
            return view;
        }

        static void AuthorRankName(ClassicLeaderboards panel, ClassicView view, RectTransform body)
        {
            var scroll = (RectTransform)view.scroll.transform;
            scroll.offsetMin = new Vector2(4, 122);
            scroll.offsetMax = new Vector2(-4, -78);
            RankFlowText("Join heading", body, "Your stall in the rankings", 25, 19, true, heading);
            RankFlowText("Public enrollment notice", body,
                "The public rankings show your stall name and earnings.", 38, 13);
            var card = New("Your stall name", body);
            Height(card, 64);
            RankCard(card, RankPaper);
            RankLabel(Top("Your stall name", card, 21, 8), "Your stall name", 11, false, left:11);
            RankLabel(Top("Public name", card, 27, 27), "Choose a stall name", 16, true, left:11);
            RankFlowText("Sync notes", body, "Offline earnings count when synced.\nYour existing earnings count toward All-Time.", 34, 11);
            panel.nameStatus = RankFlowText("Enrollment status", body, "", 30, 11);

            var footer = Bottom("Naming actions", view.window, 103, 15);
            footer.offsetMin = new Vector2(16, footer.offsetMin.y);
            footer.offsetMax = new Vector2(-16, footer.offsetMax.y);
            panel.nameFooter = footer.gameObject;
            panel.nameButton = RankButton(Top("Name your stall", footer, 48), "LeaderboardName", "", "Name your stall");
            var back = RankButton(Bottom("Back", footer, 48), "Close", "", "Back to Home", secondary:true);
            panel.backLabel = back.GetComponentInChildren<TMP_Text>();
            view.root.SetActive(false);
        }

        static void AuthorRankGrid(ClassicLeaderboards panel, ClassicView view)
        {
            var overview = Fill("Leaderboard periods and standings", view.window);
            overview.offsetMin = new Vector2(16, 12);
            overview.offsetMax = new Vector2(-16, -77);
            RankFlow(overview);
            panel.periods = overview.gameObject;
            var tabRow = New("Ranking periods", overview);
            Height(tabRow, 48);
            panel.tabs = new Button[3];
            panel.tabLabels = new TMP_Text[3];
            string[] copy = { "Weekly", "Monthly", "All-Time" };
            for (int i = 0; i < panel.tabs.Length; i++)
            {
                var tab = Region(copy[i], tabRow, i / 3f, 0, (i + 1) / 3f, 1);
                tab.offsetMin = Vector2.right * (i == 0 ? 0 : 3);
                tab.offsetMax = Vector2.left * (i == 2 ? 0 : 3);
                panel.tabs[i] = RankButton(tab, "LeaderboardPeriod", ((LeaderboardPeriod)i).ToString(), copy[i], i != 0);
                panel.tabLabels[i] = panel.tabs[i].GetComponentInChildren<TMP_Text>();
            }

            var status = New("Loading offline and error", overview);
            Height(status, 133);
            RankCard(status, RankPaper);
            panel.outlineStatus = status.gameObject;
            panel.stateTitle = RankLabel(Top("Status title", status, 26, 7), "Loading rankings…", 18, true, left:11, font:heading);
            panel.stateCopy = RankLabel(Top("Status detail", status, 43, 33), "", 12, left:11);
            var retry = Bottom("Retry", status, 48, 8);
            retry.offsetMin = new Vector2(10, retry.offsetMin.y);
            retry.offsetMax = new Vector2(-10, retry.offsetMax.y);
            panel.retry = RankButton(retry, "LeaderboardRetry", "", "Retry");

            var ranked = New("Rankings", overview);
            ranked.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            RankFlow(ranked);
            panel.ranked = ranked.gameObject;
            panel.periodCopy = RankFlowText("Period and sync", ranked, "Offline earnings count when synced.", 30, 11);
            var own = New("Pinned personal rank", ranked);
            Height(own, 49);
            RankCard(own, RankMint);
            panel.ownRank = RankLabel(Top("Your rank", own, 20, 3), "Your rank · Unranked", 11, true, left:10);
            panel.ownName = RankLabel(Region("Your stall", own, 0, .05f, .65f, .52f), "", 14, true, left:10);
            panel.ownScore = RankLabel(Region("Your earnings", own, .65f, .05f, 1, .52f), "₹0", 14, true,
                TextAlignmentOptions.MidlineRight, right:10);
            panel.ownScore.enableAutoSizing = true;
            panel.ownScore.fontSizeMin = 10;
            panel.ownScore.fontSizeMax = 14;

            var stale = New("Cached result status", ranked);
            Height(stale, 48);
            panel.staleState = stale.gameObject;
            RankLabel(Region("Cached result", stale, 0, 0, .68f, 1), "Showing last synced scores.", 11);
            panel.staleRetry = RankButton(Region("Retry", stale, .70f, 0, 1, 1), "LeaderboardRetry", "", "Retry");
            AuthorRankTable(panel, ranked);

            var empty = New("Empty rankings", ranked);
            Height(empty, 66);
            RankCard(empty, RankPaper);
            RankLabel(Top("Empty heading", empty, 27, 6), "No ranked stalls yet", 16, true, left:10, font:heading);
            RankLabel(Top("Empty details", empty, 24, 34), "Earn and sync to start climbing.", 12, left:10);
            panel.emptyState = empty.gameObject;
            AuthorRankRecords(panel, ranked);

            overview.gameObject.SetActive(false);
        }

        static void AuthorRankTable(ClassicLeaderboards panel, RectTransform host)
        {
            var table = New("Top 50 standings", host);
            var size = table.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 126;
            size.flexibleHeight = 1;
            RankCard(table, RankPaper);
            panel.listContainer = table.gameObject;
            var headings = Top("Ranking columns", table, 28, 2);
            PlaceColumns(headings, "Rank", "Stall", "Earnings", true);
            var listRect = Fill("Ranking list", table);
            listRect.offsetMin = new Vector2(3, 3);
            listRect.offsetMax = new Vector2(-3, -30);
            panel.list = Scroll(listRect, out var entries);
            var flow = entries.GetComponent<VerticalLayoutGroup>();
            flow.padding = new RectOffset(0, 5, 0, 0);
            flow.spacing = 0;
            panel.rows = new ClassicLeaderboardRow[50];
            for (int i = 0; i < panel.rows.Length; i++)
            {
                var row = New("Rank row " + (i + 1).ToString("00"), entries);
                Height(row, 32);
                var line = Bottom("Row rule", row, 1);
                line.offsetMin += Vector2.right * 7;
                line.offsetMax -= Vector2.right * 7;
                Face(line, RankLine);
                panel.rows[i] = PlaceColumns(row, "", "", "", false);
                row.gameObject.SetActive(false);
            }
        }

        static ClassicLeaderboardRow PlaceColumns(RectTransform row, string rank, string name, string amount, bool headings)
        {
            var a = Fixed("Rank", row, 9, 0, 32, 28);
            var b = Fill("Stall", row);
            b.offsetMin = new Vector2(43, 0);
            b.offsetMax = new Vector2(-98, 0);
            var c = New("Earnings", row);
            c.anchorMin = Vector2.right;
            c.anchorMax = Vector2.one;
            c.offsetMin = new Vector2(-95, 0);
            c.offsetMax = new Vector2(-10, 0);
            var result = new ClassicLeaderboardRow
            {
                root = row.gameObject,
                rank = RankLabel(a, rank, headings ? 10 : 13, !headings),
                stall = RankLabel(b, name, headings ? 10 : 13),
                score = RankLabel(c, amount, headings ? 10 : 13, !headings, TextAlignmentOptions.MidlineRight)
            };
            result.stall.textWrappingMode = TextWrappingModes.NoWrap;
            result.score.textWrappingMode = TextWrappingModes.NoWrap;
            result.score.enableAutoSizing = !headings;
            result.score.fontSizeMin = 9;
            result.score.fontSizeMax = 13;
            return result;
        }

        static void AuthorRankRecords(ClassicLeaderboards panel, RectTransform root)
        {
            var records = New("Timed records", root);
            var flow = RankFlow(records);
            flow.spacing = 1;
            panel.records = records.gameObject;
            var best = New("Personal best", records);
            Height(best, 18);
            panel.bestRow = best.gameObject;
            panel.bestLabel = RankLabel(Region("Personal best label", best, 0, 0, .47f, 1), "Your weekly best", 11);
            panel.bestScore = RankLabel(Region("Personal best earnings", best, .47f, 0, 1, 1), "", 11, true, TextAlignmentOptions.MidlineRight, right:3);

            var leaders = New("Previous leaders", records);
            Height(leaders, 23);
            panel.leadersRow = leaders.gameObject;
            panel.leadersLabel = RankLabel(Region("Previous period label", leaders, 0, 0, .41f, 1), "Last week’s leader", 11);
            panel.pastLeaders = Scroll(Region("Previous winners scroll", leaders, .43f, 0, 1, 1), out var entries, showIndicator:false);
            var layout = entries.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0,3,0,0);
            layout.spacing = 0;
            var text = New("Previous winners", entries);
            panel.leadersText = RankLabel(text, "", 11, true, TextAlignmentOptions.TopRight);
            panel.leadersText.overflowMode = TextOverflowModes.Overflow;
            panel.leadersText.margin = new Vector4(0, 3, 0, 3);
        }

        static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = low;
            rect.offsetMax = high;
        }

        static VerticalLayoutGroup RankFlow(RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = 7;
            group.childControlHeight = group.childControlWidth = group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        static void RankCard(RectTransform rect, Color color)
        {
            Face(rect, RankLine, rounded);
            Face(Fill("Paper inset", rect, 1), color, rounded);
        }

        static TMP_Text RankFlowText(string name, RectTransform rect, string copy, float height, float size,
            bool heavy = false, TMP_FontAsset font = null)
        {
            var label = New(name, rect);
            Height(label, height);
            return RankLabel(label, copy, size, heavy, font:font);
        }

        static TMP_Text RankLabel(RectTransform rect, string copy, float size, bool heavy = false,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float left = 0, float right = 0, float bottom = 0,
            TMP_FontAsset font = null)
        {
            var label = Label("", rect, copy, size, heavy, size <= 11 ? RankMuted : RankInk, align, font);
            label.margin = new Vector4(left, 0, right, bottom);
            return label;
        }

        static Button RankButton(RectTransform rect, string action, string parameter, string label, bool secondary = false)
        {
            var button = Button(rect, action, parameter, "", "", secondary ? ui.popupSecondary : ui.popupPrimary);
            RankLabel(Fill("Label", rect, 3), label, 15, true, TextAlignmentOptions.Center, font:heading)
                .color = secondary ? RankInk : Cream;
            return button;
        }
    }
}
