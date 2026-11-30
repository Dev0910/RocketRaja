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
        static readonly Color32 RankInk = new Color32(22, 60, 102, 255);
        static readonly Color32 RankMuted = new Color32(56, 83, 103, 255);
        static readonly Color32 RankLine = new Color32(205, 168, 101, 255);
        static readonly Color32 RankPaper = new Color32(255, 245, 222, 255);
        static readonly Color32 RankBlue = new Color32(30, 73, 117, 255);
        static readonly Color32 RankGold = new Color32(248, 220, 155, 255);
        static readonly Color32 RankPaleBlue = new Color32(224, 235, 238, 255);

        [MenuItem("Rocket Raja/Classic/Author Leaderboards")]
        public static void AuthorLeaderboards()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Edit Mode required when authoring Leaderboards.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before authoring Leaderboards.");

            ui = scene.GetRootGameObjects().Single(root => root.activeSelf && root.GetComponent<ClassicUI>()).GetComponent<ClassicUI>();
            var current = ui.dialogs.SingleOrDefault(view => view.route == ClassicLeaderboards.Route);
            var presenter = ui.leaderboards;
            if ((current != null) != (presenter != null))
                throw new InvalidOperationException("Main contains an incomplete leaderboard hierarchy.");
            if (presenter && presenter.podium) return;

            var layout = ui.GetComponent<ClassicLayout>();
            var statistics = ui.dialogs.Single(view => view.route == "Statistics");
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            heading = statistics.window.Find("Header/Title").GetComponent<TMP_Text>().font;
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "HTMLSync/frame.png");
            if (!layout || !layout.world || !body || !bold || !heading || !frame)
                throw new InvalidOperationException("Saved HUD, the shared Classic frame and fonts are required.");
            var medals = ImportPodiumPlaques();

            if (current?.window.Find("All-time standings/Rankings") is RectTransform savedRankings)
            {
                Undo.RecordObjects(new UnityEngine.Object[] { ui, presenter, current.window }, "Add the leaderboard podium");
                current.preferredHeight = ClassicLeaderboards.WindowHeight;
                current.window.sizeDelta = new Vector2(current.window.sizeDelta.x, current.preferredHeight);
                AuthorPodiumLayout(presenter, savedRankings, medals);
                SaveLeaderboardScene(scene, presenter);
                return;
            }

            Undo.RecordObjects(new UnityEngine.Object[] { ui, layout }, "Author All-Time Leaderboard");
            if (!presenter)
            {
                presenter = Undo.AddComponent<ClassicLeaderboards>(ui.gameObject);
                presenter.ui = ui;
                ui.leaderboards = presenter;
                AuthorRankEntries(presenter, layout, statistics);
            }
            Undo.RecordObject(presenter, "Bind the All-Time Leaderboard");

            var leaderboard = RankDialog(frame, out var nameContent);
            AuthorRankName(presenter, leaderboard, nameContent);
            AuthorRankGrid(presenter, leaderboard, medals);
            leaderboard.root.SetActive(false);
            if (current != null)
            {
                leaderboard.root.transform.SetSiblingIndex(current.root.transform.GetSiblingIndex());
                ui.dialogs[Array.IndexOf(ui.dialogs, current)] = leaderboard;
                Undo.DestroyObjectImmediate(current.root);
            }
            else ui.dialogs = ui.dialogs.Append(leaderboard).ToArray();

            var controls = leaderboard.window.GetComponentsInChildren<Button>(true)
                .Concat(new[] { presenter.home, presenter.statistics });
            layout.touchGraphics = layout.touchGraphics.Where(graphic => graphic)
                .Concat(controls.Select(button => button.targetGraphic)).Distinct().ToArray();
            EditorUtility.SetDirty(layout);
            SaveLeaderboardScene(scene, presenter);
        }

        static void SaveLeaderboardScene(Scene scene, ClassicLeaderboards presenter)
        {
            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(presenter);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Leaderboards in Main.");
            Debug.Log("Saved the All-Time Leaderboard podium in Main.");
        }

        static void AuthorRankEntries(ClassicLeaderboards presenter, ClassicLayout layout, ClassicView statistics)
        {
            var lifetime = statistics.scroll.content.Find("Lifetime panel");
            if (!lifetime)
                lifetime = statistics.scroll.content.Cast<Transform>().SingleOrDefault(child =>
                    child.gameObject.activeSelf && child.GetComponentsInChildren<TMP_Text>(true).Any(text => text.text == "Lifetime earnings"));
            if (!lifetime) throw new InvalidOperationException("Saved lifetime statistics are required.");

            var hud = New("HUD Ranks", layout.world);
            hud.anchorMin = hud.anchorMax = hud.pivot = Vector2.one;
            hud.anchoredPosition = new Vector2(-8, -6);
            hud.sizeDelta = new Vector2(56, 48);
            presenter.home = Button(hud, "LeaderboardOpen", "Home", "", "", ivory);
            Picture("", Fixed("Rank chart", hud, 16, 4, 24, 24), Sprite("Icon Stats"));
            RankLabel(Fill("Ranks label", hud), "Ranks", 10, true, TextAlignmentOptions.Bottom).margin = new Vector4(0, 0, 0, 5);
            hud.gameObject.SetActive(false);

            var entry = New("Leaderboard entry", statistics.scroll.content);
            Height(entry, 49);
            entry.SetSiblingIndex(lifetime.GetSiblingIndex() + 1);
            presenter.statistics = RankButton(entry, "LeaderboardOpen", "Statistics", "Leaderboard   ›");
            entry.gameObject.SetActive(false);
        }

        static ClassicView RankDialog(Sprite frame, out RectTransform content)
        {
            var view = Dialog(ui.dialogs.First().root.transform.parent, ClassicLeaderboards.Route, "All-Time Leaderboard", out content, footerButtons:0);
            views.Remove(view);
            view.preferredHeight = ClassicLeaderboards.WindowHeight;
            view.window.anchorMin = new Vector2(0, .5f);
            view.window.anchorMax = new Vector2(1, .5f);
            view.window.anchoredPosition = Vector2.zero;
            view.window.sizeDelta = new Vector2(0, view.preferredHeight);
            view.root.GetComponent<Image>().color = new Color32(16, 27, 53, 184);
            view.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable = true;
            var area = (RectTransform)view.window.parent;
            area.offsetMin = new Vector2(12, 8);
            area.offsetMax = new Vector2(-12, -8);

            var header = (RectTransform)view.window.Find("Header");
            header.sizeDelta = new Vector2(0, 74);
            var rule = (RectTransform)header.Find("Rule");
            rule.offsetMin = new Vector2(16, 0);
            rule.offsetMax = new Vector2(-16, 1);
            rule.GetComponent<Image>().color = RankLine;
            var title = header.Find("Title").GetComponent<TMP_Text>();
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(18, 28);
            title.rectTransform.offsetMax = new Vector2(-69, -14);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = RankInk;
            FitRankLine(title, 17, 24);
            var subtitle = RankLabel(Bottom("Lifetime earnings", header, 19, 11), "Lifetime earnings", 12, left:18);
            subtitle.color = RankMuted;

            var close = (RectTransform)header.Find("Close");
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-14, -14);
            close.sizeDelta = new Vector2(48, 48);
            var hit = close.GetComponent<Image>();
            hit.sprite = null;
            hit.color = Color.clear;
            close.GetComponent<Button>().targetGraphic = Face(Fill("Blue button face", close, 5), Color.white, blue);
            close.Find("Label").gameObject.SetActive(false);
            foreach (float angle in new[] { -45f, 45f })
            {
                var stroke = Region("Close stroke", close, .5f, .5f, .5f, .5f);
                stroke.sizeDelta = new Vector2(13, 2.5f);
                stroke.localRotation = Quaternion.Euler(0, 0, angle);
                Face(stroke, Cream);
            }

            var border = Face(Fill("Painted gold and cobalt frame", view.window, -2), Color.white, frame);
            border.type = Image.Type.Sliced;
            border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 7.2f;
            ClassicPopupClearanceAuthoring.ApplyBacking(view);
            return view;
        }

        static void AuthorRankName(ClassicLeaderboards panel, ClassicView view, RectTransform body)
        {
            var scroll = (RectTransform)view.scroll.transform;
            scroll.offsetMin = new Vector2(9, 118);
            scroll.offsetMax = new Vector2(-9, -82);
            RankFlowText("Naming heading", body, "Your stall in the rankings", 27, 20, true, heading);
            RankFlowText("Public enrollment notice", body,
                "Your stall name and lifetime earnings appear on the public leaderboard.", 47, 13);
            panel.nameStatus = RankFlowText("Enrollment status", body, "", 42, 12);

            var footer = Bottom("Naming actions", view.window, 100, 17);
            footer.offsetMin = new Vector2(18, footer.offsetMin.y);
            footer.offsetMax = new Vector2(-18, footer.offsetMax.y);
            panel.nameFooter = footer.gameObject;
            panel.nameButton = RankButton(Top("Name your stall", footer, 48), "LeaderboardName", "", "Name your stall");
            var back = RankButton(Bottom("Back", footer, 48), "Close", "", "Back to Home", secondary:true);
            panel.backLabel = back.GetComponentInChildren<TMP_Text>();
            footer.gameObject.SetActive(false);
            view.scroll.gameObject.SetActive(false);
        }

        static void AuthorRankGrid(ClassicLeaderboards panel, ClassicView view, Sprite[] medals)
        {
            var overview = Fill("All-time standings", view.window);
            overview.offsetMin = new Vector2(18, 16);
            overview.offsetMax = new Vector2(-18, -86);
            var status = Region("Loading offline and error", overview, 0, .5f, 1, .5f);
            status.sizeDelta = new Vector2(0, 142);
            RankCard(status, RankPaper);
            panel.outlineStatus = status.gameObject;
            panel.stateTitle = RankLabel(Top("Status title", status, 27, 24), "Loading rankings…", 19, true, TextAlignmentOptions.Center, font:heading);
            panel.stateCopy = RankLabel(Top("Status detail", status, 40, 48), "", 12, align:TextAlignmentOptions.Center, left:12, right:12);
            var retry = Region("Retry", status, .25f, 0, .75f, 0);
            retry.offsetMin = Vector2.up * 5;
            retry.offsetMax = Vector2.up * 53;
            panel.retry = RankButton(retry, "LeaderboardRetry", "", "Retry");

            var ranked = Fill("Rankings", overview);
            panel.ranked = ranked.gameObject;
            AuthorPersonalRank(panel, ranked);

            var tableArea = Fill("Ranking table area", ranked);
            tableArea.offsetMin = Vector2.up * 45;
            tableArea.offsetMax = Vector2.down * 67;
            AuthorRankTable(panel, tableArea);

            var empty = Region("Empty rankings", tableArea, 0, .5f, 1, .5f);
            empty.sizeDelta = new Vector2(0, 72);
            empty.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            RankCard(empty, RankPaper);
            RankLabel(Top("Empty heading", empty, 25, 10), "No ranked stalls yet", 17, true, TextAlignmentOptions.Center, font:heading);
            RankLabel(Top("Empty details", empty, 24, 34), "Earn and sync to get ranked.", 12, align:TextAlignmentOptions.Center);
            panel.emptyState = empty.gameObject;

            var footer = Bottom("Score sync", ranked, 42);
            panel.syncNote = RankLabel(Fill("Sync note", footer), "Offline earnings count when synced.", 11,
                align:TextAlignmentOptions.Bottom).gameObject;
            var stale = Fill("Cached result status", footer);
            panel.staleState = stale.gameObject;
            RankLabel(Region("Cached result", stale, 0, 0, .68f, 1), "Showing last synced scores.", 11);
            panel.staleRetry = RankButton(Region("Retry", stale, .70f, 0, 1, 1), "LeaderboardRetry", "", "Retry", secondary:true);
            AuthorPodiumLayout(panel, ranked, medals);
            ranked.gameObject.SetActive(false);
        }

        static void AuthorPodiumLayout(ClassicLeaderboards panel, RectTransform ranked, Sprite[] medals)
        {
            var overview = (RectTransform)ranked.parent;
            Undo.RecordObject(overview, "Fit the leaderboard content");
            overview.offsetMax = new Vector2(-18, -80);
            var personal = (RectTransform)ranked.Find("Pinned personal rank");
            var tableArea = (RectTransform)ranked.Find("Ranking table area");
            if (!personal || !tableArea || !panel.tableSize || !panel.list)
                throw new InvalidOperationException("Saved personal rank and standings are required.");

            var content = Fill("Standings body", ranked);
            content.offsetMin = Vector2.up * 44;
            var stack = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
            stack.spacing = 7;
            stack.childControlWidth = stack.childControlHeight = stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            AuthorPodium(panel, content, medals);
            Undo.SetTransformParent(personal, content, "Place personal rank below the podium");
            SetRankHeight(personal, 44);
            FitPersonalRankDetail(personal.Find("Your rank label") as RectTransform, 2, 18);
            FitPersonalRankDetail(panel.ownRank.rectTransform, 17, 23);
            FitPersonalRankDetail(personal.Find("Rank divider") as RectTransform, 6, 32);

            Undo.SetTransformParent(tableArea, content, "Place the full table below personal rank");
            var tableAreaSize = Undo.AddComponent<LayoutElement>(tableArea.gameObject);
            tableAreaSize.minHeight = ClassicLeaderboards.TableHeaderHeight + ClassicLeaderboards.BoardRowHeight;
            tableAreaSize.flexibleHeight = 1;
            var table = panel.tableSize.transform;
            Undo.RecordObject(panel.tableSize, "Fit the rankings list");
            panel.tableSize.minHeight = ClassicLeaderboards.TableHeaderHeight;
            var headings = (RectTransform)table.Find("Ranking columns");
            Undo.RecordObject(headings, "Fit table headings to the podium layout");
            headings.sizeDelta = new Vector2(headings.sizeDelta.x, ClassicLeaderboards.TableHeaderHeight - 1);
            var scroll = (RectTransform)panel.list.transform;
            Undo.RecordObject(scroll, "Fit the rankings viewport");
            scroll.offsetMax = new Vector2(scroll.offsetMax.x, -ClassicLeaderboards.TableHeaderHeight);
            foreach (var row in panel.rows)
                SetRankHeight((RectTransform)row.root.transform, ClassicLeaderboards.BoardRowHeight);
        }

        static void SetRankHeight(RectTransform section, float height)
        {
            var sizing = section.GetComponent<LayoutElement>();
            if (!sizing) sizing = Undo.AddComponent<LayoutElement>(section.gameObject);
            Undo.RecordObjects(new UnityEngine.Object[] { section, sizing }, "Set leaderboard row height");
            sizing.minHeight = sizing.preferredHeight = height;
            section.sizeDelta = new Vector2(section.sizeDelta.x, height);
        }

        static void FitPersonalRankDetail(RectTransform detail, float top, float height)
        {
            Undo.RecordObject(detail, "Fit personal rank details");
            detail.anchoredPosition = new Vector2(detail.anchoredPosition.x, -top);
            detail.sizeDelta = new Vector2(detail.sizeDelta.x, height);
        }

        static void AuthorPodium(ClassicLeaderboards panel, RectTransform parent, Sprite[] medals)
        {
            var podium = New("Podium", parent);
            Height(podium, 82);
            var row = Undo.AddComponent<HorizontalLayoutGroup>(podium.gameObject);
            row.spacing = 4;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = row.childForceExpandHeight = true;
            row.childForceExpandWidth = false;
            panel.podium = podium.gameObject;
            panel.podiumMedals = medals;
            panel.podiumCards = new ClassicLeaderboardPodiumCard[medals.Length];
            for (int i = 0; i < medals.Length; i++)
            {
                var card = New("Podium slot " + (i + 1), podium);
                var size = Undo.AddComponent<LayoutElement>(card.gameObject);
                size.minWidth = 62;
                size.preferredWidth = 100;
                var plaque = Picture("", Fill("Painted plaque", card), medals[i], contain:false);
                var place = RankLabel(Region("Place", card, .32f, .63f, .68f, .99f), "", 18, true, TextAlignmentOptions.Center, font:heading);
                var stall = RankLabel(Region("Stall", card, .10f, .33f, .90f, .58f), "", 13, true, TextAlignmentOptions.Center, font:heading);
                var score = RankLabel(Region("Lifetime earnings", card, .10f, .07f, .90f, .30f), "", 14, true, TextAlignmentOptions.Center);
                score.color = RankGold;
                FitRankLine(place, 14, 18);
                FitRankLine(stall, 11, 13);
                FitRankLine(score, 10, 14);
                panel.podiumCards[i] = new ClassicLeaderboardPodiumCard
                {
                    root = card.gameObject, plaque = plaque, rank = place, stall = stall, score = score
                };
            }
            podium.gameObject.SetActive(false);
        }

        static Sprite[] ImportPodiumPlaques()
        {
            const string path = Local + "Leaderboards/podium-plaques.png";
            var names = new[] { "gold", "silver", "bronze" };
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            if (names.All(sprites.ContainsKey)) return names.Select(name => sprites[name]).ToArray();

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("The leaderboard podium artwork is missing.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != 2172 || height != 724) throw new InvalidOperationException("Unexpected podium sprite-sheet dimensions.");
#pragma warning disable 0618
            importer.spritesheet = names.Select((name, i) => new SpriteMetaData
            {
                name = name, rect = new Rect(24 + 724 * i, 86, 676, 567)
            }).ToArray();
#pragma warning restore 0618
            importer.SaveAndReimport();
            sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            return names.Select(name => sprites[name]).ToArray();
        }

        static void AuthorPersonalRank(ClassicLeaderboards panel, RectTransform ranked)
        {
            var own = Top("Pinned personal rank", ranked, 57);
            RankCard(own, RankBlue);
            Face(Fixed("Rank divider", own, 91, 9, 1, 39), new Color32(159, 179, 189, 255));
            RankLabel(Fixed("Your rank label", own, 6, 7, 80, 17), "Your rank", 11, true, TextAlignmentOptions.Center).color = RankGold;
            panel.ownRank = RankLabel(Fixed("Your rank", own, 6, 23, 80, 26), "", 21, true, TextAlignmentOptions.Center, font:heading);
            panel.ownRank.color = Cream;
            FitRankLine(panel.ownRank, 12, 21);

            var ownName = Region("Your stall", own, 0, 0, .68f, 1);
            ownName.offsetMin = new Vector2(102, 0);
            panel.ownName = RankLabel(ownName, "", 16, true);
            panel.ownName.color = Cream;
            FitRankLine(panel.ownName, 13, 16);

            panel.ownScore = RankLabel(Region("Your earnings", own, .68f, 0, 1, 1), "₹0", 17, true,
                TextAlignmentOptions.MidlineRight, right:10);
            panel.ownScore.color = RankGold;
            FitRankLine(panel.ownScore, 11, 17);
        }

        static void AuthorRankTable(ClassicLeaderboards panel, RectTransform host)
        {
            var flow = host.gameObject.AddComponent<VerticalLayoutGroup>();
            flow.childControlHeight = flow.childControlWidth = flow.childForceExpandWidth = true;
            flow.childForceExpandHeight = false;
            var table = New("Top 50 standings", host);
            panel.tableSize = table.gameObject.AddComponent<LayoutElement>();
            panel.tableSize.minHeight = ClassicLeaderboards.TableHeaderHeight;
            RankCard(table, RankPaper);
            var headings = Top("Ranking columns", table, ClassicLeaderboards.TableHeaderHeight - 1, 1);
            headings.offsetMin += Vector2.right;
            headings.offsetMax -= Vector2.right;
            Face(headings, RankGold, rounded);
            PlaceColumns(headings, "Rank", "Stall", "Earnings", true);

            var listRect = Fill("Ranking list", table);
            listRect.offsetMin = Vector2.right * 2;
            listRect.offsetMax = new Vector2(-2, -ClassicLeaderboards.TableHeaderHeight);
            panel.list = Scroll(listRect, out var entries);
            var entriesFlow = entries.GetComponent<VerticalLayoutGroup>();
            entriesFlow.padding = new RectOffset(0, 5, 0, 0);
            entriesFlow.spacing = 0;
            panel.rows = new ClassicLeaderboardRow[50];
            for (int i = 0; i < panel.rows.Length; i++)
            {
                var row = New("Rank row " + (i + 1).ToString("00"), entries);
                Height(row, ClassicLeaderboards.BoardRowHeight);
                if (i % 2 != 0) Face(row, new Color32(248, 233, 203, 255));
                var highlight = Fill("Your stall highlight", row);
                Face(highlight, RankPaleBlue);
                var accent = Region("Cobalt accent", highlight, 0, 0, 0, 1);
                accent.offsetMax = Vector2.right * 3;
                Face(accent, RankBlue);
                Face(Bottom("Row rule", row, .65f), RankLine);
                panel.rows[i] = PlaceColumns(row, "", "", "", false);
                panel.rows[i].ownHighlight = highlight.gameObject;
                highlight.gameObject.SetActive(false);
                row.gameObject.SetActive(false);
            }
        }

        static ClassicLeaderboardRow PlaceColumns(RectTransform row, string rank, string name, string amount, bool headings)
        {
            var a = Region("Rank", row, 0, 0, 0, 1);
            a.offsetMin = new Vector2(6, 0);
            a.offsetMax = new Vector2(49, 0);
            var b = Region("Stall", row, 0, 0, .67f, 1);
            b.offsetMin = new Vector2(52, 0);
            b.offsetMax = new Vector2(-6, 0);
            var c = Region("Earnings", row, .67f, 0, 1, 1);
            c.offsetMax = new Vector2(headings ? -14 : -8, 0);
            var result = new ClassicLeaderboardRow
            {
                root = row.gameObject,
                rank = RankLabel(a, rank, headings ? 11 : 14, true, TextAlignmentOptions.Center),
                stall = RankLabel(b, name, headings ? 11 : 14, headings),
                score = RankLabel(c, amount, headings ? 11 : 14, true, TextAlignmentOptions.MidlineRight)
            };
            result.stall.textWrappingMode = TextWrappingModes.NoWrap;
            if (!headings) FitRankLine(result.score, 10, 14);
            return result;
        }

        static void FitRankLine(TMP_Text label, float minimum, float maximum)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = minimum;
            label.fontSizeMax = maximum;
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
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float left = 0, float right = 0,
            TMP_FontAsset font = null)
        {
            var label = Label("", rect, copy, size, heavy, size <= 11 ? RankMuted : RankInk, align, font);
            label.margin = new Vector4(left, 0, right, 0);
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
