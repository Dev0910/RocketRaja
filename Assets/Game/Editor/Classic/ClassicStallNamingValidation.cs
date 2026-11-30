using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicStallNamingValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Running = "RocketRaja.StallNamingQA";

        static ClassicStallNamingValidation() => EditorApplication.playModeStateChanged += ModeChanged;

        public static void RunBatch()
        {
            SessionState.SetString(Running + ".previous", SessionState.GetString(Profile, ""));
            SessionState.SetString(Profile, Path.Combine(Path.GetTempPath(), "RocketRaja-NamingQA-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Running, true);
            SessionState.SetInt(Running + ".exit", 1);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            EditorApplication.EnterPlaymode();
        }

        static void ModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) Validate();
            if (change != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Running, false);
            SessionState.SetString(Profile, SessionState.GetString(Running + ".previous", ""));
            EditorApplication.Exit(SessionState.GetInt(Running + ".exit", 1));
        }

        static async void Validate()
        {
            try
            {
                ClassicUI ui = null;
                await Until(() =>
                {
                    ui = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()?.ui;
                    return ui && ui.application && ui.application.Ready;
                });
                Check(ui.Engine.TutorialActive && ui.CurrentDialog != "Naming", "Fresh tutorial starts before the naming prompt.");
                await DismissFinaleIntro(ui);

                ui.Open("TutorialHelp");
                Check(ui.CurrentDialog == "TutorialHelp", "Tutorial Help opened.");
                ui.Handle("TutorialSkip", "");
                await Until(() => ui.CurrentDialog == "Naming");
                var naming = ui.dialogs.Single(view => view.route == "Naming");
                var back = naming.window.Find("Back").GetComponentInChildren<TMP_Text>(true);
                Check(back.text == "Later" && ui.nameInput.text == "", "Automatic naming asks for an actual shop name and offers Later.");
                back.GetComponentInParent<ClassicControl>().Invoke();
                await Until(() => ui.CurrentDialog == "");
                var saved = Load(ui);
                Check(saved.storeNamePromptHandled && saved.storeName == "", "Later is saved with the default display name.");

                ui.Open("Settings");
                ui.Open("Naming");
                Check(back.text == "Back", "Settings keeps the existing Back action.");
                ui.nameInput.text = "Festival Lane";
                ui.Handle("Rename", "");
                await Until(() => ui.CurrentDialog == "Settings");
                saved = Load(ui);
                Check(saved.storeName == "Festival Lane", "Saving a name persists it in the local profile.");

                ui.SetTab("Home");
                Check(ui.driver.ResetDevelopmentGame(), "A second isolated fixture is ready.");
                await DismissFinaleIntro(ui);
                Check(ui.driver.Command(engine =>
                {
                    var tutorial = engine.State.tutorial;
                    tutorial.progress |= TutorialProgress.TalentDone;
                    tutorial.cardId = engine.Data.Cards[0].id;
                    tutorial.cardAfter = 1;
                    tutorial.Show(TutorialNote.CardBenefit);
                    return engine.Save();
                }), "Final Talent tip fixture saved.");
                await Until(() => ui.tutorial.bubble.gameObject.activeInHierarchy &&
                    ui.Engine.State.tutorial.presented == ui.Engine.State.tutorial.serial);
                Check(ui.CurrentTab == "Home" && ui.CurrentDialog != "Naming", "Stall naming waits while the last tip is active.");
                ui.tutorial.dismiss.onClick.Invoke();
                await Until(() => ui.CurrentDialog == "Naming");
                ui.nameInput.text = "Lantern House";
                ui.Handle("Rename", "");
                await Until(() => ui.CurrentDialog == "");
                saved = Load(ui);
                Check(saved.storeNamePromptHandled && saved.storeName == "Lantern House", "Naming after tutorial completion saves once.");
                Debug.Log("PASS Classic stall naming validation");
                SessionState.SetInt(Running + ".exit", 0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            finally
            {
                EditorApplication.ExitPlaymode();
            }
        }

        static async Task DismissFinaleIntro(ClassicUI ui)
        {
            if (!ui.Engine.GrandFinaleIntroPending && ui.CurrentDialog != ClassicGrandFinale.IntroRoute) return;
            await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute);
            ui.Close();
            await Until(() => ui.CurrentDialog == "");
        }

        static RedesignState Load(ClassicUI ui)
        {
            var store = new RedesignSaveStore(Path.Combine(ui.driver.GuestProfileRoot, "rocket-raja-v2.save"),
                RedesignRuntimeContent.Load(), JsonUtility.ToJson, JsonUtility.FromJson<RedesignState>,
                JsonUtility.FromJson<SaveVersionHeader>);
            return store.Load().state;
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("PASS " + message);
        }

        static async Task Until(Func<bool> ready)
        {
            double deadline = EditorApplication.timeSinceStartup + 20;
            while (!ready())
            {
                if (EditorApplication.timeSinceStartup >= deadline)
                    throw new TimeoutException("Waiting for Classic stall naming state.");
                await Task.Delay(30);
            }
        }
    }
}
