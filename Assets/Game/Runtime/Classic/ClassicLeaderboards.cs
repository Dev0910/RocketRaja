using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Cloud;
using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [Serializable]
    public sealed class ClassicLeaderboardRow
    {
        public GameObject root;
        public TMP_Text rank, stall, score;
        public GameObject ownHighlight;

        public void Bind(LeaderboardRow row)
        {
            if (row != null)
            {
                rank.text = row.rank.ToString(CultureInfo.InvariantCulture);
                stall.text = row.name;
                score.text = "₹" + row.score;
                ownHighlight.SetActive(row.own);
            }
            root.SetActive(row != null);
        }
    }

    [Serializable]
    public sealed class ClassicLeaderboardPodiumCard
    {
        public GameObject root;
        public Image plaque;
        public TMP_Text rank, stall, score;

        public void Bind(LeaderboardRow row, Sprite[] medals)
        {
            if (row != null)
            {
                plaque.sprite = medals[Mathf.Clamp(row.rank - 1, 0, medals.Length - 1)];
                rank.text = row.rank.ToString(CultureInfo.InvariantCulture);
                stall.text = row.name;
                score.text = "₹" + row.score;
            }
            root.SetActive(row != null);
        }
    }

    public sealed class ClassicLeaderboards : MonoBehaviour
    {
        public const string Route = "Leaderboards";
        public const int WindowHeight = 410;
        public const int BoardRowHeight = 26;
        public const int TableHeaderHeight = 25;
        public ClassicUI ui;
        public Button home, statistics, nameButton, retry, staleRetry;
        public TMP_Text backLabel, nameStatus, stateTitle, stateCopy;
        public TMP_Text ownRank, ownName, ownScore;
        public GameObject nameFooter, outlineStatus, ranked, emptyState, staleState, syncNote;
        public LayoutElement tableSize;
        public ScrollRect list;
        public ClassicLeaderboardRow[] rows;
        public GameObject podium;
        public ClassicLeaderboardPodiumCard[] podiumCards;
        public Sprite[] podiumMedals;

        ClassicView view;
        LeaderboardSession service;
        RedesignLifecycle gameplay;
        string lastRoute, lastName, joinIssue, boardIssue, storageIssue;
        bool readRequested, availableLast, unlockedLast, openedFromStats;
        LeaderboardReply painted;
        internal bool Unlocked => ui && ui.driver.Initialized && !ui.Engine.State.completedPrestiges.IsZero;

#if UNITY_EDITOR
        public void UseFixture(ILeaderboardConnection fixture, string disposableRoot)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(disposableRoot) || ui.driver.GuestProfileRoot != disposableRoot ||
                disposableRoot != UnityEditor.SessionState.GetString("RocketRaja.LocalOnlyQA.Profile", ""))
                throw new InvalidOperationException("Leaderboard fixtures need an isolated Editor profile.");
            Bind(fixture, Path.Combine(disposableRoot, "leaderboard-qa.json"));
        }
        public LeaderboardSession FixtureSession => service;
