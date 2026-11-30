using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace RocketRaja.Core
{
    public enum LeaderboardPeriod { Weekly, Monthly, AllTime }
    public enum LeaderboardPhase { None, Joining, Joined, Leaving, OptedOut }
    public enum LeaderboardOperation { None, Join, Sync, Read, Leave }

    [Serializable]
    public sealed class LeaderboardEnrollment
    {
        public LeaderboardPhase phase;
        public string membership, uid, name;
        public Amount initialScore;

        public bool Valid => phase == LeaderboardPhase.None || phase == LeaderboardPhase.OptedOut ||
            Enum.IsDefined(typeof(LeaderboardPhase), phase) && PremiumWalletProtocol.OperationId(membership) &&
            !string.IsNullOrWhiteSpace(uid) && uid.Length <= 128 && initialScore.Valid &&
            GameState.TryStoreName(name, out var clean) && clean == name;

        public LeaderboardEnrollment At(LeaderboardPhase next) => new LeaderboardEnrollment
        { phase = next, membership = membership, uid = uid, name = name, initialScore = initialScore };
    }

    [Serializable] public class LeaderboardKey { public string membership; }
    [Serializable] public sealed class LeaderboardJoinRequest : LeaderboardKey { public string name; public Amount score; }
    [Serializable] public sealed class LeaderboardSyncRequest : LeaderboardKey { public Amount score; }
    [Serializable] public sealed class LeaderboardReadRequest : LeaderboardKey { public string board; }

    [Serializable]
    public sealed class LeaderboardRow
    {
        public int rank;
        public string name;
        public Amount score;
        public bool own;

        public bool Valid => rank >= 0 && score.Valid && GameState.TryStoreName(name, out var clean) && clean == name;
    }

    [Serializable]
    public sealed class LeaderboardReply
    {
        public bool joined, synced, left;
        public string error, board;
        public long serverNow, endsAt;
        public LeaderboardRow own;
        public LeaderboardRow[] rows, previousLeaders;
        public Amount bestWeekly, bestMonthly;

        public bool ValidRead(string expected) => board == expected && serverNow > 0 &&
            serverNow <= 253402300799999L &&
            (expected == "allTime" ? endsAt == 0 : endsAt > serverNow && endsAt <= 253402280999999L) &&
            own != null && own.Valid && own.own && bestWeekly.Valid && bestMonthly.Valid &&
            ValidRows(rows) && ValidRows(previousLeaders);

        static bool ValidRows(LeaderboardRow[] entries)
        {
            if (entries == null || entries.Length > 50) return false;
            foreach (var entry in entries)
                if (entry == null || !entry.Valid || entry.rank == 0) return false;
            return true;
        }
    }

    public sealed class LeaderboardConnectionException : Exception
    {
        public LeaderboardConnectionException(string code) : base(code) { }
    }

    public interface ILeaderboardConnection
    {
        bool Configured { get; }
        bool Reachable { get; }
        Task<string> IdentityAsync(bool allowCreate);
        Task<LeaderboardReply> PostAsync(string route, string uid, LeaderboardKey request);
    }

    /// <summary>One durable enrollment and one request at a time. Gameplay state and saves are independent.</summary>
    public sealed class LeaderboardSession
    {
        readonly ILeaderboardConnection connection;
        readonly Action<LeaderboardEnrollment> persist;
        readonly Func<double> now;
        readonly Dictionary<LeaderboardPeriod, LeaderboardReply> boards = new Dictionary<LeaderboardPeriod, LeaderboardReply>();
        double syncDue, retryAfter;
        bool retired;

        public LeaderboardEnrollment Enrollment { get; private set; }
        public LeaderboardOperation Operation { get; private set; }
        public bool Busy => Operation != LeaderboardOperation.None;
        public bool Configured => !retired && connection != null && connection.Configured;
        public bool Reachable => Configured && connection.Reachable;
        public string Error { get; private set; }
        public event Action Changed;

        public LeaderboardSession(ILeaderboardConnection connection, LeaderboardEnrollment saved,
            Action<LeaderboardEnrollment> persist, Func<double> now)
        {
            if (saved == null || !saved.Valid) throw new InvalidDataException("Invalid leaderboard enrollment");
            this.connection = connection;
            this.persist = persist ?? throw new ArgumentNullException(nameof(persist));
            this.now = now ?? throw new ArgumentNullException(nameof(now));
            Enrollment = saved;
        }

        public LeaderboardReply Board(LeaderboardPeriod period) => boards.TryGetValue(period, out var value) ? value : null;
        public bool SyncDue => Enrollment.phase == LeaderboardPhase.Joined && !Busy &&
            Reachable && now() >= syncDue && now() >= retryAfter;
        public void RequestSync() => syncDue = 0;
        public void Retire() => retired = true;

        public Task<string> JoinAsync(string name, Amount score)
        {
            bool starting = Enrollment.phase == LeaderboardPhase.None;
            if (!starting && Enrollment.phase != LeaderboardPhase.Joining)
                return Task.FromResult("membership-active");
            if (starting && (!GameState.TryStoreName(name, out name) || !score.Valid))
                return Task.FromResult("invalid-name");
            return Run(LeaderboardOperation.Join, async () =>
            {
                if (starting)
                {
                    var uid = await connection.IdentityAsync(allowCreate: true);
                    Save(new LeaderboardEnrollment { phase = LeaderboardPhase.Joining,
                        membership = Guid.NewGuid().ToString("N"), uid = uid, name = name, initialScore = score });
                }
                var saved = Enrollment;
                var response = await Post("join", new LeaderboardJoinRequest
                { membership = saved.membership, name = saved.name, score = saved.initialScore });
                if (!response.joined) throw new LeaderboardConnectionException("invalid-response");
                Save(saved.At(LeaderboardPhase.Joined));
                syncDue = now() + 300;
            });
        }

        public Task<string> SyncAsync(Amount score)
        {
            if (Enrollment.phase != LeaderboardPhase.Joined || !score.Valid) return Task.FromResult("membership-inactive");
            return Run(LeaderboardOperation.Sync, async () =>
            {
                var response = await Post("sync", new LeaderboardSyncRequest { membership = Enrollment.membership, score = score });
                if (!response.synced) throw new LeaderboardConnectionException("invalid-response");
                syncDue = now() + 300;
            });
        }

        public Task<string> ReadAsync(LeaderboardPeriod period)
        {
            if (Enrollment.phase != LeaderboardPhase.Joined) return Task.FromResult("membership-inactive");
            var key = period == LeaderboardPeriod.Weekly ? "weekly" : period == LeaderboardPeriod.Monthly ? "monthly" : "allTime";
            return Run(LeaderboardOperation.Read, async () =>
            {
                var response = await Post("read", new LeaderboardReadRequest { membership = Enrollment.membership, board = key });
                if (!response.ValidRead(key)) throw new LeaderboardConnectionException("invalid-response");
                if (!retired) boards[period] = response;
            });
        }

        public Task<string> FinishPendingLeaveAsync()
        {
            if (Enrollment.phase != LeaderboardPhase.Leaving) return Task.FromResult("membership-inactive");
            return Run(LeaderboardOperation.Leave, async () =>
            {
                var response = await Post("leave", new LeaderboardKey { membership = Enrollment.membership });
                if (!response.left) throw new LeaderboardConnectionException("invalid-response");
                Clear();
            });
        }

        async Task<LeaderboardReply> Post(string route, LeaderboardKey request)
        {
            if (!Reachable) throw new LeaderboardConnectionException("offline");
            var uid = await connection.IdentityAsync(allowCreate: false);
            if (retired || string.IsNullOrEmpty(uid) || uid != Enrollment.uid)
                throw new LeaderboardConnectionException("identity-unavailable");
            var response = await connection.PostAsync(route, uid, request);
            if (response == null) throw new LeaderboardConnectionException("invalid-response");
            if (!string.IsNullOrEmpty(response.error)) throw new LeaderboardConnectionException(response.error);
            return response;
        }

        async Task<string> Run(LeaderboardOperation operation, Func<Task> action)
        {
            if (Busy) return "busy";
            if (!Configured) return "unconfigured";
            if (!Reachable) return "offline";
            if (now() < retryAfter && Reachable) return "rate-limited";
            Operation = operation;
            Error = null;
            Changed?.Invoke();
            try { await action(); }
            catch (LeaderboardConnectionException error)
            {
                Error = error.Message;
                if (Error == "membership-inactive" && operation != LeaderboardOperation.Join)
                {
                    try { Clear(); }
                    catch (IOException) { Error = "storage"; }
                    catch (UnauthorizedAccessException) { Error = "storage"; }
                }
                if (Error == "rate-limited") retryAfter = now() + 60;
                else if (operation == LeaderboardOperation.Sync) syncDue = now() + 30;
            }
            catch (IOException) { Error = "storage"; }
            catch (UnauthorizedAccessException) { Error = "storage"; }
            catch (Exception) { Error = "service-unavailable"; }
            finally
            {
                if (operation == LeaderboardOperation.Sync && Error != null && syncDue <= now()) syncDue = now() + 30;
                Operation = LeaderboardOperation.None;
                if (!retired) Changed?.Invoke();
            }
            return Error;
        }

        void Clear()
        {
            Save(new LeaderboardEnrollment { phase = LeaderboardPhase.OptedOut });
            boards.Clear();
        }

        void Save(LeaderboardEnrollment enrollment)
        {
            if (retired) throw new LeaderboardConnectionException("identity-unavailable");
            if (!enrollment.Valid) throw new InvalidDataException("Invalid leaderboard state");
            persist(enrollment);
            Enrollment = enrollment;
        }
    }
}
