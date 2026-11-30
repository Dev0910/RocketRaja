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

        public void Bind(LeaderboardRow row)
        {
            if (row != null)
            {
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
        public const int WindowHeight = 662;
        public ClassicUI ui;
        public Button home, statistics, nameButton, retry, staleRetry;
        public TMP_Text backLabel, nameStatus, stateTitle, stateCopy;
        public TMP_Text periodCopy, ownRank, ownName, ownScore, bestLabel, bestScore, leadersLabel, leadersText;
        public GameObject nameFooter, periods, outlineStatus, ranked, listContainer, emptyState, staleState, records, bestRow, leadersRow;
        public Button[] tabs;
        public TMP_Text[] tabLabels;
        public ScrollRect list, pastLeaders;
        public ClassicLeaderboardRow[] rows;

        ClassicView view;
        LeaderboardSession service;
        RedesignLifecycle gameplay;
        LeaderboardPeriod selected;
        string lastRoute, lastName, joinIssue, boardIssue, storageIssue;
        bool readRequested, availableLast, unlockedLast, openedFromStats;
        LeaderboardReply painted;
        LeaderboardPeriod paintedPeriod;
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
            bool showHome = unlocked && ui.CurrentTab == "Home";
            if (home.gameObject.activeSelf != showHome) home.gameObject.SetActive(showHome);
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
                _ = Read(service, selected);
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

        async Task Read(LeaderboardSession instance, LeaderboardPeriod period)
        {
            var issue = await instance.ReadAsync(period);
            if (instance != service || period != selected || ui.CurrentDialog != Route) return;
            boardIssue = issue;
            Paint();
        }

        internal void Open(string origin)
        {
            if (!Unlocked) return;
            bool fromStats = origin == "Statistics" && ui.CurrentDialog == "Statistics";
            if (!fromStats && (origin != "Home" || ui.CurrentTab != "Home" || ui.CurrentDialog != "")) return;
            openedFromStats = fromStats;
            selected = LeaderboardPeriod.Weekly;
            boardIssue = null;
            readRequested = true;
            Focus(fromStats ? statistics : home);
            ui.Open(Route);
            Paint();
        }

        internal void Choose(string period)
        {
            if (ui.CurrentDialog != Route || !Unlocked || service?.Enrollment.phase != LeaderboardPhase.Joined ||
                !Enum.TryParse(period, out LeaderboardPeriod next) || !Enum.IsDefined(typeof(LeaderboardPeriod), next) || next == selected) return;
            selected = next;
            boardIssue = null;
            readRequested = true;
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
            var board = joined ? service.Board(selected) : null;

            nameFooter.SetActive(setup);
            view.scroll.gameObject.SetActive(setup);
            periods.SetActive(!setup);
            ranked.SetActive(board != null);
            outlineStatus.SetActive(!setup && board == null);
            if (setup)
            {
                backLabel.text = openedFromStats ? "Back to Statistics" : "Back to Home";
                nameButton.interactable = !busy;
                nameStatus.text = storageIssue ?? "Your stall enters automatically once you save a name.";
                return;
            }

            for (int i = 0; i < tabs.Length; i++)
            {
                bool active = (int)selected == i;
                ((Image)tabs[i].targetGraphic).sprite = active ? ui.popupPrimary : ui.popupSecondary;
                tabLabels[i].color = active ? new Color32(255, 245, 218, 255) : new Color32(21, 61, 104, 255);
                tabs[i].interactable = joined;
            }
            if (board != null)
            {
                staleState.SetActive(!service.Reachable || boardIssue != null);
                staleRetry.interactable = !busy && service.Reachable;
                if (board != painted || selected != paintedPeriod) PaintBoard(board);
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
            bool resetScroll = painted == null || paintedPeriod != selected;
            painted = board;
            paintedPeriod = selected;
            periodCopy.text = (board.endsAt == 0 ? "" :
                DateTimeOffset.FromUnixTimeMilliseconds(board.endsAt).ToOffset(TimeSpan.FromMinutes(330))
                    .ToString("'Ends' ddd, d MMM '·' h:mm tt 'IST'\n", CultureInfo.InvariantCulture)) +
                "Offline earnings count when synced.";
            ownRank.text = board.own.rank == 0 ? "Your rank · Unranked" : "Your rank · #" + board.own.rank;
            ownName.text = board.own.name;
            ownScore.text = "₹" + board.own.score;
            listContainer.SetActive(board.rows.Length > 0);
            emptyState.SetActive(board.rows.Length == 0);
            for (int i = 0; i < rows.Length; i++) rows[i].Bind(i < board.rows.Length ? board.rows[i] : null);
            var best = selected == LeaderboardPeriod.Weekly ? board.bestWeekly : board.bestMonthly;
            bool timed = selected != LeaderboardPeriod.AllTime;
            bool hasBest = timed && best > Amount.Zero, hasLeaders = timed && board.previousLeaders.Length > 0;
            records.SetActive(hasBest || hasLeaders);
            bestRow.SetActive(hasBest);
            leadersRow.SetActive(hasLeaders);
            if (hasBest)
            {
                bestLabel.text = selected == LeaderboardPeriod.Weekly ? "Your weekly best" : "Your monthly best";
                bestScore.text = "₹" + best;
            }
            if (hasLeaders)
            {
                leadersLabel.text = selected == LeaderboardPeriod.Weekly ? "Last week’s leader" : "Last month’s leader";
                leadersText.text = string.Join("\n", board.previousLeaders.Select(entry => entry.name + " · ₹" + entry.score));
                pastLeaders.verticalNormalizedPosition = 1;
            }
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
