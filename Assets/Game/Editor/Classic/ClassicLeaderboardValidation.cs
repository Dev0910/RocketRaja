using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicLeaderboardValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Running = "RocketRaja.LeaderboardQA";
        const string Evidence = ".utmp/remove-contextual-tips/UnityQA";

        static ClassicLeaderboardValidation() => EditorApplication.playModeStateChanged += ModeChanged;

        public static void RunBatch()
        {
            SessionState.SetBool(Running + ".exitOnCompletion", true);
            SessionState.SetInt(Running + ".exitCode", 1);
            Run();
        }

        [MenuItem("Rocket Raja/Classic/Validate Leaderboards")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Evidence);
            SessionState.SetString(Running + ".previous", SessionState.GetString(Profile, ""));
            SessionState.SetString(Profile, Path.Combine(Path.GetTempPath(), "RocketRaja-RanksQA-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Running, true);
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            if (!Application.isBatchMode) ClassicImportQA.Viewport(360, 540);
            EditorApplication.EnterPlaymode();
        }

        static void ModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) Validate();
            if (change != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Running, false);
            SessionState.SetString(Profile, SessionState.GetString(Running + ".previous", ""));
            if (SessionState.GetBool(Running + ".exitOnCompletion", false))
            {
                SessionState.SetBool(Running + ".exitOnCompletion", false);
                EditorApplication.Exit(SessionState.GetInt(Running + ".exitCode", 1));
            }
        }

        static async void Validate()
        {
            try
            {
                ClassicUI ui = null;
                await Until(() =>
                {
                    ui = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()?.ui;
                    return ui && ui.application.Ready;
                }, "Bootstrap → Main");
                var ranks = ui.leaderboards;
                Check(!ui.dialogs.Any(view => view.route == "Guidance") &&
                    !ui.GetComponentsInChildren<ClassicControl>(true).Any(control =>
                        control.action == "Tip" || control.action == "LearnTip" ||
                        control.action == "Info" || control.action == "OfflineInfo"),
                    "The saved game has no contextual tip popup or entry points");
                Check(ranks && ranks.rows.Length == 50 && ui.dialogs.Count(view => view.route == ClassicLeaderboards.Route) == 1,
                    "Shared leaderboard route and fifty rows are serialized in Main");
                Check(ranks.podium && ranks.podiumCards.Length == 3 &&
                    ranks.podiumMedals.Select(sprite => sprite.name).SequenceEqual(new[] { "gold", "silver", "bronze" }),
                    "The saved podium has three live cards and the ordered medal artwork");
                var window = ui.dialogs.Single(view => view.route == ClassicLeaderboards.Route).window;
                Check(!ui.dialogs.Any(view => view.route == "LeaderboardLeave") &&
                    !window.GetComponentsInChildren<ClassicControl>(true).Any(control =>
                        control.action == "LeaderboardAskLeave" || control.action == "LeaderboardPeriod"),
                    "The saved scene has no period switch or leave action");
                var paper = window.Find("Inset parchment").GetComponent<Image>();
                Check(window.GetComponent<Image>().color.a == 0 && window.GetComponent<Image>().raycastTarget &&
                    !paper.raycastTarget && paper.rectTransform.offsetMin == Vector2.one * 4 &&
                    paper.rectTransform.offsetMax == Vector2.one * -4,
                    "The leaderboard uses the inset popup parchment and retains its window hit target");
                if (ui.Engine.GrandFinaleIntroPending || ui.CurrentDialog == ClassicGrandFinale.IntroRoute)
                {
                    await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute, "Finale intro");
                    ui.Close();
                    await Until(() => ui.CurrentDialog == "", "Finale intro closes");
                }
                Check(ui.driver.Command(engine => engine.SkipTutorial()), "Skip onboarding in the isolated leaderboard fixture");
                await Until(() => ui.CurrentDialog == "Naming", "post-tutorial naming");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Later returns to Home");
                var quantity = ui.textBindings.Single(binding => binding.key == "quantity").text;
                ui.SetTab("Products");
                string previousQuantity = quantity.text;
                ui.Handle("Quantity", "products");
                Check(ui.CurrentDialog == "" && quantity.text != previousQuantity,
                    "Products still changes the purchase quantity directly");
                ui.SetTab("Home");
                ui.Open("Help");
                Check(ui.CurrentDialog == "Help", "Manual How to play still opens");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Manual help closes to Home");
                ValidateHudShortcuts(ui, ranks, unlocked: false);
                await Capture("home-before-prestige-360x540");
                Click(ui.GetComponent<ClassicLayout>().world.Find("Settings").GetComponent<Button>());
                Check(ui.CurrentDialog == "Settings", "The centered Settings shortcut opens the saved popup");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Settings returns to Home");
                Click(ui.dailyLogin.entry.GetComponent<Button>());
                Check(ui.CurrentDialog == ClassicDailyLogin.Route, "Daily Login still opens from its new Home position");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Calendar returns to Home");
                Check(ui.driver.TapGameplaySurface() && ui.driver.Command(engine => engine.Save()) && ui.Engine.State.lifetimeEarnings > Amount.Zero,
                    "The disposable stall has durably saved earnings before enrollment");

                var connection = new Connection();
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                Check(ui.driver.Command(e => e.SetStoreName("Festival Lane")), "The stall already has a saved name before prestige");
                Check(!ranks.home.gameObject.activeSelf && !ranks.statistics.gameObject.activeSelf && connection.creations == 0,
                    "The Home and Statistics shortcuts are hidden before first prestige, even with a name saved");
                foreach (var tab in new[] { "Player", "Products", "Legacy", "Shop" })
                {
                    ui.SetTab(tab);
                    Check(!ranks.home.gameObject.activeInHierarchy, "Ranks stays hidden before prestige on " + tab);
                }
                ui.SetTab("Home");
                ui.Handle("LeaderboardOpen", "Home");
                ui.Open(ClassicLeaderboards.Route);
                Check(ui.CurrentDialog == "", "Direct navigation cannot open rankings before first prestige");
                ui.Open("Statistics");
                ui.Handle("LeaderboardOpen", "Statistics");
                Check(ui.CurrentDialog == "Statistics" && !ranks.statistics.gameObject.activeInHierarchy,
                    "Statistics stays visible without a leaderboard shortcut before first prestige");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Statistics closes to Home");

                connection.online = false;
                connection.failJoin = true;
                bool savedPrestigeTarget = ui.driver.Command(engine =>
                {
                    engine.State.eligibleEarnings = engine.State.target;
                    engine.State.lifetimeEarnings = engine.State.target;
                    return engine.Save();
                });
                var saveIssue = ui.driver.Session.LastSaveException?.Message;
                Check(savedPrestigeTarget, "The first prestige target is saved in the disposable stall" +
                    (saveIssue == null ? "" : " (" + saveIssue + ")"));
                ui.SetTab("Player");
                ui.Open("Prestige");
                ui.Handle("Prestige", "");
                Check(ui.Engine.State.completedPrestiges.Value == 1 && ui.CurrentTab == "Home", "The normal first prestige action commits the unlock and returns Home");
                await Until(() => ranks.home.gameObject.activeInHierarchy && ranks.statistics.gameObject.activeSelf, "both shortcuts appear at first prestige");
                ValidateHudShortcuts(ui, ranks, unlocked: true);
                await Capture("home-after-prestige-360x540");
                Click(ranks.home);
                await Until(() => ranks.stateTitle.text == "You’re offline", "first prestige unlocks Ranks while offline");
                Check(connection.creations == 0 && !ranks.nameFooter.activeInHierarchy, "Offline unlock queues enrollment without a Join button");
                var compactWindow = Measure(window, ui);
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "background enrollment can run outside the popup");
                Check(EventSystem.current.currentSelectedGameObject == ranks.home.gameObject, "Home focus returns to Ranks after closing the popup");

                connection.online = true;
                await Until(() => ranks.FixtureSession.Error == "service-unavailable" && !ranks.FixtureSession.Busy, "automatic enrollment after reconnection");
                var pending = ranks.FixtureSession.Enrollment;
                Check(pending.phase == LeaderboardPhase.Joining && File.Exists(Path.Combine(ui.driver.GuestProfileRoot, "leaderboard-qa.json")),
                    "Automatic enrollment saves the membership before an uncertain request");
                Click(ranks.home);
                Check(ranks.retry.gameObject.activeInHierarchy && !ranks.nameFooter.activeInHierarchy,
                    "A failed automatic attempt offers Retry");
                connection.rowCount = 2;
                var pendingRead = connection.HoldNextRead();
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                await Until(() => ranks.stateTitle.text == "Loading rankings…" && ranks.outlineStatus.activeInHierarchy && ranks.FixtureSession.Busy,
                    "uncached All-Time loads after enrolling");
                Check(Measure(window, ui) == compactWindow, "Compact frame stays fixed after offline enrollment and while loading");
                await Capture("loading-360x540");
                pendingRead.SetResult(true);
                await Until(() => ranks.rows[0].root.activeInHierarchy, "All-Time shows saved rows");
                Check(connection.creations == 1 && connection.membership == pending.membership && pending.initialScore > Amount.Zero &&
                    connection.name == "Festival Lane" && connection.score.CompareTo(pending.initialScore) == 0,
                    "Enrollment resumes automatically with the saved identity, membership, stall name and score");
                Check(ranks.ownRank.text == "#1" && ranks.ownScore.text == "₹" + pending.initialScore &&
                    ranks.rows[0].ownHighlight.activeInHierarchy && ranks.rows[1].rank.text == "1" && !ranks.rows[2].root.activeInHierarchy,
                    "All-Time shows lifetime earnings, shared first place and the player's highlighted row");
                Check(Measure(window, ui) == compactWindow, "Compact frame stays fixed when the first scores arrive");
                Check(ranks.podiumCards[0].rank.text == "1" && ranks.podiumCards[1].rank.text == "1" &&
                    ranks.podiumCards[0].plaque.sprite == ranks.podiumMedals[0] &&
                    ranks.podiumCards[1].plaque.sprite == ranks.podiumMedals[0] &&
                    !ranks.podiumCards[2].root.activeInHierarchy,
                    "Two tied stalls both receive first-place medals and the unused card is hidden");
                var table = (RectTransform)ranks.tableSize.transform;
                Check(Mathf.Abs(table.rect.height - (ClassicLeaderboards.TableHeaderHeight + 2 * ClassicLeaderboards.BoardRowHeight)) < .01f,
                    "A two-row board draws only its own rows");
                await Capture("two-ranks-360x540");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "short All-Time board closes");

                if (!Application.isBatchMode) ClassicImportQA.Viewport(390, 844);
                connection.rowCount = 0;
                pendingRead = connection.HoldNextRead();
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                Click(ranks.home);
                await Until(() => ranks.stateTitle.text == "Loading rankings…" && ranks.outlineStatus.activeInHierarchy && ranks.FixtureSession.Busy,
                    "All-Time loading on a tall phone");
                await Capture("loading-390x844");
                var tallWindow = Measure(window, ui);
                pendingRead.SetResult(true);
                await Until(() => ranks.emptyState.activeInHierarchy, "empty All-Time board");
                Check(Measure(window, ui) == tallWindow && ranks.ownRank.text == "Unranked",
                    "Tall frame stays fixed in the empty state and shows an unranked stall");
                Check(((RectTransform)ranks.emptyState.transform).rect.height >= 72 &&
                    !ranks.tableSize.gameObject.activeInHierarchy && !ranks.podium.activeInHierarchy,
                    "The empty message has its own card and hides the podium and table");
                await Capture("empty-390x844");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "empty board closes");

                connection.rowCount = 4;
                Click(ranks.home);
                await Until(() => ranks.rows[3].root.activeInHierarchy, "four-stall podium and standings");
                Check(Measure(window, ui) == tallWindow, "The populated podium keeps the loading frame size");
                for (int i = 0; i < ranks.podiumCards.Length; i++)
                {
                    var card = ranks.podiumCards[i];
                    var match = ranks.rows[i];
                    Check(card.root.activeInHierarchy && card.plaque.sprite == ranks.podiumMedals[i] &&
                        card.rank.text == match.rank.text && card.stall.text == match.stall.text && card.score.text == match.score.text &&
                        HasVisibleGlyphs(card.rank) && HasVisibleGlyphs(card.stall) && HasVisibleGlyphs(card.score),
                        "Podium place " + (i + 1) + " matches the complete standings table");
                }
                Check(ranks.ownRank.text == "#4" && ranks.ownName.text == "Festival Lane" &&
                    ranks.ownScore.text == "₹63.4K" && ranks.rows[3].ownHighlight.activeInHierarchy &&
                    HasVisibleGlyphs(ranks.ownRank.transform.parent.Find("Your rank label").GetComponent<TMP_Text>()),
                    "The player remains pinned below the three medals and highlighted as the fourth row");
                var lastVisible = (RectTransform)ranks.rows[3].root.transform;
                Vector2 rowBottom = ranks.list.viewport.InverseTransformPoint(lastVisible.TransformPoint(lastVisible.rect.min));
                Check(rowBottom.y >= ranks.list.viewport.rect.yMin - .5f, "All four standings rows are visible under the podium");
                await Capture("festival-podium-390x844");
                if (!Application.isBatchMode)
                {
                    ClassicImportQA.Viewport(360, 540);
                    await Capture("festival-podium-360x540");
                    ClassicImportQA.Viewport(390, 844);
                }
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "podium preview closes");
                ValidateHudShortcuts(ui, ranks, unlocked: true);
                await Capture("home-hud-390x844");

                connection.rowCount = 50;
                foreach (var tab in new[] { "Player", "Products", "Legacy", "Shop" })
                {
                    Click(ui.navigation[Array.IndexOf(new[] { "Player", "Products", "Legacy", "Shop" }, tab)]);
                    Check(ui.CurrentTab == tab && ranks.home.gameObject.activeInHierarchy, "Ranks stays visible after prestige on " + tab);
                    Check(Hits(ranks.home), "The shared Ranks button gets the tap on " + tab);
                    Click(ranks.home);
                    Check(ui.CurrentDialog == ClassicLeaderboards.Route, "Ranks opens from " + tab);
                    await Until(() => ranks.rows[49].root.activeInHierarchy, "All-Time list loads from " + tab);
                    Check(Measure(window, ui) == tallWindow, "Tall frame stays fixed when the list fills");
                    if (tab == "Products") await Capture("all-time-390x844");
                    var close = window.Find("Header/Close").GetComponent<Button>();
                    Check(Hits(close), "The inset Close button gets the tap");
                    Click(close);
                    await Until(() => ui.CurrentDialog == "", "Ranks closes back to " + tab);
                    Check(ui.CurrentTab == tab && EventSystem.current.currentSelectedGameObject == ranks.home.gameObject,
                        "Closing Ranks preserves the underlying tab and focus on " + tab);
                }
                Check(ranks.ownRank.text == "#56", "A rank outside the top 50 stays pinned");
                Click(ranks.home);
                await Until(() => !ranks.FixtureSession.Busy, "full board settles");
                Canvas.ForceUpdateCanvases();
                ranks.list.verticalNormalizedPosition = 0;
                var lastRow = (RectTransform)ranks.rows[49].root.transform;
                Vector2 lastCenter = ranks.list.viewport.InverseTransformPoint(lastRow.TransformPoint(lastRow.rect.center));
                Check(ranks.list.viewport.rect.Contains(lastCenter), "Scrolling reaches the final rank");
                ranks.list.verticalNormalizedPosition = 1;
                connection.online = false;
                await Until(() => ranks.staleState.activeInHierarchy, "cached rankings when offline");
                await Capture("stale-390x844");
                connection.online = true;
                connection.failRead = true;
                await Until(() => ranks.staleState.activeInHierarchy && ranks.staleRetry.interactable && !ranks.FixtureSession.Busy && connection.readFailed,
                    "stale after server error");
                Click(ranks.staleRetry);
                await Until(() => !ranks.staleState.activeInHierarchy && !ranks.FixtureSession.Busy, "manual retry recovers");
                Check(connection.syncs > 0 && connection.syncedScore.CompareTo(ui.Engine.State.lifetimeEarnings) == 0,
                    "Reconnect and Retry synchronize saved lifetime earnings");

                var enrollmentPath = Path.Combine(ui.driver.GuestProfileRoot, "leaderboard-qa.json");
                var legacyRemoval = ranks.FixtureSession.Enrollment.At(LeaderboardPhase.Leaving);
                File.WriteAllText(enrollmentPath, JsonUtility.ToJson(legacyRemoval));
                connection.online = false;
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                var oldSyncs = connection.syncs;
                Check(ranks.FixtureSession.Enrollment.phase == LeaderboardPhase.Leaving && connection.leaves == 0,
                    "An earlier pending removal remains saved while offline");
                connection.online = true;
                await Until(() => ranks.FixtureSession.Enrollment.phase == LeaderboardPhase.OptedOut, "previously requested removal completes on reconnect");
                Check(connection.syncs == oldSyncs && connection.leaves == 1 && !ranks.retry.gameObject.activeInHierarchy,
                    "The previous removal completes in the background without uploading scores or prompting the player");
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                await Task.Delay(160);
                Check(connection.leaves == 1 && connection.creations == 1 && !ranks.nameFooter.activeInHierarchy &&
                    ranks.FixtureSession.Enrollment.phase == LeaderboardPhase.OptedOut,
                    "A completed removal from an earlier build stays off the rankings after reload");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Home returns again");

                ui.Open("Statistics");
                Click(ranks.statistics);
                Check(ui.CurrentDialog == ClassicLeaderboards.Route, "Statistics opens the same popup");
                ui.Close();
                await Until(() => ui.CurrentDialog == "Statistics", "Ranks returns to Statistics");
                Check(EventSystem.current.currentSelectedGameObject == ranks.statistics.gameObject, "Statistics focus returns to its leaderboard button");
                File.WriteAllText(enrollmentPath, "{\"phase\":0}");
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                await Task.Delay(160);
                Check(ranks.FixtureSession.Enrollment.phase == LeaderboardPhase.OptedOut && connection.creations == 1,
                    "An existing leave from an earlier app version stays opted out");

                Check(connection.reads > 0 && connection.otherReads == 0, "Every rankings read uses All-Time");
                File.Delete(enrollmentPath);
                connection = new Connection();
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                Check(ui.driver.Command(engine =>
                {
                    engine.State.storeName = "";
                    return engine.Save();
                }), "A prestiged fixture can have deferred its shop name");
                Click(ranks.statistics);
                Check(ranks.nameButton.gameObject.activeInHierarchy && ranks.backLabel.text == "Back to Statistics" && connection.creations == 0,
                    "An unnamed stall asks for a name before entering the public rankings");
                Click(ranks.nameButton);
                Check(ui.CurrentDialog == "Naming", "Rankings use the existing shop name prompt");
                ui.nameInput.text = "Kite Corner";
                ui.Handle("Rename", "");
                await Until(() => ui.CurrentDialog == ClassicLeaderboards.Route && ranks.FixtureSession.Enrollment.phase == LeaderboardPhase.Joined,
                    "a prestiged stall enters after saving its name");
                Check(connection.creations == 1 && connection.name == "Kite Corner", "Saving the name triggers automatic enrollment");
                Debug.Log("PASS Classic leaderboard validation");
                SessionState.SetInt(Running + ".exitCode", 0);
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { EditorApplication.ExitPlaymode(); }
        }

        static void ValidateHudShortcuts(ClassicUI ui, ClassicLeaderboards ranks, bool unlocked)
        {
            var layout = ui.GetComponent<ClassicLayout>();
            layout.Apply();
            Canvas.ForceUpdateCanvases();
            var world = layout.world;
            var settings = world.Find("Settings").GetComponent<Button>();
            var daily = ui.dailyLogin.entry.GetComponent<Button>();
            var cash = ui.textBindings.Single(binding => binding.key == "cash").text;
            var active = unlocked ? new[] { settings, daily, ranks.home } : new[] { settings, daily };
            foreach (var button in active)
            {
                var hit = (RectTransform)button.transform;
                var artwork = hit.Find("Painted shortcut");
                var tile = (RectTransform)artwork.Find("Painted tile");
                var symbol = (RectTransform)tile.Find("Centered symbol");
                Vector2 center = tile.InverseTransformPoint(symbol.TransformPoint(symbol.rect.center));
                Check(hit.rect.size == Vector2.one * 48 && Hits(button) &&
                    Vector2.Distance(center, tile.rect.center) < .05f &&
                    HasVisibleGlyphs(artwork.Find("Shortcut label").GetComponent<TMP_Text>()),
                    "The " + button.name + " symbol is centered with a visible caption and a 48-unit hit box");
            }
            float dailyLeft = LeftInHud(world, (RectTransform)daily.transform);
            Check(RightInHud(world, (RectTransform)settings.transform) < LeftInHud(world, cash.rectTransform) &&
                RightInHud(world, cash.rectTransform) < dailyLeft, "The three shortcuts leave clearance around the cash amount");
            RectTransform rightmost = (RectTransform)(unlocked ? ranks.home.transform : daily.transform);
            Check(Mathf.Abs(world.rect.xMax - RightInHud(world, rightmost) - 8) < .1f &&
                (!unlocked || RightInHud(world, (RectTransform)daily.transform) < LeftInHud(world, rightmost)),
                "Daily fills the outside slot before prestige, and stays left of Ranks when unlocked");
            Check(ui.dailyLogin.readyMarker.activeInHierarchy, "The Daily shortcut still shows its unclaimed-reward indicator");
            string savedText = cash.text;
            try
            {
                cash.text = "₹5.34ae";
                Check(HasVisibleGlyphs(cash), "The full cash value fits between the HUD groups");
            }
            finally
            {
                cash.text = savedText;
                cash.ForceMeshUpdate();
            }
        }

        static float LeftInHud(RectTransform world, RectTransform item) =>
            world.InverseTransformPoint(item.TransformPoint(item.rect.min)).x;

        static float RightInHud(RectTransform world, RectTransform item) =>
            world.InverseTransformPoint(item.TransformPoint(item.rect.max)).x;

        static bool HasVisibleGlyphs(TMP_Text text)
        {
            text.ForceMeshUpdate();
            var info = text.textInfo;
            return info.characterCount > 0 && info.characterInfo.Take(info.characterCount).Count(character => character.isVisible)
                == text.text.Count(character => !char.IsWhiteSpace(character));
        }

        static void Click(Button button)
        {
            Check(button.gameObject.activeInHierarchy && button.IsInteractable(), button.name + " accepts input");
            button.onClick.Invoke();
        }

        static bool Hits(Button button)
        {
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            return results.Count > 0 && results[0].gameObject.transform.IsChildOf(rect);
        }

        static (Rect frame, Rect close, Vector3 closePosition) Measure(RectTransform window, ClassicUI ui)
        {
            ui.GetComponent<ClassicLayout>().Apply();
            Canvas.ForceUpdateCanvases();
            var close = (RectTransform)window.Find("Header/Close");
            return (window.rect, close.rect, close.anchoredPosition3D);
        }

        static async Task Capture(string name)
        {
            if (Application.isBatchMode) return;
            await Task.Delay(500);
            ClassicImportQA.Capture(Path.Combine(Evidence, name + ".png"));
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("PASS ranks “" + message + "”");
        }

        static async Task Until(Func<bool> ready, string description)
        {
            double deadline = EditorApplication.timeSinceStartup + 18;
            while (!ready())
            {
                if (EditorApplication.timeSinceStartup >= deadline) throw new TimeoutException("Waiting for " + description);
                await Task.Delay(30);
            }
        }

        sealed class Connection : ILeaderboardConnection
        {
            public bool online = true, failJoin, failRead, readFailed;
            public int creations, syncs, leaves, reads, otherReads, rowCount = 50;
            public string membership, name;
            public Amount score, syncedScore;
            TaskCompletionSource<bool> nextRead;
            public bool Configured => true;
            public bool Reachable => online;

            public TaskCompletionSource<bool> HoldNextRead() => nextRead = new TaskCompletionSource<bool>();

            public Task<string> IdentityAsync(bool allowCreate)
            {
                if (allowCreate) creations++;
                return Task.FromResult("disposable-qa-uid");
            }

            public async Task<LeaderboardReply> PostAsync(string route, string uid, LeaderboardKey request)
            {
                await Task.Delay(45);
                var serialized = JsonUtility.ToJson(request);
                Check(JsonUtility.FromJson<LeaderboardKey>(serialized).membership == request.membership,
                    route + " request serializes the inherited membership field");
                switch (route)
                {
                    case "join":
                        var join = JsonUtility.FromJson<LeaderboardJoinRequest>(serialized);
                        if (membership != null) Check(membership == join.membership, "Join retry reuses its idempotency key");
                        membership = join.membership;
                        name = join.name;
                        score = join.score;
                        if (failJoin) { failJoin = false; throw new LeaderboardConnectionException("service-unavailable"); }
                        return new LeaderboardReply { joined = true };
                    case "sync":
                        syncs++;
                        syncedScore = JsonUtility.FromJson<LeaderboardSyncRequest>(serialized).score;
                        return new LeaderboardReply { synced = true };
                    case "leave":
                        leaves++;
                        membership = null;
                        return new LeaderboardReply { left = true };
                    default:
                        var hold = nextRead;
                        nextRead = null;
                        if (hold != null) await hold.Task;
                        if (failRead) { failRead = false; readFailed = true; throw new LeaderboardConnectionException("service-unavailable"); }
                        var board = ((LeaderboardReadRequest)request).board;
                        reads++;
                        if (board != "allTime") otherReads++;
                        return Reply(board);
                }
            }

            LeaderboardReply Reply(string board)
            {
                if (rowCount == 4)
                {
                    var entries = new[]
                    {
                        new LeaderboardRow { rank = 1, name = "Marigold Stall", score = 92800 },
                        new LeaderboardRow { rank = 2, name = "Lantern Lane", score = 81600 },
                        new LeaderboardRow { rank = 3, name = "Kite Corner", score = 72500 },
                        new LeaderboardRow { rank = 4, name = name, score = 63400, own = true },
                    };
                    return new LeaderboardReply
                    {
                        board = board, serverNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        own = entries[3], rows = entries, previousLeaders = Array.Empty<LeaderboardRow>()
                    };
                }

                int ownRank = rowCount == 0 ? 0 : rowCount == 2 ? 1 : 56;
                return new LeaderboardReply
                {
                    board = board, serverNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    own = new LeaderboardRow { rank = ownRank, name = name, score = score, own = true },
                    rows = Enumerable.Range(1, rowCount).Select(number => new LeaderboardRow
                    {
                        rank = number == 2 ? 1 : number,
                        name = rowCount == 2 && number == 1 ? name : "Festival Stall " + number,
                        score = rowCount == 2 ? score : 80000 - Math.Max(number, 2) * 100,
                        own = rowCount == 2 && number == 1
                    }).ToArray(),
                    previousLeaders = Array.Empty<LeaderboardRow>()
                };
            }
        }
    }
}
