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
using UnityEngine.UI;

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

        static void Visit(ClassicRocketCourier courier)
        {
            typeof(ClassicRocketCourier).GetMethod("BeginFlight", Private).Invoke(courier, null);
        }

        static RocketCourierQuote CurrentOffer(ClassicRocketCourier courier) =>
            (RocketCourierQuote)typeof(ClassicRocketCourier).GetField("offer", Private).GetValue(courier);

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
                Check(view.window.GetComponent<Image>().sprite.name == "midnight-shell" &&
                    view.window.Find("Header/Midnight sky") &&
                    ((Image)courier.claim.targetGraphic).sprite.name == "midnight-claim",
                    "Saved Main uses the Midnight Delivery artwork and gold claim button.");
                var ads = new FixtureAds { Ready = true };
                ui.SetOfflineAdProvider(ads);
                ui.tutorial.enabled = false;
                bool stocked = ui.driver.Command(e =>
                {
                    e.State.tutorial.skipped = true;
                    e.State.tutorial.note = TutorialNote.None;
                    e.State.products = new[] { 9, 1, 1, 1, 1, 1, 1, 1 };
                    e.State.storeNamePromptHandled = true;
                    return e.Save();
                });
                Check(stocked, "The test shop is stocked. " + ui.driver.Session.LastSaveException?.Message);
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
                typeof(RedesignEngine).GetField("random", Private).SetValue(ui.Engine, new FixtureDraws());

                Visit(courier);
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
                var paidQuote = CurrentOffer(courier);
                Check(ui.CurrentDialog == ClassicRocketCourier.Route && courier.adIcon.activeSelf && !courier.sky.gameObject.activeSelf &&
                    courier.claimLabel.text == "Watch ad to claim" && paidQuote?.Reward == RocketCourierReward.KajuKatli &&
                    courier.rewardAmount.text == "35" && courier.rewardCaption.text == "Kaju Katli" && courier.rewardIcon.sprite == courier.kajuArt,
                    "The parcel reveals 35 Kaju Katli with one rewarded-ad action.");
                Check(view.window.GetComponentsInChildren<Button>(true).Length == 2,
                    "The only buttons in the window are claim and close.");
                await Task.Delay(350);
                Capture("midnight-ad-kaju-390x844");

                ads.Ready = false;
                ui.Refresh();
                ui.Handle("CourierClaim", "");
                Check(!courier.claim.interactable && courier.status.gameObject.activeSelf &&
                    ads.Requests == 0 && ui.Engine.State.rocketCourierGrants == 0,
                    "A paid offer shows its unavailable state without granting the reward.");
                await Task.Delay(150);
                Capture("midnight-ad-unavailable-390x844");
                ads.Ready = true;
                ui.Refresh();
                pointer.position = RectTransformUtility.WorldToScreenPoint(null, courier.claim.transform.position);
                hits.Clear();
                EventSystem.current.RaycastAll(pointer, hits);
                Check(hits.Count > 0 && hits[0].gameObject == courier.claim.gameObject,
                    "The gold button receives the claim tap.");
                ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                var staleReply = ads.Completion;
                Check(ads.Requests == 1 && !courier.claim.interactable, "Playback locks the claim button.");
                staleReply(false, null);
                Check(ui.Engine.State.rocketCourierGrants == 0 && courier.claim.interactable &&
                    CurrentOffer(courier) == paidQuote && courier.rewardAmount.text == "35",
                    "A skipped ad leaves the same amount and claim mode available for retry.");
                ui.Handle("CourierClaim", "");
                var paidReply = ads.Completion;
                paidReply(true, null);
                paidReply(true, null);
                Check(ui.Engine.State.kajuKatli.Value == 35 && ui.Engine.State.rocketCourierGrants == 1 &&
                    ui.Engine.State.rewardedAdsCompleted == 1, "An earned ad grants the shown 35 KK once even if the callback is repeated.");
                await Until(() => ui.CurrentDialog == "");

                ads.Ready = false;
                Check(ui.driver.Command(e => e.ToggleSetting("motion")), "Reduced Motion is enabled.");
                if (!Application.isBatchMode) ClassicImportQA.Viewport(360, 540);
                Visit(courier);
                await Task.Delay(100);
                Vector2 position = courier.invitation.anchoredPosition;
                await Task.Delay(100);
                Check(courier.invitation.anchoredPosition == position && courier.sparks.All(spark => !spark.enabled),
                    "Reduced Motion holds the parcel still without sparks.");
                ui.Handle("CourierReview", "");
                var quote = CurrentOffer(courier);
                Check(ui.CurrentDialog == ClassicRocketCourier.Route && !courier.adIcon.activeSelf && courier.claim.interactable &&
                    courier.claimLabel.text == "Claim free" && quote?.Reward == RocketCourierReward.Cash &&
                    courier.rewardAmount.text == "₹" + quote.Cash && courier.rewardIcon.sprite == courier.cashArt,
                    "The free visit reveals cash and stays claimable when ads are unavailable.");
                await Task.Delay(350);
                Check(!courier.rewardAmount.isTextTruncated && !courier.rewardCaption.isTextTruncated,
                    "Cash and its sales caption fit the compact popup.");
                Capture("midnight-free-cash-360x540");
                var originalCash = ui.Engine.State.cash;
                ui.Handle("CourierClaim", "");
                Check(ui.Engine.State.cash.CompareTo(originalCash + quote.Cash) == 0 && ui.Engine.State.kajuKatli.Value == 35 &&
                    ui.Engine.State.rocketCourierGrants == 2 && ui.Engine.State.rewardedAdsCompleted == 1 && ads.Requests == 2,
                    "The free cash claim grants the frozen quote without watching or counting another ad.");
                await Until(() => ui.CurrentDialog == "");

                Visit(courier);
                ui.Handle("CourierReview", "");
                Check(CurrentOffer(courier)?.KajuKatli == 5, "A new visit reveals a new reward.");
                Canvas.ForceUpdateCanvases();
                var close = view.window.Find("Header/Close");
                pointer.position = RectTransformUtility.WorldToScreenPoint(null, close.position);
                hits.Clear();
                EventSystem.current.RaycastAll(pointer, hits);
                Check(hits.Count > 0 && hits[0].gameObject == close.gameObject, "The round close control receives the tap.");
                ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                await Until(() => ui.CurrentDialog == "");
                Check(ui.Engine.State.rocketCourierGrants == 2 && ads.Requests == 2,
                    "Closing the parcel leaves without starting an ad or granting a reward.");

                Visit(courier);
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

        sealed class FixtureDraws : IDrawRandom
        {
            readonly Queue<(int bound, int value)> draws = new Queue<(int, int)>(new[]
            {
                (2, 1), (2, 1), (31, 30), // Paid KK at the upper bound.
                (2, 0), (2, 0), // Free cash.
                (2, 0), (2, 1), (31, 0) // Free KK at the lower bound.
            });

            public int Next(int exclusiveMaximum)
            {
                var draw = draws.Dequeue();
                if (draw.bound != exclusiveMaximum) throw new InvalidOperationException("Unexpected courier draw range.");
                return draw.value;
            }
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
