using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Firebase;
using Firebase.AppCheck;
using Firebase.Auth;
using RocketRaja.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RocketRaja.Cloud
{
    internal sealed class FirebaseLeaderboardConnection : ILeaderboardConnection
    {
        const string AppName = "RocketRajaLeaderboards";
        internal const string ConfigurationResource = "RocketRajaLeaderboards";
        [Serializable] sealed class Configuration { public string endpoint; }

        readonly Uri endpoint;
        FirebaseApp app;
        FirebaseAuth auth;

        FirebaseLeaderboardConnection(Uri endpoint) { this.endpoint = endpoint; }

        internal static FirebaseLeaderboardConnection Create()
        {
            if (Application.platform != RuntimePlatform.Android) return null;
            var file = Resources.Load<TextAsset>(ConfigurationResource);
            if (!file) return null;
            try
            {
                var config = JsonUtility.FromJson<Configuration>(file.text);
                if (!Uri.TryCreate(config?.endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                    uri.IsLoopback || uri.UserInfo != "" || uri.Query != "" || uri.Fragment != "") return null;
                return new FirebaseLeaderboardConnection(new Uri(uri.AbsoluteUri.TrimEnd('/') + "/"));
            }
            catch (ArgumentException) { return null; }
        }

        public bool Configured => endpoint != null;
        public bool Reachable => Application.internetReachability != NetworkReachability.NotReachable;

        public async Task<string> IdentityAsync(bool allowCreate)
        {
            if (auth == null)
            {
                FirebaseAppCheck.SetAppCheckProviderFactory(PlayIntegrityProviderFactory.Instance);
                if (await FirebaseApp.CheckAndFixDependenciesAsync() != DependencyStatus.Available)
                    throw new LeaderboardConnectionException("identity-unavailable");
                app = FirebaseApp.GetInstance(AppName) ?? FirebaseApp.Create(FirebaseApp.DefaultInstance.Options, AppName);
                auth = FirebaseAuth.GetAuth(app);
            }
            var user = auth.CurrentUser;
            if (user == null && allowCreate) user = (await auth.SignInAnonymouslyAsync()).User;
            return user?.IsAnonymous == true ? user.UserId : null;
        }

        public async Task<LeaderboardReply> PostAsync(string route, string uid, LeaderboardKey request)
        {
            if (route != "join" && route != "sync" && route != "read" && route != "leave")
                throw new ArgumentException("Unknown leaderboard route", nameof(route));
            var identity = auth?.CurrentUser;
            if (identity?.IsAnonymous != true || identity.UserId != uid)
                throw new LeaderboardConnectionException("identity-unavailable");
            var token = await identity.TokenAsync(false);
            var proof = await FirebaseAppCheck.GetInstance(app).GetAppCheckTokenAsync(false);
            if (auth.CurrentUser?.UserId != uid || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(proof.Token))
                throw new LeaderboardConnectionException("identity-unavailable");

            using var message = new UnityWebRequest(new Uri(endpoint, route), "POST");
            message.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)));
            message.downloadHandler = new DownloadHandlerBuffer();
            message.SetRequestHeader("Content-Type", "application/json");
            message.SetRequestHeader("Authorization", "Bearer " + token);
            message.SetRequestHeader("X-Firebase-AppCheck", proof.Token);
            message.timeout = 20;
            message.redirectLimit = 0;
            var completed = new TaskCompletionSource<bool>();
            var operation = message.SendWebRequest();
            operation.completed += _ => completed.TrySetResult(true);
            if (operation.isDone) completed.TrySetResult(true);
            await completed.Task;

            if (auth.CurrentUser?.UserId != uid) throw new LeaderboardConnectionException("identity-unavailable");
            if (message.result == UnityWebRequest.Result.ConnectionError)
                throw new LeaderboardConnectionException(Reachable ? "service-unavailable" : "offline");
            if (message.downloadedBytes > 65536 || message.result == UnityWebRequest.Result.DataProcessingError)
                throw new LeaderboardConnectionException("invalid-response");
            if (message.responseCode == 429) throw new LeaderboardConnectionException("rate-limited");
            if (message.responseCode == 401 || message.responseCode == 403)
                throw new LeaderboardConnectionException("identity-unavailable");
            if (message.responseCode != 200 && message.responseCode != 409)
                throw new LeaderboardConnectionException("service-unavailable");
            try
            {
                var response = JsonUtility.FromJson<LeaderboardReply>(message.downloadHandler.text);
                if (message.responseCode == 200 || response?.error == "membership-inactive" || response?.error == "already-joined")
                    return response;
            }
            catch (ArgumentException) { }
            throw new LeaderboardConnectionException("invalid-response");
        }

        // The installation owns enrollment; a cloud backup must not copy it to another device.
        internal static string EnrollmentPath()
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var directory = activity?.Call<AndroidJavaObject>("getNoBackupFilesDir");
            var path = directory?.Call<string>("getAbsolutePath");
            if (string.IsNullOrEmpty(path)) throw new IOException("Leaderboard enrollment storage is unavailable");
            return Path.Combine(path, "rocket-raja-leaderboard.json");
        }
    }

    internal sealed class LeaderboardEnrollmentFile
    {
        readonly string path;
        internal LeaderboardEnrollmentFile(string path) { this.path = path; }

        internal LeaderboardEnrollment Read()
        {
            if (!File.Exists(path)) return new LeaderboardEnrollment();
            if (new FileInfo(path).Length > 4096) throw new InvalidDataException("Leaderboard enrollment is invalid");
            var saved = JsonUtility.FromJson<LeaderboardEnrollment>(File.ReadAllText(path));
            // A legacy file in phase None was written after removing a stall from the rankings.
            if (saved?.phase == LeaderboardPhase.None) saved.phase = LeaderboardPhase.OptedOut;
            return saved;
        }

        internal void Save(LeaderboardEnrollment enrollment)
        {
            var temp = path + ".tmp";
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(enrollment));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
