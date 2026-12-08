using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicTutorialPlayValidation
    {
        const string Key="RocketRaja.TutorialQA.", ProfileKey="RocketRaja.LocalOnlyQA.Profile";
        public const string Folder="Documentation/Implementation/Tutorial";
        static bool BatchCheck => Environment.GetCommandLineArgs().Contains("-tutorial-qa-exit");
        static string Evidence => !BatchCheck ? Folder : Environment.GetCommandLineArgs().Contains("-tutorial-qa-voice")
            ? ".utmp/opening-voice-review/production-work/tutorial-checks" : ".utmp/home-goal-shortcut";
        static readonly List<string> checks=new List<string>();
        static ClassicUI ui;
        static HashSet<string> identities;
        static ClassicTutorialPlayValidation(){EditorApplication.playModeStateChanged+=Mode;}
        public static string Start()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)throw new InvalidOperationException("Ready Edit Mode required");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene first");
            if(SessionState.GetBool(Key+"Running",false))return "Already running";
            Directory.CreateDirectory(Evidence+"/Renders");
            string root=Path.Combine(Path.GetTempPath(),"ClassicTutorialPlay-"+Guid.NewGuid().ToString("N"));
            SessionState.SetString(Key+"OldProfile",SessionState.GetString(ProfileKey,""));
            SessionState.SetString(ProfileKey,root);SessionState.SetBool(Key+"Running",true);
            SessionState.SetInt(Key+"Result",1);
            File.WriteAllText(Evidence+"/PlayChecks.txt","RUNNING production Bootstrap → Main with disposable profile "+root+"\n");
            EditorSceneManager.playModeStartScene=null;EditorSceneManager.OpenScene(ClassicProductionAuthoring.Bootstrap);
            ClassicImportQA.Viewport(360,640);EditorApplication.EnterPlaymode();return "Started isolated production tutorial checks: "+root;
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key+"Running",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)Run();
            if(state==PlayModeStateChange.EnteredEditMode){
                SessionState.SetString(ProfileKey,SessionState.GetString(Key+"OldProfile",""));SessionState.SetBool(Key+"Running",false);
                if(BatchCheck){EditorApplication.Exit(SessionState.GetInt(Key+"Result",1));return;}
                EditorApplication.delayCall+=()=>{EditorSceneManager.OpenScene(ClassicProductionAuthoring.Bootstrap);EditorSceneManager.OpenScene(ClassicProductionAuthoring.Main,OpenSceneMode.Additive);};
            }
        }
        static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException("FAIL "+label);checks.Add("PASS "+label);File.AppendAllText(Evidence+"/PlayChecks.txt","PASS "+label+"\n");}
        static async Task Until(Func<bool> condition)
        {
            double end=EditorApplication.timeSinceStartup+25;
            while(!condition()) {if(EditorApplication.timeSinceStartup>end)throw new TimeoutException("Tutorial state did not settle");await Task.Delay(50);}
        }
        static async Task Recover()
        {
            for(int i=0;i<5&&!ui.application.Ready;i++){ui.application.Retry();await Task.Delay(250);}
            await Until(()=>ui.application.Ready);
        }
        static async Task Click(string action,string arg="")
        {
            var c=ui.GetComponentsInChildren<ClassicControl>(true).First(x=>x.action==action&&x.parameter==arg&&x.gameObject.activeInHierarchy);
            Check(c.GetComponent<Button>().IsInteractable(),"Authored control enabled: "+action+":"+arg);
            c.GetComponent<Button>().onClick.Invoke();await Task.Delay(200);
            if(!ui.application.Ready)await Recover();
        }
        static async Task Capture(string name){await Task.Delay(350);ClassicImportQA.Capture(Evidence+"/Renders/"+name+".png");if(ui.tutorial.bubble.gameObject.activeInHierarchy)Check(!ui.tutorial.title.isTextOverflowing&&!ui.tutorial.copy.isTextOverflowing,"Live dialogue text fits: "+name);}
        static async Task ClickHomeGoal(string tab, string dialog="", Button target=null)
        {
            ui.SetTab("Home");
            await Task.Delay(300);
            Canvas.ForceUpdateCanvases();
            var shortcut=(RectTransform)ui.tutorial.objectiveRoot.transform.Find("Home goal shortcut");
            var pointer=new PointerEventData(EventSystem.current)
            {
                button=PointerEventData.InputButton.Left,
                position=RectTransformUtility.WorldToScreenPoint(null,shortcut.TransformPoint(shortcut.rect.center))
            };
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            Check(hits.Count>0 && hits[0].gameObject.transform.IsChildOf(shortcut), "Home information button receives the click");
            var revision=ui.Engine.State.commandRevision;
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
            Check(ui.CurrentTab==tab && ui.CurrentDialog==dialog && ui.Engine.State.commandRevision.Equals(revision),
                "Home information opens "+(dialog==""?tab:dialog)+" without committing a gameplay action");
            if(!target)return;
            await Task.Delay(300);
            Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)target.transform;
            var viewport=rect.GetComponentInParent<ScrollRect>().viewport;
            Check(viewport.rect.Contains(viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.center))),
                target.name+" is visible at the shortcut destination");
        }
        static async Task Note(TutorialNote note,string tab)
        {
            await Until(()=>ui.Engine.State.tutorial.note==note&&ui.CurrentTab==tab&&ui.tutorial.bubble.gameObject.activeInHierarchy);
        }
        static async Task Dismiss(){ui.tutorial.dismiss.onClick.Invoke();await Task.Delay(200);if(!ui.application.Ready){await Recover();ui.tutorial.dismiss.onClick.Invoke();await Task.Delay(200);}}
        static void PointerCenter()
        {
            var t=ui.tutorial;Check(t.hand.gameObject.activeInHierarchy&&t.Target,"Hand appears for the available CTA");
            float error=Vector3.Distance(t.hand.position,t.Target.TransformPoint(t.Target.rect.center));
            Check(error<.1f,"Opaque fingertip pivot is at CTA center (error "+error.ToString("F4")+")");
            Check(!t.hand.GetComponent<Image>().raycastTarget,"Decorative hand passes all input through");
        }
        static void Tap()
        {
            var p=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,ui.tutorial.tapBanner.position),pointerId=-1};
            ui.tapTarget.OnPointerDown(p);ui.tapTarget.OnPointerUp(p);
        }
        static async Task CheckTabRetention()
        {
            ui.SetTab("Products");
            ui.Open("Settings");
            await Task.Delay(300);
            if (!ui.Engine.State.reducedMotion) await Click("Setting", "motion");
            Check(ui.Engine.State.reducedMotion && ui.CurrentTab=="Products" && ui.CurrentDialog=="Settings",
                "Changing motion preferences leaves both Settings and the underlying Products tab open");
            ui.Close();
            await Until(()=>ui.CurrentDialog=="");
            Check(ui.CurrentTab=="Products","Closing Settings returns to Products");

            Check(ui.driver.Command(e=>{e.State.freeCredits=4;return e.Save();}), "Disposable profile has enough draws to exercise the five-card reveal");
            ui.SetTab("Legacy");
            var collection = ui.panels.Single(view=>view.route=="Legacy").scroll;
            Canvas.ForceUpdateCanvases();
            collection.StopMovement();
            collection.verticalNormalizedPosition = .52f;
            var scrollPosition = collection.verticalNormalizedPosition;
            var before = ui.Engine.State.cardLevels.Sum(level=>(int)level.Value);
            await Click("Draw","5");
            for (int i=0;i<5;i++) await Click("ContinueReveal");
            Check(ui.CurrentTab=="Legacy" && ui.CurrentDialog=="" && !ui.Engine.State.reveal.pending &&
                ui.Engine.State.freeCredits.IsZero && ui.Engine.State.cardLevels.Sum(level=>(int)level.Value)==before+5 &&
                Mathf.Abs(collection.verticalNormalizedPosition-scrollPosition)<.01f,
                "Finishing five results keeps Talent at the same scroll position and grants the cards once");

            ui.SetTab("Products");
            using (var locked=new FileStream(Path.Combine(ui.driver.GuestProfileRoot,"rocket-raja-v2.save"),FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                Check(!ui.driver.Command(e=>e.ToggleSetting("motion")),"The isolated file lock rejects the save");
                await Until(()=>ui.CurrentDialog=="SaveRecovery");
                Check(ui.CurrentTab=="Products","Save recovery overlays the selected tab");
            }
            await Recover();
            await Until(()=>ui.CurrentDialog=="");
            Check(ui.CurrentTab=="Products" && ui.driver.Session.GameplayInputEnabled,
                "Successful save retry restores interaction on Products");
        }
        static async void Run()
        {
            checks.Clear();
            try {
                await Until(()=>UnityEngine.Object.FindAnyObjectByType<ClassicApplication>());
                ui=UnityEngine.Object.FindAnyObjectByType<ClassicApplication>().ui;await Recover();
                if (ui.CurrentDialog == ClassicGrandFinale.IntroRoute || ui.Engine.GrandFinaleIntroPending)
                {
                    await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute);
                    ui.Close();
                    await Until(() => ui.CurrentDialog == "");
                }
                identities=new HashSet<string>(ui.GetComponentsInChildren<Component>(true).Select(c=>c.GetEntityId().ToString()),StringComparer.Ordinal);
                await Note(TutorialNote.Welcome,"Home");PointerCenter();await Capture("01-welcome-360x640");
                var voice = ui.tutorial.voiceSource;
                var notes = (TutorialNote[])Enum.GetValues(typeof(TutorialNote));
                Check(voice && notes.Skip(1).All(note => ui.tutorial.noteVoices[(int)note] is { } clip &&
                    clip && clip.name == note.ToString() && clip.length > 1f) &&
                    voice.clip == ui.tutorial.noteVoices[(int)TutorialNote.Welcome] && voice.isPlaying &&
                    !ui.grandFinale.dialogue.isPlaying, "Welcome plays its bound voice after the opening stops");
                Check(ui.driver.Command(e => e.ToggleSetting("sound")), "Sound can be muted during a note");
                await Until(() => !voice.clip && !voice.isPlaying);
                Check(ui.driver.Command(e => e.ToggleSetting("sound")), "Sound can be restored for later notes");
                Tap();await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.None);
                Check(ui.Engine.State.manualTaps.Value==1,"Opening tap collapses dialogue without requiring dismissal");
                for(int i=0;i<9;i++)Tap();
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Training);
                Check(ui.CurrentTab=="Home","An earned training tip leaves the current tab open");
                await ClickHomeGoal("Player",target:ui.tutorial.training);
                await Note(TutorialNote.Training,"Player");PointerCenter();await Capture("02-training-360x640");
                Check(voice.clip == ui.tutorial.noteVoices[(int)TutorialNote.Training] && voice.isPlaying,
                    "Training plays its own dialogue");
                ui.SetTab("Products");await Task.Delay(250);Check(!ui.tutorial.bubble.gameObject.activeSelf,"Free navigation hides a note belonging to a different tab");
                Check(!voice.clip && !voice.isPlaying, "Tutorial voice stops when its note is hidden");
                ui.SetTab("Player");await Task.Delay(250);Check(ui.tutorial.bubble.gameObject.activeSelf,"Returning to the target tab retains the pending note");
                Check(!voice.isPlaying, "Returning to the same note does not replay its voice");
                var old=ui.Engine.State.cash;await Dismiss();Check(ui.Engine.State.tapLevel==0&&ui.Engine.State.cash.CompareTo(old)==0,"Dialogue tap does not execute training");
                ui.SetTab("Home");Tap();await Task.Delay(200);Check(ui.CurrentTab=="Home","Later taps do not repeat Player introduction");
                await ClickHomeGoal("Player",target:ui.tutorial.training);await Click("BuyLevels","-1");await Note(TutorialNote.TrainingResult,"Player");await Capture("03-training-result");await Dismiss();
                ui.SetTab("Home");
                while(!ui.Engine.LevelQuote(0,1).affordable)Tap();
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Product);
                Check(ui.CurrentTab=="Home","An affordable shelf leaves Home open until the player follows the shortcut");
                await ClickHomeGoal("Products",target:ui.products[0].buy);
                await Note(TutorialNote.Product,"Products");PointerCenter();await Capture("04-product-360x640");
                ClassicImportQA.Viewport(390,844);await Capture("04-product-390x844");PointerCenter();
                ClassicImportQA.Viewport(360,540);await Capture("04-product-360x540");PointerCenter();
                ClassicImportQA.Viewport(360,640);await Task.Delay(200);
                await ClickHomeGoal("Products",target:ui.products[0].buy);
                await Click("BuyLevels","0");await Note(TutorialNote.ProductResult,"Products");await Dismiss();
                int firstProductLevel=ui.Engine.State.products[0];
                Check(firstProductLevel==1&&ui.CurrentTab=="Products"&&ui.CurrentDialog=="","First stocking stays on Products through the tutorial receipt and its dismissal");
                await Click("Navigate","ProductDetail:0");
                var productView=ui.dialogs.Single(v=>v.route=="ProductDetail");
                await Task.Delay(200);Canvas.ForceUpdateCanvases();
                Check(!productView.scroll.enabled&&!productView.scroll.content.Find("Exact price")
                    &&productView.scroll.content.rect.height<=productView.scroll.viewport.rect.height+.5f,"Product details fit without scrolling");
                ui.Close();await Task.Delay(200);Check(ui.CurrentDialog==""&&ui.Engine.State.products[0]==firstProductLevel,"Reviewing Product Detail leaves product ownership unchanged");ui.SetTab("Home");
                // Accelerated elapsed time uses the authoritative engine rate; no cash is seeded.
                ui.Engine.Advance(Amount.Ratio(ui.Engine.UpgradeCost(RedesignEngine.TutorialUpgrade),ui.Engine.NormalIncome())+.1);
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Upgrade);
                Check(ui.CurrentTab=="Home","An available upgrade leaves the current tab open");
                var upgrade=ui.nextUpgrades.Single(row=>row.root.activeSelf&&row.control.parameter==RedesignEngine.TutorialUpgrade);
                await ClickHomeGoal("Player",target:upgrade.buy);
                await Note(TutorialNote.Upgrade,"Player");PointerCenter();await Capture("05-upgrade");
                await Click("BuyUpgrade",RedesignEngine.TutorialUpgrade);await Note(TutorialNote.UpgradeResult,"Player");await Dismiss();
                ui.SetTab("Home");await Task.Delay(250);
                if(ui.CurrentTab=="Home"&&ui.tutorial.objective.text.Contains("check Player"))
                {
                    await ClickHomeGoal("Player");ui.SetTab("Home");await Task.Delay(200);
                }
                else File.AppendAllText(Evidence+"/PlayChecks.txt","SKIP waiting-goal navigation: a different tutorial state was already active\n");
                int taps=0;while(RedesignAchievements.ReadyCount(ui.Engine.State)==0&&taps++<600)Tap();
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Achievement);
                Check(ui.CurrentTab=="Home","A ready achievement leaves the current tab open");
                await Click("Tab","Player");
                await Note(TutorialNote.Achievement,"Player");await Capture("06-achievement");
                await ClickHomeGoal("Player","Achievements");
                await Capture("06-home-shortcut-achievements");
                Check(!ui.tutorial.hand.gameObject.activeSelf&&!ui.tutorial.bubble.gameObject.activeSelf,"Claim view suspends tutorial layers");
                var claim=RedesignAchievements.All.First(a=>RedesignAchievements.StageReady(ui.Engine.State,a));
                var claimButton=ui.achievementRows.Single(row=>row.id==claim.Id).claim;
                var claimRect=(RectTransform)claimButton.transform;
                var claimViewport=claimButton.GetComponentInParent<ScrollRect>().viewport;
                Check(claimViewport.rect.Contains(claimViewport.InverseTransformPoint(claimRect.TransformPoint(claimRect.rect.center))),
                    "The first claim button is in view when Achievements opens from Home");
                await Click("ClaimAchievement",claim.Id);
                await Until(() => ui.CurrentDialog == "Naming");
                Check(!ui.tutorial.Active && ui.Engine.State.completedPrestiges.IsZero, "First achievement completes onboarding before Prestige and opens naming immediately");
                await Until(() => voice.clip == ui.tutorial.namingVoice && voice.isPlaying);
                Check(ui.tutorial.namingVoice, "The automatic naming dialog plays its own voice line");
                await Capture("06b-name-shop");
                ui.Close(); await Until(() => ui.CurrentDialog == "Achievements");
                Check(!voice.isPlaying && ui.CurrentTab=="Player", "Closing naming stops its voice and returns to Achievements on Player");
                ui.Close(); await Until(() => ui.CurrentDialog == "");
                ui.SetTab("Home");
                await Capture("07-home-goal");
                await ClickHomeGoal("Products",target:ui.products[1].buy);
                await Capture("07-home-shortcut-products");
                Check(ui.dialogs.All(view=>view.route!="TutorialHelp"),"Tutorial guidance popup is absent from Main");
                if(Environment.GetCommandLineArgs().Contains("-tutorial-qa-shortcut"))
                {
                    File.AppendAllText(Evidence+"/PlayChecks.txt","ALL "+checks.Count+" HOME SHORTCUT CHECKS PASSED\n");
                    SessionState.SetInt(Key+"Result",0);
                    return;
                }
                int steps=0;
                while(!ui.Engine.PreviewPrestige().Eligible) {
                    if(++steps>6000)throw new Exception("Earned journey stalled");
                    ClassicJourneyValidation.Step(ui.Engine,(p,q)=>ui.driver.Command(e=>e.BuyLevels(p,q)),()=>ui.driver.Command(e=>e.CommitBuyAll(e.QuoteBuyAll())));
                    if(!ui.application.Ready)await Recover();
                    if(steps%10==0)await Task.Delay(1);
                }
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Prestige);
                Check(ui.CurrentTab=="Products","An eligible Prestige leaves Products open");
                await Click("Tab","Player");
                await Note(TutorialNote.Prestige,"Player");await Capture("07-prestige");
                await Click("Navigate","Prestige");await Capture("07-prestige-review");
                await Click("Close");await Task.Delay(400);Check(ui.Engine.State.completedPrestiges.IsZero,"Prestige review can be cancelled without resetting");
                ui.Open("Prestige");await Task.Delay(400);await Click("Prestige");
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Talent);
                Check(ui.CurrentTab=="Home","The Talent tip waits for the player to open Talent after Prestige");
                await Click("Tab","Legacy");
                await Note(TutorialNote.Talent,"Legacy");PointerCenter();await Capture("08-free-talent");
                var credits=ui.Engine.State.freeCredits;await Click("Draw","1");await Until(()=>ui.revealContinue.interactable);await Capture("09-committed-reveal");
                Check(!ui.tutorial.hand.gameObject.activeSelf,"Reveal suppresses tutorial pointer");
                await Click("ContinueReveal");await Note(TutorialNote.CardBenefit,"Legacy");await Capture("10-card-benefit");
                Check(ui.Engine.State.freeCredits.Value==credits.Value-1,"Tutorial result uses exactly one committed draw");
                await Dismiss();
                Check(!ui.tutorial.Active && ui.Engine.State.tutorial.Has(TutorialProgress.CardExplained) && ui.CurrentTab=="Legacy" && ui.CurrentDialog=="",
                    "Card-benefit acknowledgement completes the tip and leaves Talent open");
                var after=ui.GetComponentsInChildren<Component>(true).Select(c=>c.GetEntityId().ToString());
                Check(identities.SetEquals(after),"All UI component identities retained through full journey; no runtime construction");
                await ClickHomeGoal("Products",target:ui.products[0].buy);
                await Capture("11-home-shortcut-products");
                Check(ui.driver.Command(e=>e.ReplayTutorial()),"Replay remains available for the save recovery fixture");
                await Until(()=>ui.Engine.State.tutorial.note==TutorialNote.Welcome);
                Check(ui.CurrentTab=="Products","Replaying guidance leaves the selected tab open");
                ui.SetTab("Home");
                await Note(TutorialNote.Welcome,"Home");
                Check(ui.Engine.State.completedPrestiges.Value==1&&ui.Engine.State.freeCredits.Value==credits.Value-1,"Replay preserves earned progress and rewards");
                int serial=ui.Engine.State.tutorial.serial;
                using(var locked=new FileStream(Path.Combine(ui.driver.GuestProfileRoot,"rocket-raja-v2.save"),FileMode.Open,FileAccess.Read,FileShare.Read)) {
                    ui.tutorial.dismiss.onClick.Invoke();await Task.Delay(250);
                    Check(!ui.driver.Session.CanMutate&&ui.CurrentDialog=="SaveRecovery","Failed tutorial save uses visible production recovery");
                    Check(ui.Engine.State.tutorial.serial==serial&&ui.Engine.State.tutorial.note==TutorialNote.Welcome,"Failed acknowledgement retains pending note");
                    Check(!ui.tutorial.hand.gameObject.activeSelf&&!ui.tutorial.bubble.gameObject.activeSelf,"Recovery hides both tutorial layers");
                }
                await Recover();await Note(TutorialNote.Welcome,"Home");Check(ui.driver.Session.CanMutate,"Retry restores pending guidance after storage recovers");
                Check(ui.driver.Command(e=>e.SkipTutorial())&&!ui.tutorial.Active,"The older skipped-tutorial state remains valid");
                await CheckTabRetention();
                File.AppendAllText(Evidence+"/PlayChecks.txt","ALL "+checks.Count+" PLAY CHECKS PASSED\n");
                SessionState.SetInt(Key+"Result",0);
            } catch(Exception ex){File.AppendAllText(Evidence+"/PlayChecks.txt","FAILED "+ex+"\n");Debug.LogException(ex);}
            finally {EditorApplication.ExitPlaymode();}
        }
    }
}
