using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicGrandFinaleValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Running = "RocketRaja.GrandFinaleQA";
        const string Output = ".utmp/OpeningStoryUnity";

        static ClassicGrandFinaleValidation() => EditorApplication.playModeStateChanged += Mode;

        public static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Finale validation needs saved Edit Mode.");
            if (Environment.GetCommandLineArgs().Contains("-finale-qa-author"))
                BuildClassicUI.AuthorGrandFinale();
            Directory.CreateDirectory(Output);
            SessionState.SetString(Running + ".previous", SessionState.GetString(Profile, ""));
            SessionState.SetString(Profile, Path.Combine(Path.GetTempPath(), "Finale-QA-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Running, true);
            SessionState.SetInt(Running + ".result", 1);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            if (!Application.isBatchMode) ClassicImportQA.Viewport(390, 844);
            EditorApplication.EnterPlaymode();
        }

        static void Mode(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) Run();
            if (change != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Running, false);
            SessionState.SetString(Profile, SessionState.GetString(Running + ".previous", ""));
            if (Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-finale-qa-exit"))
                EditorApplication.Exit(SessionState.GetInt(Running + ".result", 1));
        }

        static async Task WaitFor(Func<bool> test)
        {
            double deadline = EditorApplication.timeSinceStartup + 27;
            while (!test())
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Waiting for Finale state.");
                await Task.Yield();
            }
        }

        static void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            Debug.Log("Finale PASS " + description);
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
                await WaitFor(() => (app = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()) && app.Ready);
                var ui = app.ui;
                var story = ui.grandFinale;
                Check(story && ui.CurrentDialog == ClassicGrandFinale.IntroRoute &&
                    ui.driver.GuestProfileRoot == SessionState.GetString(Profile, "") && !ui.driver.Session.GameplayInputEnabled,
                    "A new production save opens the authored intro and blocks the stall.");
                Check(story.voice.All(clip => clip && clip.length > 1.5f) &&
                    story.dialogue.clip == story.voice[0] && story.caption.text.Contains(ClassicGrandFinale.SpokenLines[0]),
                    "The first recorded line and its caption start together.");
                Check(ui.dialogs.All(view => view.route != "GrandFinaleJourney") &&
                    !ui.panels.First(view => view.route == "Home").root.transform.Find("Finale objective"),
                    "Main has neither a Journey route nor a separate campaign card on Home.");
                var playback = story.playback.GetComponentInParent<Button>();
                var skipIntro = story.introWindow.Find("Skip intro").GetComponent<Button>();
                var enter = story.enterStall.GetComponent<Button>();
                CheckButtonArt(ui, playback, primary: false);
                CheckButtonArt(ui, skipIntro, primary: false);
                CheckButtonArt(ui, enter, primary: true);
                Click(playback);
                Check(story.playback.text == "Play", "Pause is available during spoken dialogue.");
                Click(playback);
                await WaitFor(() => story.dialogue.clip == story.voice[1]);
                await Task.Delay(850);
                Check(story.caption.text.Contains(ClassicGrandFinale.SpokenLines[1]) && story.keeperArt.color.a > .8f,
                    "The shopkeeper explains selling fireworks and upgrading while the stall scene animates.");
                CheckCaption(story);
                Capture("shopkeeper-390x844");
                await WaitFor(() => story.dialogue.clip == story.voice[2]);
                await Task.Delay(900);
                Check(story.movieTitle.activeInHierarchy && story.introSparks.Any(spark => spark.enabled) &&
                    !story.enterStall.activeInHierarchy && story.caption.text.Contains("final sales goal") &&
                    story.caption.text.Contains("become Rocket Raja"),
                    "The fireworks reveal the final sales goal and the Rocket Raja title before the play button appears.");
                var titleLines = story.movieTitle.GetComponentsInChildren<TMPro.TMP_Text>()
                    .Where(line => line.enabled).ToArray();
                foreach (var line in titleLines) line.ForceMeshUpdate();
                Check(titleLines.Length == 2 && titleLines.All(line => !line.isTextTruncated &&
                    line.textInfo.characterInfo.Any(character => character.isVisible)),
                    "Both title lines render without truncation.");
                CheckCaption(story);
                Capture("finale-390x844");
                if (!Application.isBatchMode) ClassicImportQA.Viewport(360, 540);
                await WaitFor(() => story.enterStall.activeInHierarchy && !story.dialogue.isPlaying);
                CheckCaption(story);
                Capture("finale-360x540");
                Check(story.playback.text == "Replay", "The last frame holds the goal and the option to replay.");
                Click(enter);
                await WaitFor(() => ui.CurrentDialog == "");
                Check(ui.Engine.State.finaleIntroSeen && !story.dialogue.isPlaying && ui.driver.Session.GameplayInputEnabled,
                    "Open your stall saves the intro receipt and stops dialogue.");
                var nextGoal = ui.panels.First(view => view.route == "Home").root.transform.Find("Next display");
                var goalText = ui.textBindings.Single(binding => binding.key == "home-goal").text;
                Check(nextGoal.gameObject.activeInHierarchy && !ui.Engine.CanLightGrandFinale,
                    "Home restores the regular Next Goal and the finale starts locked.");
                await Task.Delay(400);
                Check(ui.panels.First(view => view.route == "Home").root.GetComponent<CanvasGroup>().alpha > .98f,
                    "The normal Home panel is visible after the cinematic handoff.");
                Capture("home-360x540");
                ui.Open("TutorialHelp");
                var help = ui.dialogs.Single(view => view.route == "TutorialHelp");
                var buttons = help.scroll.content.GetComponentsInChildren<ClassicControl>(true);
                var resume = buttons.Single(control => control.action == "TutorialResume").GetComponent<Button>();
                var replay = buttons.Single(control => control.action == "TutorialReplay").GetComponent<Button>();
                var skipTutorial = buttons.Single(control => control.action == "TutorialSkip").GetComponent<Button>();
                CheckButtonArt(ui, resume, primary: true);
                CheckButtonArt(ui, replay, primary: false);
                CheckButtonArt(ui, skipTutorial, primary: false);
                await Task.Delay(400);
                Capture("tutorial-help-360x540");
                Click(resume);
                await WaitFor(() => ui.CurrentDialog == "" && ui.CurrentTab == "Home");
                ui.Handle("TutorialObjective", "");
                Check(ui.CurrentTab == "Player" && ui.Engine.TutorialActive, "The regular goal opens the tutorial's Salesmanship step.");
                ui.SetTab("Home");
                Check(ui.driver.Command(e =>
                {
                    e.State.completedPrestiges = e.State.fame = RedesignEngine.FinaleDistrictPrestiges;
                    e.State.secondPrestigeGift = true;
                    e.State.target = ProgressionNumbers.RunTarget(e.State.completedPrestiges, e.State.fame);
                    e.State.eligibleEarnings = e.State.target;
                    return e.Save();
                }), "Disposable finale fixture reaches the existing sales target.");
                await WaitFor(() => nextGoal.gameObject.activeInHierarchy && goalText.text == ClassicGrandFinale.LightAction);
                nextGoal.GetComponent<ClassicControl>().Invoke();
                Check(ui.Engine.State.grandFinaleLit && !ui.Engine.LightGrandFinale() &&
                    ui.festivalFeel.milestone.text.Contains("Rocket Raja"), "The Home goal completes the finale and celebrates the title once.");
                Check(ui.CurrentDialog == "" && ui.driver.Session.GameplayInputEnabled, "The player can keep running the stall after lighting the finale.");
                Check(ui.driver.ResetDevelopmentGame(), "A second isolated fixture is ready to test skipping.");
                await WaitFor(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute);
                Click(skipIntro);
                await WaitFor(() => ui.CurrentDialog == "");
                Check(ui.Engine.State.finaleIntroSeen && ui.Engine.TutorialActive && !story.dialogue.isPlaying,
                    "Skipping opens the normal tutorial and remembers the choice.");
                SessionState.SetInt(Running + ".result", 0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            finally { EditorApplication.ExitPlaymode(); }
        }

        static void CheckCaption(ClassicGrandFinale story)
        {
            Canvas.ForceUpdateCanvases();
            story.caption.ForceMeshUpdate();
            var rendered = story.caption.GetRenderedValues(onlyVisibleCharacters: true);
            Check(!story.caption.isTextTruncated && rendered.y <= story.caption.rectTransform.rect.height + 1,
                "The spoken caption fits its panel without clipping.");
        }

        static void CheckButtonArt(ClassicUI ui, Button button, bool primary)
        {
            var face = (Image)button.targetGraphic;
            Check(face.sprite == (primary ? ui.popupPrimary : ui.popupSecondary) && face.type == Image.Type.Sliced &&
                face.gameObject == button.gameObject && face.raycastTarget,
                button.name + " uses the shared framed button artwork and an active touch target.");
        }

        static void Click(Button button)
        {
            Check(button.gameObject.activeInHierarchy && button.IsInteractable(), button.name + " is available for input.");
            button.onClick.Invoke();
        }
    }
}
