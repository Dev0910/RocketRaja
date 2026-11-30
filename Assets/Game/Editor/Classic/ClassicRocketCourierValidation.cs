using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicRocketCourierValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Running = "RocketRaja.CourierQA";
        const string Output = ".utmp/RocketCourierUnity";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static bool AutoExit => Application.isBatchMode ||
            Environment.GetCommandLineArgs().Contains("-courier-qa-exit");

        static ClassicRocketCourierValidation() => EditorApplication.playModeStateChanged += Mode;

        public static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorSceneManager.GetSceneManagerSetup().Any(view => view.isLoaded &&
                    UnityEngine.SceneManagement.SceneManager.GetSceneByPath(view.path).isDirty))
                throw new InvalidOperationException("Courier validation needs clean Edit Mode.");
            if (Environment.GetCommandLineArgs().Contains("-courier-qa-author"))
            {
                EditorSceneManager.OpenScene(BuildClassicUI.ScenePath);
                BuildClassicUI.AuthorRocketCourier();
            }
            Directory.CreateDirectory(Output);
            SessionState.SetString(Running + ".previous", SessionState.GetString(Profile, ""));
            SessionState.SetString(Profile, Path.Combine(Path.GetTempPath(), "Courier-QA-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Running, true);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            ClassicImportQA.Viewport(390, 844);
            EditorApplication.EnterPlaymode();
        }

        static void Mode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode) Run();
            if (mode != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Running, false);
            SessionState.SetString(Profile, SessionState.GetString(Running + ".previous", ""));
            if (AutoExit)
                EditorApplication.Exit(SessionState.GetInt(Running + ".result", 1));
        }

        static void Check(bool passed, string description)
        {
            if (!passed) throw new InvalidOperationException(description);
            Debug.Log("Courier PASS " + description);
        }

        static async Task Until(Func<bool> test)
        {
            double deadline = EditorApplication.timeSinceStartup + 30;
            while (!test())
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Waiting for Courier Play Mode state.");
                await Task.Yield();
            }
        }

        static void Visit(ClassicRocketCourier courier, bool free)
        {
            typeof(ClassicRocketCourier).GetMethod("BeginFlight", Private).Invoke(courier, new object[] { free });
        }

        static void Capture(string name)
        {
            if (!Application.isBatchMode) ClassicImportQA.Capture(Output + "/" + name + ".png");
        }

        static async void Run()
        {
            try
            {
                Application.runInBackground = true;
                ClassicApplication app = null;
                await Until(() => (app = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()) && app.Ready);
                var ui = app.ui;
                var courier = ui.rocketCourier;
                var view = ui.dialogs.Single(x => x.route == ClassicRocketCourier.Route);
                Check(ui.driver.GuestProfileRoot == SessionState.GetString(Profile, "") &&
                    courier && !courier.sky.gameObject.activeSelf && !view.root.activeSelf, "Saved Main loads on a disposable profile.");
                var ads = new FixtureAds { Ready = true };
                ui.SetOfflineAdProvider(ads);
                ui.tutorial.enabled = false;
                ui.driver.Command(e => e.SkipTutorial());
                Check(ui.driver.Command(e =>
                {
                    e.State.products = new[] { 9, 1, 1, 1, 1, 1, 1, 1 };
                    e.State.storeNamePromptHandled = true;
                    return e.Save();
                }), "The test shop is stocked.");
                ui.SetTab("Home");
                await Until(() => ReferenceEquals(typeof(ClassicRocketCourier).GetField("observedSession", Private)
                    .GetValue(courier), ui.driver.Session));
                typeof(ClassicRocketCourier).GetMethod("OnApplicationFocus", Private).Invoke(courier, new object[] { true });
                if (ui.CurrentDialog == ClassicGrandFinale.IntroRoute || ui.Engine.GrandFinaleIntroPending)
                {
                    await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute);
                    ui.Close();
                }
                await Until(() => ui.CurrentDialog == "");
                Check((bool)typeof(ClassicRocketCourier).GetProperty("Eligible", Private).GetValue(courier),
                    "The courier is eligible after binding its shop session.");
                float firstWait = (float)typeof(ClassicRocketCourier).GetField("wait", Private).GetValue(courier);
                Check(firstWait > 0 && firstWait <= 12, "The first flight is scheduled within 12 seconds.");

                Visit(courier, free: false);
                await Until(() => courier.invitation.anchoredPosition.x > courier.sky.rect.width * .3f &&
                    courier.sparks.Any(spark => spark.enabled));
                Check(courier.portrait.localRotation != Quaternion.identity && courier.portrait.localScale.x > 1 &&
                    courier.sparks.All(spark => !spark.raycastTarget), "The rider banks over Home and the spark trail has no hit targets.");
                Capture("flight-390x844");
                var pointer = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(null, courier.invitation.position)
                };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                Check(hits.Count > 0 && hits[0].gameObject == courier.invitation.gameObject, "The flying parcel receives the tap.");
                ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Check(ui.CurrentDialog == ClassicRocketCourier.Route && courier.adIcon.activeSelf && !courier.sky.gameObject.activeSelf,
                    "The paid offer opens with the shared ad icon.");
                await Task.Delay(350);
                Capture("offer-390x844");

                ui.Handle("CourierClaim", "");
                var staleReply = ads.Completion;
                Check(ads.Requests == 1 && !courier.claim.interactable && !courier.kajuChoice.interactable, "Playback locks the choice and claim button.");
                staleReply(false, null);
                Check(ui.Engine.State.rocketCourierGrants == 0 && courier.claim.interactable, "A skipped ad leaves the original offer claimable.");
                ui.Handle("CourierKaju", "");
                ui.Handle("CourierClaim", "");
                var paidReply = ads.Completion;
                paidReply(true, null);
                paidReply(true, null);
                Check(ui.Engine.State.kajuKatli.Value == 20 && ui.Engine.State.rocketCourierGrants == 1 &&
                    ui.Engine.State.rewardedAdsCompleted == 1, "An earned ad grants exactly 20 KK even if the callback is repeated.");
                await Until(() => ui.CurrentDialog == "");

                ads.Ready = false;
                Check(ui.driver.Command(e => e.ToggleSetting("motion")), "Reduced Motion is enabled.");
                if (!Application.isBatchMode) ClassicImportQA.Viewport(360, 540);
                Visit(courier, free: true);
                await Task.Delay(100);
                Vector2 position = courier.invitation.anchoredPosition;
                await Task.Delay(100);
                Check(courier.invitation.anchoredPosition == position && courier.sparks.All(spark => !spark.enabled),
                    "Reduced Motion holds the parcel still without sparks.");
                ui.Handle("CourierReview", "");
                Check(ui.CurrentDialog == ClassicRocketCourier.Route && !courier.adIcon.activeSelf && courier.claim.interactable &&
                    courier.claimLabel.text == "Claim free", "A free visit is claimable when ads are unavailable.");
                await Task.Delay(350);
                Capture("free-offer-360x540");
                var originalCash = ui.Engine.State.cash;
                var quote = ui.Engine.QuoteRocketCourier(true);
                ui.Handle("CourierClaim", "");
                Check(ui.Engine.State.cash.CompareTo(originalCash + quote.Cash) == 0 && ui.Engine.State.kajuKatli.Value == 20 &&
                    ui.Engine.State.rocketCourierGrants == 2 && ui.Engine.State.rewardedAdsCompleted == 1 && ads.Requests == 2,
                    "The free cash claim grants the frozen quote without watching or counting another ad.");
                await Until(() => ui.CurrentDialog == "");
                Visit(courier, free: false);
                ui.SetTab("Products");
                await Task.Delay(150);
                Check(courier.sky.gameObject.activeSelf, "The flight stays visible over the stall during a tab change.");
                ui.Open("Settings");
                await Until(() => !courier.sky.gameObject.activeSelf);
                float retryWait = (float)typeof(ClassicRocketCourier).GetField("wait", Private).GetValue(courier);
                Check(retryWait <= 8, "A modal interrupts the flight and schedules a short retry.");
                SessionState.SetInt(Running + ".result", 0);
            }
            catch (Exception error)
            {
                SessionState.SetInt(Running + ".result", 1);
                Debug.LogException(error);
            }
            finally { EditorApplication.ExitPlaymode(); }
        }

        sealed class FixtureAds : IRewardedAds
        {
            public bool Ready { get; set; }
            public bool PrivacyOptionsRequired => false;
            public int Requests { get; private set; }
            public Action<bool, string> Completion { get; private set; }
            public void Initialize() { }
            public void Tick() { }
            public void Show(Action<bool, string> complete) { Requests++; Completion = complete; }
            public void PrivacyOptions() { }
            public void Dispose() { }
        }
    }
}
