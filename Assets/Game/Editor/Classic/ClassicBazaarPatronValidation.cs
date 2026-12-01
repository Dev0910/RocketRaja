using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicBazaarPatronValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Running = "RocketRaja.BazaarPatronQA";
        const string Output = ".utmp/BazaarPatronSpotlight";
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly List<string> Checks = new List<string>();
        static readonly List<string> Errors = new List<string>();

        static ClassicBazaarPatronValidation() => EditorApplication.playModeStateChanged += Mode;

        public static string Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorSceneManager.GetSceneManagerSetup().Any(s => s.isLoaded && SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Bazaar Patron validation needs clean Edit Mode.");
            if (Environment.GetCommandLineArgs().Contains("-patron-qa-author"))
            {
                EditorSceneManager.OpenScene(BuildClassicUI.ScenePath);
                Debug.Log(BuildClassicUI.AuthorBazaarPatron());
            }
            Directory.CreateDirectory(Output);
            SessionState.SetString(Running + ".previousProfile", SessionState.GetString(Profile, ""));
            SessionState.SetString(Profile, Path.Combine(Path.GetTempPath(), "Bazaar-Save-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Running, true);
            SessionState.SetInt(Running + ".result", 1);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            ClassicImportQA.Viewport(390, 844);
            EditorApplication.EnterPlaymode();
            return "Started Bazaar Patron validation with a disposable local profile.";
        }

        static void Mode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode) Run();
            if (mode == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Running, false);
                SessionState.SetString(Profile, SessionState.GetString(Running + ".previousProfile", ""));
                if (Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-patron-qa-exit"))
                {
                    EditorApplication.Exit(SessionState.GetInt(Running + ".result", 1));
                    return;
                }
                EditorApplication.delayCall += () => EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Additive);
            }
        }

        static void Check(bool ok, string text)
        {
            if (!ok) throw new InvalidOperationException(text);
            Checks.Add("PASS " + text);
        }

        static async Task Until(Func<bool> test)
        {
            double end = EditorApplication.timeSinceStartup + 30;
            while (!test())
            {
                if (EditorApplication.timeSinceStartup >= end) throw new TimeoutException("Waiting for the Bazaar Patron test state.");
                await Task.Yield();
            }
        }

        static async Task Visit(ClassicBazaarPatron patron, bool free = false)
        {
            typeof(ClassicBazaarPatron).GetMethod("OnApplicationFocus", PrivateInstance).Invoke(patron, new object[] { true });
            typeof(ClassicBazaarPatron).GetField("freeVisit", PrivateInstance).SetValue(patron, free);
            typeof(ClassicBazaarPatron).GetField("wait", PrivateInstance).SetValue(patron, 0f);
            await Until(() => patron.invitation.gameObject.activeSelf);
        }

        static async Task RecordVisit()
        {
            const int framesPerSecond = 12;
            string frames = Output + "/motion-frames";
            Directory.CreateDirectory(frames);
            double start = Time.realtimeSinceStartupAsDouble;
            for (int i = 0; i < 70; i++)
            {
                double captureAt = start + (double)i / framesPerSecond;
                await Until(() => Time.realtimeSinceStartupAsDouble >= captureAt);
                ClassicImportQA.Capture(frames + "/" + i.ToString("D3") + ".png");
            }
        }

        static void Click(RectTransform target, string description)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            data.position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Check(hits.Count > 0 && hits[0].gameObject == target.gameObject, description);
            ExecuteEvents.Execute(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        static void ClickInvitation(ClassicBazaarPatron patron) =>
            Click(patron.invitation, "The invitation is the first raycast hit over the left counter.");

        static void Log(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Errors.Add(message);
        }

        static async void Run()
        {
            Checks.Clear();
            Errors.Clear();
            Application.logMessageReceived += Log;
            string result = "PASS";
            try
            {
                Application.runInBackground = true;
                ClassicApplication app = null;
                await Until(() => (app = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()) && app.Ready);
                var ui = app.ui;
                var patron = ui.bazaarPatron;
                var view = ui.dialogs.Single(v => v.route == ClassicBazaarPatron.Route);
                Check(ui.driver.GuestProfileRoot == SessionState.GetString(Profile, ""), "Production Bootstrap uses the disposable profile.");
                Check(patron && patron.invitation && !patron.invitation.gameObject.activeSelf && !view.root.activeSelf,
                    "Main contains the saved, initially hidden invitation and offer.");
                Check(view.window.GetComponent<Image>().sprite.name == "spotlight-shell" &&
                    view.window.Find("Header/Spotlight arch") && ((Image)patron.watch.targetGraphic).sprite.name == "spotlight-claim",
                    "Main uses Festival Spotlight artwork and the gold claim button.");
                var details = (RectTransform)view.window.Find("Header/Reward details toggle");
                var components = view.root.GetComponentsInChildren<Component>(true)
                    .Concat(patron.invitation.GetComponentsInChildren<Component>(true)).ToArray();
                var provider = new FixtureAds();
                ui.SetOfflineAdProvider(provider);
                ui.tutorial.enabled = false;
                if (ui.CurrentDialog == ClassicGrandFinale.IntroRoute || ui.Engine.GrandFinaleIntroPending)
                {
                    await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute);
                    ui.Close();
                    await Until(() => ui.CurrentDialog == "");
                }
                bool stocked = ui.driver.Command(e =>
                {
                    e.State.tutorial.skipped = true;
                    e.State.tutorial.note = TutorialNote.None;
                    e.State.products = new[] { 9, 1, 1, 1, 1, 1, 1, 1 };
                    e.State.storeNamePromptHandled = true;
                    return e.Save();
                });
                if (!stocked) throw new InvalidOperationException("Could not stock the isolated Patron test profile.", ui.driver.Session.LastSaveException);
                ui.SetTab("Home");
                typeof(ClassicBazaarPatron).GetMethod("OnApplicationFocus", PrivateInstance).Invoke(patron, new object[] { true });
                await Task.Delay(400);
                var waitField = typeof(ClassicBazaarPatron).GetField("wait", PrivateInstance);
                float wait = (float)waitField.GetValue(patron);
                Check(wait >= 25 && wait <= 27 && !patron.invitation.gameObject.activeSelf,
                    "The first visit is scheduled within 27 seconds even with no ad ready.");
                ui.SetTab("Player");
                await Visit(patron);
                Check(ui.CurrentTab == "Player" && patron.invitation.gameObject.activeInHierarchy,
                    "A due visit appears over the stall while browsing Player.");
                Check(patron.invitation.anchoredPosition.x < 0 && patron.chipGroup.alpha < 1,
                    "The first visible pose starts left of the stall with the chip hidden.");
                if (SessionState.GetBool(Running + ".captureMotion", false)) await RecordVisit();
                else await Task.Delay(1050);
                Check(Mathf.Abs(patron.invitation.anchoredPosition.x - 4) < .1f && patron.chipGroup.alpha == 1,
                    "The approach settles and the offer chip becomes readable.");
                var idle = patron.portrait.localRotation;
                await Task.Delay(650);
                Check(patron.portrait.localRotation != idle && Mathf.Abs(patron.invitation.anchoredPosition.x - 4) < .1f,
                    "The portrait idles while its tap target stays anchored.");
                ClassicImportQA.Capture(Output + "/arrival-390x844.png");
                var taps = ui.Engine.State.manualTaps;
                ClickInvitation(patron);
                Check(ui.CurrentDialog == ClassicBazaarPatron.Route && !ui.driver.Session.GameplayInputEnabled
                    && ui.Engine.State.manualTaps.CompareTo(taps) == 0 && provider.Requests == 0,
                    "Opening the offer neither taps the counter nor starts an ad.");
                await Task.Delay(400);
                ClassicImportQA.Capture(Output + "/unavailable-390x844.png");
                Check(!patron.watch.interactable && patron.status.text.Contains("Ad unavailable"),
                    "A paid visit stays visible with its reward disabled during no-fill.");
                Check(!view.scroll.gameObject.activeSelf && patron.detailsLabel.text == "What doubles?" &&
                    patron.watchLabel.text == "Watch ad to start", "The paid offer starts with the details collapsed.");
                Click(details, "The What doubles? control receives the tap.");
                Check(view.scroll.gameObject.activeSelf && patron.detailsLabel.text == "Hide details" && provider.Requests == 0 &&
                    view.scroll.content.GetComponentsInChildren<TMP_Text>().Any(label => label.text.Contains("free Talent draws")),
                    "The disclosure reveals the reward breakdown without an ad.");
                Click(details, "The same control receives the collapse tap.");
                Check(!view.scroll.gameObject.activeSelf, "The reward breakdown can be collapsed again.");
                provider.Ready = true;
                await Until(() => patron.watch.interactable);
                await Task.Delay(150);
                ClassicImportQA.Capture(Output + "/ad-offer-390x844.png");

                Click((RectTransform)patron.watch.transform, "The gold button receives the claim tap.");
                ui.Handle("PatronWatch", "");
                Check(provider.Requests == 1 && !patron.watch.interactable, "Watch accepts a single in-flight request.");
                provider.Reply(false, null);
                Check(patron.status.text.Contains("closed early") && !ui.Engine.BazaarPatronActive && patron.watch.interactable,
                    "Early close grants no boost and permits retry.");
                ui.Handle("PatronWatch", "");
                provider.Reply(false, "Ad unavailable.");
                Check(patron.status.text.Contains("unavailable") && !ui.Engine.BazaarPatronActive,
                    "Unavailable ad grants no boost.");
                ui.Handle("PatronWatch", "");
                var stale = provider.Completion;
                ui.Close();
                await Until(() => ui.CurrentDialog == "");
                stale(true, null);
                Check(!ui.Engine.BazaarPatronActive && ui.Engine.State.bazaarPatronGrants == 0,
                    "A late callback after Back cannot start a boost.");

                ui.SetTab("Home");
                ClassicImportQA.Viewport(360, 540);
                ui.Handle("Setting", "motion");
                await Task.Delay(350);
                await Visit(patron);
                Check(ui.motion.reduced && patron.portrait.localRotation == Quaternion.identity && patron.chipGroup.alpha == 1,
                    "Reduced Motion shows a static invitation on the compact layout.");
                ClickInvitation(patron);
                await Task.Delay(350);
                ClassicImportQA.Capture(Output + "/offer-360x540.png");
                var cardBounds = new Vector3[4];
                view.window.GetWorldCorners(cardBounds);
                Vector2 bottom = RectTransformUtility.WorldToScreenPoint(null, cardBounds[0]);
                Vector2 top = RectTransformUtility.WorldToScreenPoint(null, cardBounds[2]);
                Check(bottom.x >= 0 && bottom.y >= 0 && top.x <= Screen.width && top.y <= Screen.height
                    && patron.watch.GetComponent<RectTransform>().rect.height >= 48,
                    "The compact offer and Watch touch target fit the Game View.");
                Click(details, "The disclosure receives the tap on the compact layout.");
                await Task.Delay(100);
                ClassicImportQA.Capture(Output + "/details-360x540.png");

                var layout = ui.GetComponent<ClassicLayout>();
                Vector2 originalMin = layout.safe.anchorMin, originalMax = layout.safe.anchorMax;
                layout.safe.anchorMin = new Vector2(.045f, .03f);
                layout.safe.anchorMax = new Vector2(.955f, .90f);
                layout.Apply();
                Canvas.ForceUpdateCanvases();
                view.window.GetWorldCorners(cardBounds);
                bottom = RectTransformUtility.WorldToScreenPoint(null, cardBounds[0]);
                top = RectTransformUtility.WorldToScreenPoint(null, cardBounds[2]);
                Check(bottom.x >= Screen.width * .045f && bottom.y >= Screen.height * .03f &&
                    top.x <= Screen.width * .955f && top.y <= Screen.height * .90f,
                    "The saved offer respects simulated notched safe-area bounds.");
                Check(view.scroll.content.rect.height > view.scroll.viewport.rect.height &&
                    patron.watch.transform.parent == view.window && view.scroll.gameObject.activeSelf,
                    "When expanded in a shorter safe area, details scroll and the claim stays pinned.");
                layout.safe.anchorMin = originalMin;
                layout.safe.anchorMax = originalMax;
                layout.Apply();

                Amount baseRate = ui.Engine.NormalIncome(), baseTap = ui.Engine.TapPayout();
                ui.Handle("PatronWatch", "");
                var delivered = provider.Completion;
                delivered(true, null);
                double expiry = ui.Engine.State.bazaarPatronUntil;
                delivered(true, null);
                Check(ui.Engine.BazaarPatronActive && ui.Engine.State.bazaarPatronGrants == 1 &&
                    ui.Engine.State.bazaarPatronUntil == expiry && expiry - ui.Engine.State.now > 7199,
                    "One completed callback grants the two-hour expiry and a duplicate cannot extend it.");
                Check(Math.Abs(Amount.Ratio(ui.Engine.NormalIncome(), baseRate) - 2) < 1e-9 &&
                    Math.Abs(Amount.Ratio(ui.Engine.TapPayout(), baseTap) - 2) < 1e-9,
                    "The live cash and per-tap bindings use the real doubled engine rates.");
                await Until(() => ui.CurrentDialog == "" && patron.countdownBadge.activeSelf);
                Check(patron.countdown.text.StartsWith("2× rewards") && !patron.incomeHeading.activeSelf,
                    "Successful completion closes the dialog and puts the timer beside earnings.");
                ClassicImportQA.Viewport(390, 844);
                await Task.Delay(450);
                ClassicImportQA.Capture(Output + "/active-390x844.png");
                var save = new RedesignSaveStore(Path.Combine(ui.driver.GuestProfileRoot, "rocket-raja-v2.save"),
                    ui.Engine.Data, JsonUtility.ToJson, JsonUtility.FromJson<RedesignState>, JsonUtility.FromJson<SaveVersionHeader>);
                var loaded = save.Load().state;
                Check(loaded.bazaarPatronGrants == 1 && loaded.bazaarPatronUntil == expiry,
                    "The two-hour deadline and consumed completion survive decoding the actual saved profile.");

                ui.Open("Achievements");
                var row = ui.achievementRows.Single(x => x.id == "products-1");
                Check(row.reward.text.StartsWith("+10"), "The live achievement ledger quotes double Kaju Katli.");
                var wallet = ui.Engine.State.kajuKatli;
                ui.Handle("ClaimAchievement", row.id);
                Check(ui.Engine.State.kajuKatli.Value == wallet.Value + 10, "Claiming settles the doubled Kaju Katli.");
                ui.Close();
                await Until(() => ui.CurrentDialog == "");
                Check(ui.driver.Command(e =>
                {
                    e.State.completedPrestiges = e.State.fame = 1;
                    e.State.target = ProgressionNumbers.RunTarget(e.State.completedPrestiges, e.State.fame);
                    e.State.eligibleEarnings = e.State.lifetimeEarnings = e.State.target * 4;
                    return e.Save();
                }), "Seed a prestige-eligible run while the timer is active.");
                ui.Open("Prestige");
                var quote = ui.Engine.PreviewPrestige();
                Check(quote.Eligible && patron.prestigeFame.gameObject.activeInHierarchy &&
                    patron.prestigeFame.text.Contains(quote.Fame.digits), "The active prestige review shows the doubled Fame award.");
                var fame = ui.Engine.State.fame;
                var draws = ui.Engine.State.freeCredits;
                wallet = ui.Engine.State.kajuKatli;
                ui.Handle("Prestige", "");
                Check(ui.Engine.State.fame.Value == fame.Value + quote.Fame.Value &&
                    ui.Engine.State.freeCredits.Value == draws.Value + quote.Credits.Value &&
                    ui.Engine.State.kajuKatli.Value == wallet.Value + 200 &&
                    ui.Engine.State.bazaarPatronUntil == expiry, "Prestige grants boosted Fame, free draws and the once-only gift with the timer intact.");
                Check(ui.driver.Command(e => { e.Advance(expiry - e.State.now + 1); return e.Save(); }),
                    "Advance the disposable profile past the saved deadline.");
                await Until(() => !patron.countdownBadge.activeSelf);
                Check(!ui.Engine.BazaarPatronActive && patron.incomeHeading.activeSelf,
                    "Expiry returns the Home earnings header to its normal presentation.");
                Check(ui.driver.Command(e =>
                {
                    e.State.products[0] = 1;
                    return e.Save();
                }), "Stock the new stall for a free visit.");
                provider.Ready = false;
                int adRequests = provider.Requests;
                long completedAds = ui.Engine.State.rewardedAdsCompleted;
                ClassicImportQA.Viewport(360, 540);
                await Task.Delay(350);
                await Visit(patron, free: true);
                ClickInvitation(patron);
                await Task.Delay(350);
                Check(patron.watch.interactable && patron.watchLabel.text == "Claim free" &&
                    !patron.watch.transform.Find("Play icon").gameObject.activeSelf &&
                    !view.scroll.gameObject.activeSelf && patron.detailsLabel.text == "What doubles?",
                    "A free offer opens without ad readiness, with a text-only claim and fresh collapsed details.");
                ClassicImportQA.Capture(Output + "/free-offer-360x540.png");
                ui.Handle("PatronWatch", "");
                ui.Handle("PatronWatch", "");
                Check(ui.Engine.BazaarPatronActive && ui.Engine.State.bazaarPatronGrants == 2 &&
                    ui.Engine.State.bazaarPatronUntil - ui.Engine.State.now > 7199 &&
                    provider.Requests == adRequests && ui.Engine.State.rewardedAdsCompleted == completedAds,
                    "One free claim starts the full boost without showing an ad or advancing the ad achievement.");
                Check(components.All(component => component) &&
                    components.Length == view.root.GetComponentsInChildren<Component>(true).Length
                        + patron.invitation.GetComponentsInChildren<Component>(true).Length,
                    "Offer and invitation retain their saved native components throughout Play Mode.");
                Check(Errors.Count == 0, "No Play Mode errors: " + string.Join(" | ", Errors));
            }
            catch (Exception error) { result = error.ToString(); Debug.LogException(error); }
            finally
            {
                Application.logMessageReceived -= Log;
                File.WriteAllLines(Output + "/native-checks.txt", Checks.Concat(new[] { result }));
                SessionState.SetInt(Running + ".result", result == "PASS" ? 0 : 1);
                EditorApplication.ExitPlaymode();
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
            public void Show(Action<bool, string> completed) { Requests++; Completion = completed; }
            public void Reply(bool completed, string error) => Completion(completed, error);
            public void PrivacyOptions() { }
            public void Dispose() { }
        }
    }
}
