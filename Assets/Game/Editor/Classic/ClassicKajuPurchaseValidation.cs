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
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicKajuPurchaseValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Test = "RocketRaja.KajuPurchaseQA";

        static ClassicKajuPurchaseValidation() => EditorApplication.playModeStateChanged += OnMode;

        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run this validation in Unity batch mode");
            var root = Path.Combine(Path.GetTempPath(), "RocketRaja-ClassicKK-" + Guid.NewGuid().ToString("N"));
            var state = RedesignState.Fresh(RedesignRuntimeDriver.Utc);
            state.finaleIntroSeen = true;
            state.kajuKatli = 220;
            Save(root, RedesignRuntimeContent.Load()).Save(state);
            SessionState.SetString(Profile, root);
            SessionState.SetBool(Test, true);
            SessionState.SetInt(Test + ".exit", 1);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            EditorApplication.EnterPlaymode();
        }

        static RedesignSaveStore Save(string root, RedesignCatalog catalog) => new RedesignSaveStore(
            Path.Combine(root, "rocket-raja-v2.save"), catalog, JsonUtility.ToJson,
            JsonUtility.FromJson<RedesignState>, JsonUtility.FromJson<SaveVersionHeader>);

        static void OnMode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Test, false)) return;
            if (mode == PlayModeStateChange.EnteredPlayMode) Validate();
            if (mode != PlayModeStateChange.EnteredEditMode) return;
            SessionState.EraseBool(Test);
            SessionState.EraseString(Profile);
            EditorApplication.Exit(SessionState.GetInt(Test + ".exit", 1));
        }

        static async void Validate()
        {
            try
            {
                ClassicApplication app = null;
                double deadline = EditorApplication.timeSinceStartup + 30;
                while (!(app = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()) || !app.Ready)
                {
                    if (EditorApplication.timeSinceStartup >= deadline) throw new TimeoutException("Waiting for production Classic");
                    await Task.Delay(40);
                }
                var ui = app.ui;
                Check(!ui.isolatedPreview && ui.driver.GuestProfileRoot == SessionState.GetString(Profile, ""),
                    "Production Classic loaded the disposable local profile");
                ui.SetTab("Shop");
                var controls = ui.GetComponentsInChildren<ClassicControl>(true);
                var packs = controls.Where(c => c.action == "Purchase").ToArray();
                Check(packs.Length == 4 && packs.All(c => !c.GetComponent<Button>().interactable &&
                    c.GetComponentInChildren<TMP_Text>(true).text == "Unavailable"), "All four production pack controls fail closed without store configuration");
                ui.Handle("Purchase", "0");
                ui.Handle("PurchaseResult", "delivered");
                Check(ui.CurrentDialog == "" && ui.Engine.State.kajuKatli.Value == 220 && !ui.Engine.State.HasDevelopmentShop,
                    "Direct pack and simulator actions cannot bypass the checkout gate");

                // Exercise the real saved review controls with no billing provider present.
                ui.Open("Purchase");
                var outcomes = controls.Where(c => c.action == "PurchaseResult").ToArray();
                Check(ui.CurrentDialog == "Purchase" && outcomes.Count(c => c.gameObject.activeInHierarchy) == 1 &&
                    outcomes.All(c => !c.gameObject.activeInHierarchy || !c.GetComponent<Button>().interactable),
                    "Production review hides simulator choices and disables unavailable checkout");
                var review = ui.dialogs.Single(v => v.route == "Purchase");
                Check(review.root.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("clearing app data", StringComparison.OrdinalIgnoreCase) &&
                    t.text.Contains("75% Common") && t.text.Contains("3% Legendary")), "Saved review shows installation limits and draw odds");

                // Apply an explicitly synthetic server snapshot through the production save and view owners.
                const string uid = "kk-ui-fixture";
                string install = new string('a', 32);
                Check(ui.driver.Command(e => e.BindDeviceKajuWallet(uid, install)), "The Unity codec persists the device wallet binding");
                var snapshot = new DeviceKajuSnapshot { uid = uid, revision = "1", grants = "1000", revoked = "0" };
                Check(ui.driver.Command(e => e.ApplyDeviceKajuSnapshot(uid, install, snapshot, 1)) &&
                    ui.driver.Command(e => e.ApplyDeviceKajuSnapshot(uid, install, snapshot, 1)), "Unity applies and then deduplicates the same verified revision");
                var saved = Save(ui.driver.GuestProfileRoot, ui.Engine.Data).Load().state;
                Check(saved.kajuKatli.Value == 1220 && saved.deviceKajuWallet.remaining.Value == 1000 &&
                    ui.textBindings.Single(b => b.key == "shop-kk").text.text.Replace(",", "").Contains("1220"),
                    "The saved guest wallet and Shop display the combined balance once");
                SessionState.SetInt(Test + ".exit", 0);
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { EditorApplication.ExitPlaymode(); }
        }

        static void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            Debug.Log("KK PASS " + description);
        }
    }
}