#endif

        void Bind(ILeaderboardConnection connection, string path)
        {
            Unbind();
            gameplay = ui.driver.Session;
            view ??= ui.dialogs.Single(item => item.route == Route);
            view.preferredHeight = WindowHeight;
            painted = null;
            joinIssue = boardIssue = storageIssue = null;
            try
            {
                var file = path != null ? new LeaderboardEnrollmentFile(path) : null;
                service = new LeaderboardSession(connection, file == null ? new LeaderboardEnrollment() : file.Read(),
                    value => file?.Save(value), () => Time.realtimeSinceStartupAsDouble);
                service.Changed += Paint;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException || error is InvalidDataException)
            {
                storageIssue = "Rankings could not load the saved enrollment.";
            }
            availableLast = false;
            Paint();
        }

        void Unbind()
        {
            if (service == null) return;
            service.Changed -= Paint;
            service.Retire();
            service = null;
        }

        void OnDestroy() => Unbind();
        void OnApplicationPause(bool paused) { if (paused) availableLast = false; }

        void Update()
        {
            bool unlocked = Unlocked;
            if (home.gameObject.activeSelf != unlocked) home.gameObject.SetActive(unlocked);
            if (statistics.gameObject.activeSelf != unlocked) statistics.gameObject.SetActive(unlocked);
            if (!ui || !ui.driver.Initialized) return;
            if (gameplay != ui.driver.Session)
            {
                var connection = ui.driver.IsAccount || ui.driver.IsDisposableGuest
                    ? null : FirebaseLeaderboardConnection.Create();
                string path = null;
                try { if (connection != null) path = FirebaseLeaderboardConnection.EnrollmentPath(); }
                catch (Exception error) when (error is IOException || error is AndroidJavaException) { connection = null; }
                Bind(connection, path);
            }
            var route = ui.CurrentDialog;
            string name = ui.Engine.State.storeName;
            bool eligibilityChanged = unlocked != unlockedLast || name != lastName;
            if (route != lastRoute || eligibilityChanged)
            {
                lastRoute = route;
                unlockedLast = unlocked;
                lastName = name;
                if (eligibilityChanged) joinIssue = null;
                Paint();
            }
            if (service == null) return;
            bool available = service.Reachable && ui.driver.PresentationForeground &&
                ui.driver.Session.CanMutate && !ui.driver.NativeAdPresentation;
            if (available != availableLast)
            {
                availableLast = available;
                if (available)
                {
                    joinIssue = boardIssue = null;
                    service.RequestSync();
                    if (route == Route) readRequested = true;
                }
                Paint();
            }
            if (!available || service.Busy) return;
            var stage = service.Enrollment.phase;
            if (stage == LeaderboardPhase.Leaving && joinIssue == null)
            {
                _ = FinishPendingLeave(service);
                return;
            }
            if (!unlocked) return;
            if (joinIssue == null && (stage == LeaderboardPhase.Joining ||
                stage == LeaderboardPhase.None && GameState.TryStoreName(name, out _)))
            {
                _ = Enroll(service);
                return;
            }
            if (stage != LeaderboardPhase.Joined) return;
            if (service.SyncDue)
            {
                _ = Sync(service);
            }
            else if (readRequested && route == Route)
            {
                readRequested = false;
                _ = Read(service);
            }
        }

        async Task Sync(LeaderboardSession instance)
        {
            var issue = await instance.SyncAsync(ui.driver.SavedLifetimeEarnings);
            if (instance != service) return;
            if (ui.CurrentDialog == Route)
            {
                if (issue == null) readRequested = true;
                else boardIssue = issue;
            }
            Paint();
        }

        async Task Read(LeaderboardSession instance)
        {
            var issue = await instance.ReadAsync(LeaderboardPeriod.AllTime);
            if (instance != service || ui.CurrentDialog != Route) return;
            boardIssue = issue;
            Paint();
        }

        internal void Open(string origin)
        {
            if (!Unlocked) return;
            bool fromStats = origin == "Statistics" && ui.CurrentDialog == "Statistics";
            if (!fromStats && (origin != "Home" || ui.CurrentDialog != "")) return;
            openedFromStats = fromStats;
            boardIssue = null;
            readRequested = true;
            Focus(fromStats ? statistics : home);
            ui.Open(Route);
            Paint();
        }

        internal void OpenNaming()
        {
            if (ui.CurrentDialog != Route || !Unlocked || !nameFooter.activeInHierarchy || service?.Busy == true ||
                GameState.TryStoreName(ui.Engine.State.storeName, out _)) return;
            Focus(nameButton);
            ui.Open("Naming");
        }

        async Task Enroll(LeaderboardSession instance)
        {
            joinIssue = null;
            var issue = await instance.JoinAsync(ui.Engine.State.storeName, ui.driver.SavedLifetimeEarnings);
            if (instance != service) return;
            joinIssue = issue;
            if (issue == null)
            {
                readRequested = true;
            }
            Paint();
        }

        internal void Retry()
        {
            if (ui.CurrentDialog != Route || !Unlocked || service == null || service.Busy) return;
            if (service.Enrollment.phase == LeaderboardPhase.None || service.Enrollment.phase == LeaderboardPhase.Joining)
            {
                joinIssue = null;
                Paint();
            }
            if (service.Enrollment.phase == LeaderboardPhase.Joined)
            {
                boardIssue = null;
                readRequested = true;
                service.RequestSync();
                Paint();
            }
        }

        async Task FinishPendingLeave(LeaderboardSession instance)
        {
            var issue = await instance.FinishPendingLeaveAsync();
            if (instance != service) return;
            joinIssue = issue;
            Paint();
        }

        void Paint()
        {
            if (!Unlocked || view == null || ui.CurrentDialog != Route) return;
            var stage = service?.Enrollment.phase ?? LeaderboardPhase.None;
            bool joined = stage == LeaderboardPhase.Joined;
            bool busy = service?.Busy == true;
            bool setup = stage == LeaderboardPhase.None && !GameState.TryStoreName(ui.Engine.State.storeName, out _);
            var board = joined ? service.Board(LeaderboardPeriod.AllTime) : null;

            nameFooter.SetActive(setup);
            view.scroll.gameObject.SetActive(setup);
            ranked.SetActive(board != null);
            outlineStatus.SetActive(!setup && board == null);
            if (setup)
            {
                backLabel.text = "Back to " + (openedFromStats ? "Statistics" : ui.CurrentTab);
                nameButton.interactable = !busy;
                nameStatus.text = storageIssue ?? "Your stall enters automatically once you save a name.";
                return;
            }

            if (board != null)
            {
                bool stale = !service.Reachable || boardIssue != null;
                staleState.SetActive(stale);
                syncNote.SetActive(!stale);
                staleRetry.interactable = !busy && service.Reachable;
                if (board != painted) PaintBoard(board);
            }
            else if (stage == LeaderboardPhase.OptedOut)
                ShowStatus("This stall is off the rankings", "");
            else if (stage == LeaderboardPhase.Leaving)
                ShowStatus("Updating rankings…", "Your stall’s removal will finish when the service is available.");
            else if (service?.Configured != true)
                ShowStatus("Rankings are unavailable", storageIssue ?? Copy("unconfigured"));
            else if (!service.Reachable)
                ShowStatus("You’re offline", joined ? "Your stall can keep earning. Scores update when you reconnect." :
                    "Your stall will enter the rankings when you reconnect.");
            else if (!joined)
            {
                if (joinIssue == null) ShowStatus("Entering the rankings…", "");
                else ShowStatus("Couldn’t enter the rankings", Copy(joinIssue), canRetry: true);
            }
            else if (boardIssue == null) ShowStatus("Loading rankings…", "");
            else ShowStatus("Couldn’t load rankings", Copy(boardIssue), canRetry: true);
        }

        void ShowStatus(string title, string details, bool canRetry = false)
        {
            stateTitle.text = title;
            stateCopy.text = details;
            retry.gameObject.SetActive(canRetry);
            if (canRetry) retry.interactable = service?.Configured == true && !service.Busy;
        }

        void PaintBoard(LeaderboardReply board)
        {
            bool resetScroll = painted == null;
            painted = board;
            ownRank.text = board.own.rank == 0 ? "Unranked" : "#" + board.own.rank.ToString(CultureInfo.InvariantCulture);
            ownName.text = board.own.name;
            ownScore.text = "₹" + board.own.score;
            podium.SetActive(board.rows.Length > 0);
            for (int i = 0; i < podiumCards.Length; i++)
                podiumCards[i].Bind(i < board.rows.Length ? board.rows[i] : null, podiumMedals);
            tableSize.gameObject.SetActive(board.rows.Length > 0);
            emptyState.SetActive(board.rows.Length == 0);
            for (int i = 0; i < rows.Length; i++) rows[i].Bind(i < board.rows.Length ? board.rows[i] : null);
            tableSize.preferredHeight = TableHeaderHeight + BoardRowHeight * board.rows.Length;
            if (resetScroll)
            {
                list.StopMovement();
                list.verticalNormalizedPosition = 1;
            }
        }

        static void Focus(Button target)
        {
            if (target && target.gameObject.activeInHierarchy && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        static string Copy(string issue) => issue switch
        {
            null => "",
            "unconfigured" => "Rankings are temporarily unavailable.",
            "offline" => "You’re offline. Reconnect and try again.",
            "rate-limited" => "Too many requests. Try again in a moment.",
            "identity-unavailable" => "Your leaderboard sign-in could not be restored.",
            "storage" => "Leaderboard enrollment could not be saved. Try again after freeing storage.",
            "already-joined" => "This installation already has an enrollment.",
            _ => "Rankings couldn’t be updated. Try again."
        };
    }
}
