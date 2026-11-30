using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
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
        const string Evidence = ".utmp/LeaderboardUnityQA";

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
                Check(ranks && ranks.rows.Length == 50 && ui.dialogs.Count(view => view.route == ClassicLeaderboards.Route) == 1,
                    "Shared leaderboard route and fifty rows are serialized in Main");
                var window = ui.dialogs.Single(view => view.route == ClassicLeaderboards.Route).window;
                Check(!ui.dialogs.Any(view => view.route == "LeaderboardLeave") &&
                    !window.GetComponentsInChildren<ClassicControl>(true).Any(control => control.action == "LeaderboardAskLeave"),
                    "The saved scene has no leave action or confirmation dialog");
                if (ui.Engine.GrandFinaleIntroPending || ui.CurrentDialog == ClassicGrandFinale.IntroRoute)
                {
                    await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute, "Finale intro");
                    ui.Close();
                    await Until(() => ui.CurrentDialog == "", "Finale intro closes");
                }
                ui.Open("TutorialHelp");
                ui.Handle("TutorialSkip", "");
                await Until(() => ui.CurrentDialog == "Naming", "post-tutorial naming");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "Later returns to Home");
                await Capture("home-before-prestige-360x540");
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
                Check(ui.driver.Command(engine =>
                {
                    engine.State.eligibleEarnings = engine.State.target;
                    engine.State.lifetimeEarnings = engine.State.target;
                    return engine.Save();
                }), "The first prestige target is saved in the disposable stall");
                ui.SetTab("Player");
                ui.Open("Prestige");
                ui.Handle("Prestige", "");
                Check(ui.Engine.State.completedPrestiges.Value == 1 && ui.CurrentTab == "Home", "The normal first prestige action commits the unlock and returns Home");
                await Until(() => ranks.home.gameObject.activeInHierarchy && ranks.statistics.gameObject.activeSelf, "both shortcuts appear at first prestige");
                await Capture("home-after-prestige-360x540");
                Click(ranks.home);
                await Until(() => ranks.stateTitle.text == "You’re offline", "first prestige unlocks Ranks while offline");
                Check(connection.creations == 0 && !ranks.nameFooter.activeInHierarchy, "Offline unlock queues enrollment without a Join button");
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
                ranks.UseFixture(connection, ui.driver.GuestProfileRoot);
                await Until(() => ranks.rows[0].root.activeInHierarchy, "weekly shows saved rows");
                Check(connection.creations == 1 && connection.membership == pending.membership && pending.initialScore > Amount.Zero &&
                    connection.name == "Festival Lane" && connection.score.CompareTo(pending.initialScore) == 0,
                    "Enrollment resumes automatically with the saved identity, membership, stall name and score");
                Check(ranks.ownRank.text.Contains("#56") && ranks.rows[0].rank.text == "1" && ranks.rows[1].rank.text == "1" &&
                    ranks.rows[49].root.activeInHierarchy && ranks.leadersText.text.Contains("Paper Lantern"),
                    "Weekly shows tied positions, previous winners and a pinned rank outside the top 50");
                await Capture("weekly-360x540");

                var compactWindow = Measure(window, ui);
                var pendingRead = connection.HoldNextRead();
                Click(ranks.tabs[1]);
                await Until(() => ranks.stateTitle.text == "Loading rankings…" && ranks.outlineStatus.activeInHierarchy && ranks.FixtureSession.Busy, "uncached monthly board shows loading");
                Check(Measure(window, ui) == compactWindow, "Compact frame and tab bounds are stable during loading");
                await Capture("loading-360x540");
                pendingRead.SetResult(true);
                await Until(() => ranks.emptyState.activeInHierarchy, "monthly empty");
                Check(Measure(window, ui) == compactWindow, "Compact frame and tab bounds are stable on an empty result");
                Check(ranks.ownRank.text.Contains("Unranked"), "Monthly supports an empty result and unranked stall");
                await Capture("empty-360x540");
                if (!Application.isBatchMode) ClassicImportQA.Viewport(390, 844);
                await Capture("empty-390x844");
                var tallWindow = Measure(window, ui);
                pendingRead = connection.HoldNextRead();
                Click(ranks.tabs[2]);
                await Until(() => ranks.stateTitle.text == "Loading rankings…" && ranks.outlineStatus.activeInHierarchy && ranks.FixtureSession.Busy, "uncached All-Time shows loading");
                Check(Measure(window, ui) == tallWindow, "Tall frame and tab bounds are stable during loading");
                await Capture("loading-390x844");
                pendingRead.SetResult(true);
                await Until(() => connection.lastBoard == "allTime" && ranks.ranked.activeInHierarchy, "all-time loads");
                Check(!ranks.records.activeInHierarchy && ranks.ownScore.text == "₹" + pending.initialScore,
                    "All-Time displays saved lifetime earnings without timed records");
                Check(Measure(window, ui) == tallWindow, "Tall frame and tab bounds are stable on a populated result");
                await Capture("all-time-390x844");

                Click(ranks.tabs[0]);
                await Until(() => connection.lastBoard == "weekly" && !ranks.FixtureSession.Busy, "weekly resumes");
                await Capture("weekly-390x844");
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

        static void Click(Button button)
        {
            Check(button.gameObject.activeInHierarchy && button.IsInteractable(), button.name + " accepts input");
            button.onClick.Invoke();
        }

        static (Rect frame, Rect tab, Vector3 tabPosition) Measure(RectTransform window, ClassicUI ui)
        {
            ui.GetComponent<ClassicLayout>().Apply();
            Canvas.ForceUpdateCanvases();
            var tab = (RectTransform)ui.leaderboards.tabs[0].transform;
            return (window.rect, tab.rect, tab.anchoredPosition3D);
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
            public int creations, syncs, leaves;
            public string membership, name, lastBoard;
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
                        lastBoard = ((LeaderboardReadRequest)request).board;
                        return Reply(lastBoard);
                }
            }

            LeaderboardReply Reply(string period)
            {
                bool monthly = period == "monthly", lifetime = period == "allTime";
                var india = TimeSpan.FromMinutes(330);
                var now = new DateTimeOffset(2026, 11, 28, 12, 0, 0, india).ToUnixTimeMilliseconds();
                var ends = new DateTimeOffset(2026, monthly ? 12 : 11, monthly ? 1 : 30, 0, 0, 0, india).ToUnixTimeMilliseconds();
                return new LeaderboardReply
                {
                    board = period, serverNow = now, endsAt = lifetime ? 0 : ends,
                    own = new LeaderboardRow { rank = monthly ? 0 : 56, name = name, score = monthly ? 0 : score, own = true },
                    rows = monthly ? Array.Empty<LeaderboardRow>() : Enumerable.Range(1, 50).Select(number => new LeaderboardRow
                    { rank = number == 2 ? 1 : number, name = "Festival Stall " + number, score = 80000 - Math.Max(number, 2) * 100 }).ToArray(),
                    bestWeekly = 14500,
                    previousLeaders = monthly || lifetime ? Array.Empty<LeaderboardRow>() : new[]
                    {
                        new LeaderboardRow { rank = 1, name = "Paper Lantern", score = 67900 },
                        new LeaderboardRow { rank = 1, name = "Marigold House", score = 67900 }
                    }
                };
            }
        }
    }
}
