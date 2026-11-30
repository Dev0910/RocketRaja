using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Cloud;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicDailyLoginValidation
    {
        const string Key = "RocketRaja.DailyLoginValidation";
        const string Output = ".utmp/daily-login-native";
        const int Day = 86400;
        static readonly List<string> Report = new List<string>();

        static ClassicDailyLoginValidation() => EditorApplication.playModeStateChanged += OnModeChanged;

        public static void StartAndExit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Start Daily Login validation from saved Edit Mode.");
            Directory.CreateDirectory(Output);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetInt(Key + ".Code", 1);
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnModeChanged(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode) Validate();
            if (mode != PlayModeStateChange.EnteredEditMode) return;
            SessionState.EraseBool(Key);
            EditorApplication.Exit(SessionState.GetInt(Key + ".Code", 1));
        }

        static async void Validate()
        {
            Report.Clear();
            var errors = new List<string>();
            void RecordError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message);
            }
            Application.logMessageReceived += RecordError;
            try
            {
                var root = Path.Combine(Path.GetTempPath(), "RocketRaja-DailyLoginQA-" + Guid.NewGuid().ToString("N"));
                var catalog = RedesignRuntimeContent.Load();
                var store = new RedesignSaveStore(Path.Combine(root, "rocket-raja-v2.save"), catalog, JsonUtility.ToJson,
                    JsonUtility.FromJson<RedesignState>, JsonUtility.FromJson<SaveVersionHeader>);
                var state = RedesignState.Fresh(RedesignRuntimeDriver.Utc);
                state.products[0] = 10;
                state.tutorial.skipped = true;
                state.finaleIntroSeen = true;
                state.storeName = "DIWALI DUKAAN";
                state.storeNamePromptHandled = true;
                new RedesignEngine(catalog, state, store.Save).Save();

                var coordinator = new RedesignAccountCoordinator(new ClassicProductionValidation.FixtureAuth(),
                    new RedesignAccountPlayValidation.FixtureCloud(), catalog, root, "daily-login-fixture", JsonUtility.ToJson,
                    JsonUtility.FromJson<RedesignState>, JsonUtility.FromJson<SaveVersionHeader>,
                    JsonUtility.ToJson, JsonUtility.FromJson<AccountCheckpoint>, () => Time.realtimeSinceStartupAsDouble,
                    () => RedesignRuntimeDriver.Utc);
                var host = RedesignSessionHost.Ensure();
                host.ConfigureFixture(coordinator, root);
                await host.ReturnToGuestAsync(false);
                ClassicImportQA.Viewport(390, 844);
                host.EnterMain();
                await Until(() => UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()?.Ready == true, "Main initialization");
                var ui = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>().ui;
                ui.driver.enabled = false;
                var calendar = ui.dailyLogin;
                var dialog = ui.dialogs.Single(view => view.route == ClassicDailyLogin.Route);
                Check(ui.gameObject.scene.path == "Assets/Scenes/Main.unity" && calendar.days.Length == 7, "Saved Main contains the seven-day calendar");
                Check(dialog.window.Find("Painted gold and cobalt frame") && calendar.kajuArt.name == "festival-kaju-seal",
                    "Native artwork uses the shared popup frame and festival reward seal");
                var paper = dialog.window.Find("Inset parchment").GetComponent<Image>();
                var windowHit = dialog.window.GetComponent<Image>();
                Check(paper.rectTransform.offsetMin == Vector2.one * 4 && paper.rectTransform.offsetMax == -Vector2.one * 4 &&
                    !paper.raycastTarget && windowHit.color.a == 0 && windowHit.raycastTarget,
                    "Parchment fits inside the painted border and the window retains its hit target");
                Check(calendar.days.Select(tile => tile.button.transform.parent).Distinct().Count() == 2 &&
                    calendar.days[6].button.transform.parent == calendar.days[4].button.transform.parent,
                    "Calendar is authored in two rows with Sunday beside Friday and Saturday");

                var engine = ui.Engine;
                ui.driver.Command(e => { e.Advance((7 - e.DailyLoginToday) % 7 * Day); return true; });
                Check(engine.DailyLoginToday == 0, "Disposable fixture moved to Monday UTC");
                var entry = calendar.entry.GetComponent<Button>();
                Click(entry);
                Check(ui.CurrentDialog == ClassicDailyLogin.Route && calendar.readyMarker.activeSelf, "Home calendar opens with an unclaimed reward");
                var beforeFree = engine.State.kajuKatli.Value;
                Click(calendar.collect);
                Check(engine.State.kajuKatli.Value == beforeFree + 5 && calendar.days[0].phase.text == "Claimed" &&
                    !calendar.readyMarker.activeSelf && !calendar.todayActions.activeSelf, "The free claim grants 5 KK and updates the tile and Home marker");
                ui.Handle("DailyLoginClaim", "Double");
                Check(engine.State.kajuKatli.Value == beforeFree + 5, "The free and ad choices share one claim");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "close after Monday");
                ui.driver.Command(e => { e.Advance(2 * Day); return true; });

                Click(entry);
                await Task.Delay(450);
                Report.Add("Wednesday fixture at " + Screen.width + " × " + Screen.height);
                string[] phases = { "Claimed", "Missed", "Today", "Locked", "Locked", "Locked", "Locked" };
                Check(calendar.days.Select(tile => tile.phase.text).SequenceEqual(phases) &&
                    calendar.days.Take(4).Select(tile => tile.phaseIcon.sprite).Distinct().Count() == 4, "All four states have distinct live words and symbols");
                Check(calendar.days[2].selected.activeSelf && calendar.selectedTitle.text == "Today · Wednesday" &&
                    calendar.selectedReward.text == "10 Kaju Katli" && calendar.selectedIcon.sprite == calendar.kajuArt,
                    "Wednesday opens selected with its real reward and artwork");
                Check(calendar.collect.interactable && !calendar.doubleAd.interactable && calendar.adLabel.text == "Ad unavailable" &&
                    ((Image)calendar.doubleAd.targetGraphic).sprite == ui.disabledButton && calendar.adAmount.text == "20 KK · 2×",
                    "An unavailable ad stays visibly disabled and preserves the free claim");
                FitLabels(dialog, "tall popup");
                float height = dialog.window.rect.height;
                ClassicImportQA.Capture(Output + "/01-wednesday-390x844.png");

                Click(calendar.days[6].button);
                Check(calendar.selectedTitle.text == "Locked · Sunday" && calendar.selectedReward.text == "1 Talent pull" &&
                    calendar.selectedIcon.sprite == calendar.talentArt && !calendar.todayActions.activeSelf &&
                    !calendar.pastActions.activeSelf && calendar.days[2].phase.text == "Today" &&
                    Mathf.Approximately(height, dialog.window.rect.height), "A future day previews its reward and keeps the window size and Today state");

                var ads = new ClassicOfflineTimelineValidation.TestAds();
                ui.SetOfflineAdProvider(ads);
                Click(calendar.days[1].button);
                ClassicImportQA.Viewport(360, 540);
                await Task.Delay(500);
                Check(calendar.selectedTitle.text == "Missed · Tuesday" && calendar.recover.IsInteractable() &&
                    calendar.selectedIcon.sprite == calendar.boostArt && !calendar.todayActions.activeSelf,
                    "Missed Tuesday offers the recovery ad and shows the earnings boost");
                FitLabels(dialog, "compact recovery popup");
                Check(((RectTransform)calendar.recover.transform).rect.height >= 48 &&
                    dialog.scroll.viewport.rect.height > 225, "Compact recovery keeps the action reachable and calendar scrollable");
                ClassicImportQA.Capture(Output + "/02-recovery-360x540.png");

                Click(calendar.recover);
                Check(!calendar.recover.interactable && calendar.status.text == "Watching ad…", "An in-progress recovery blocks duplicate requests");
                ads.Callback(false, null);
                Check(engine.DailyLoginStatus(1) == DailyLoginDayState.Missed && calendar.recover.interactable, "A cancelled ad leaves recovery available");
                Click(calendar.recover);
                var callback = ads.Callback;
                callback(true, null);
                callback(true, null);
                Check(engine.DailyLoginStatus(1) == DailyLoginDayState.Collected &&
                    Math.Abs(engine.State.dailyLoginCashUntil - engine.State.now - 3600) < 1 &&
                    calendar.days[1].phase.text == "Claimed", "Recovery grants one hour of boosted earnings once");

                Click(calendar.days[2].button);
                Check(calendar.doubleAd.interactable && calendar.adLabel.text == "Watch ad · 2×" && calendar.adAmount.text == "20 KK",
                    "An available ad shows the exact doubled offer");
                ClassicImportQA.Capture(Output + "/03-ad-ready-360x540.png");
                var beforeAd = engine.State.kajuKatli.Value;
                Click(calendar.doubleAd);
                Check(!calendar.collect.interactable && !calendar.doubleAd.interactable &&
                    engine.State.kajuKatli.Value == beforeAd, "Starting the ad blocks a free claim and does not pay before completion");
                callback = ads.Callback;
                callback(true, null);
                callback(true, null);
                Check(engine.State.kajuKatli.Value == beforeAd + 20 && calendar.days[2].phase.text == "Claimed" &&
                    store.Load().state.kajuKatli.Value == beforeAd + 20, "The verified ad applies twenty KK exactly once and persists the grant");

                ui.Close();
                await Until(() => ui.CurrentDialog == "", "close calendar");
                Check(!dialog.root.activeSelf && ui.CurrentTab == "Home", "Closing returns to Home");
                Check(errors.Count == 0, "No runtime errors: " + string.Join(" | ", errors));
                Report.Add("PASS: " + Report.Count(line => line.StartsWith("PASS ")) + " Daily Login Unity checks");
                SessionState.SetInt(Key + ".Code", 0);
            }
            catch (Exception error)
            {
                Report.Add("FAIL: " + error);
                Debug.LogException(error);
            }
            finally
            {
                Application.logMessageReceived -= RecordError;
                File.WriteAllLines(Output + "/Validation.txt", Report);
                EditorApplication.ExitPlaymode();
            }
        }

        static void FitLabels(ClassicView dialog, string description)
        {
            Canvas.ForceUpdateCanvases();
            var labels = dialog.window.GetComponentsInChildren<TMP_Text>().Where(label => label.enabled && label.text.Length > 0).ToArray();
            foreach (var label in labels) label.ForceMeshUpdate();
            var overflow = labels.Where(label => label.isTextOverflowing).Select(label => label.text).ToArray();
            Check(overflow.Length == 0, description + " text fits" + (overflow.Length == 0 ? "" : " [" + string.Join(", ", overflow) + "]"));
        }

        static async Task Until(Func<bool> condition, string label)
        {
            double deadline = EditorApplication.timeSinceStartup + 25;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup >= deadline) throw new TimeoutException(label);
                await Task.Delay(50);
            }
        }

        static void Click(Button button)
        {
            if (!button.gameObject.activeInHierarchy || !button.IsInteractable())
                throw new InvalidOperationException(button.name + " is not available.");
            button.onClick.Invoke();
        }

        static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            Report.Add("PASS " + label);
        }
    }
}
