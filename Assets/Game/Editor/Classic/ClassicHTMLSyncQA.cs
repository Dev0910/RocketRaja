using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace RocketRaja.Editor
{
    /// <summary>Explicit disposable QA only. Not a player entry point or build scene.</summary>
    public static class ClassicHTMLSyncQA
    {
        const string QAPath="Assets/Scenes/HTML Importer.unity";
        static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static ClassicUI UI=>SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g.activeSelf).Select(g=>g.GetComponent<ClassicUI>()).Single(c=>c);
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        public static string Prepare()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Stop Play first");Require(!File.Exists(QAPath),"QA scene already exists; inspect before replacing");
            for(int i=0;i<SceneManager.sceneCount;i++){var scene=SceneManager.GetSceneAt(i);Require(scene.path==BuildClassicUI.ScenePath||scene.path=="Assets/Scenes/Bootstrap.unity","Unexpected open scene");if(scene.isDirty)EditorSceneManager.SaveScene(scene);}
            var main=SceneManager.GetSceneByPath(BuildClassicUI.ScenePath);EditorSceneManager.SaveScene(main,QAPath,true);
            var qa=EditorSceneManager.OpenScene(QAPath,OpenSceneMode.Single);var ui=UI;
            Object.DestroyImmediate(ui.application);ui.application=null;ui.isolatedPreview=true;
            var preview=ui.gameObject.AddComponent<ClassicPreviewSession>();preview.driver=ui.driver;preview.seedReviewProgress=true;
            EditorSceneManager.MarkSceneDirty(qa);EditorSceneManager.SaveScene(qa);ClassicImportQA.Viewport(390,844);
            return "Saved disposable HTML Importer QA copy. Production startup removed; no production profile is loaded";
        }
        public static string AuditSaved()
        {
            var ui=UI;var issues=new List<string>();
            if(ui.dialogs.Length!=25||ui.dialogs.Count(v=>v.route=="Achievements")!=1)issues.Add("Expected 25 dialogs including Achievements");
            int trackCount = RedesignAchievements.All.Select(a => a.Metric).Distinct().Count();
            if(ui.achievementRows.Length!=trackCount||ui.achievementRows.Any(r=>!r.progress||!r.reward||!r.claim||!r.action||!r.fill))issues.Add("Missing staged achievement reward binding");
            if(ui.textBindings.GroupBy(b=>b.key).Any(g=>g.Count()>1))issues.Add("Duplicate text binding");
            if(ui.textBindings.Any(b=>!b.text)||ui.imageBindings.Any(b=>!b.image))issues.Add("Missing binding target");
            if(!ui.textBindings.Any(b=>b.key=="skills-subtitle")||!ui.textBindings.Any(b=>b.key=="skill-context"))issues.Add("Missing skill unlock guidance bindings");
            if(ui.GetComponentsInChildren<Transform>(true).Any(t=>t.GetComponents<Component>().Any(c=>!c)))issues.Add("Missing component script");
            if(ui.guidance.rows.Any(r=>!r.root||!r.title||!r.brief))issues.Add("Stale guidance reference");
            if(ui.skillClocks.Length!=7||ui.skillClocks.Any(c=>!c.ring||!c.ring.sprite||!c.track||!c.disc||c.ring.fillMethod!=Image.FillMethod.Radial360))issues.Add("Missing radial clock");
            var skillCircle=BuildClassicUI.LoadSkillCircle();
            if(!skillCircle||ui.skillClocks.Any(c=>!c.disc||c.disc.sprite!=skillCircle))issues.Add("Skills should use the sharp circle sprite");
            var goalKicker=ui.panels.Single(v=>v.route=="Home").root.transform.Find("Next display/Kicker").GetComponent<TMP_Text>();if(goalKicker.text!="NEXT GOAL"||goalKicker.fontSizeMax<10)issues.Add("Home goal heading is not updated");
            if(ui.cards.Length!=28||ui.cards.Any(c=>!c.name||!c.level||Mathf.Abs(c.name.characterWidthAdjustment-15)>.01f||Mathf.Abs(c.level.characterWidthAdjustment-10)>.01f))issues.Add("Talent grid label sizing is missing");
            if(ui.skillClocks.Count(c=>c.timing)!=3||ui.skillClocks.Where(c=>c.timing).Any(c=>c.timing.fontSizeMax<12||c.timing.color!=(Color)new Color32(53,88,121,255)))issues.Add("Skills timing needs readable styling");
            foreach(var c in ui.skillClocks.Where(c=>c.timing)){var label=c.timing.transform.parent.Find("Details/Label") as RectTransform;if(!label||Mathf.Abs(label.offsetMin.y-12)>.01f||Mathf.Abs(label.offsetMax.y+4)>.01f)issues.Add("Skill detail label spacing is missing");}
            if(ui.dialogs.Single(v=>v.route=="Settings").window.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.text=="Back"))issues.Add("Settings back footer remains");
            if(ui.dialogs.Single(v=>v.route=="SkillDetail").window.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.text=="View skill upgrades"))issues.Add("Skill upgrade footer remains");
            var switches=ui.GetComponentsInChildren<ClassicSettingsSwitch>(true);
            if(switches.Length!=3||switches.Any(s=>!s.onLabel||!s.offLabel||s.onLabel.fontSize<13||s.offLabel.fontSize<13||s.onLabel.enableAutoSizing||s.offLabel.enableAutoSizing))issues.Add("Settings switch labels are missing or too small");
            foreach(var button in ui.navigation)
                if(button.transform.Find("Selected indicator"))issues.Add("Obsolete navigation bar: "+button.name);
            var settingsContent=ui.dialogs.Single(v=>v.route=="Settings").scroll.content;
            var shopContent=ui.panels.Single(v=>v.route=="Shop").scroll.content;var balance=shopContent.Find("Balance");var shopStatus=shopContent.Find("Store status");
            if(!balance||!shopStatus||Mathf.Abs(balance.GetComponent<LayoutElement>().preferredHeight-54)>.01f||Mathf.Abs(shopStatus.GetComponent<LayoutElement>().preferredHeight-26)>.01f||shopStatus.GetComponentInChildren<TMP_Text>(true).fontSizeMax<12)issues.Add("Shop balance or status layout needs readable compact styling");
            foreach(var key in new[]{"music","sound","motion"})
            {
                var copy=settingsContent.Find(key+"/Copy")?.GetComponent<TMP_Text>();
                if(!copy||copy.fontSizeMax<13||copy.color!=(Color)new Color32(53,88,121,255))issues.Add("Settings description needs readable styling: "+key);
            }
            foreach(var v in ui.dialogs){var b=v.root.transform.Find("Outside dismissal").GetComponent<Button>();if(b.interactable==(v.route=="SaveRecovery"||v.route=="RecoveryExit"))issues.Add("Backdrop policy "+v.route);}
            foreach(var row in ui.nextUpgrades.Concat(ui.catalogueRows))if(((RectTransform)row.buy.transform).offsetMax.x!=-10)issues.Add("Upgrade gutter");
            foreach(var v in ui.panels.Concat(ui.dialogs).Where(v=>v.scroll))
            {
                var bar=v.scroll.verticalScrollbar;
                if(!BuildClassicUI.UsesScrollIndicator(v.route))
                {
                    if(bar||!v.scroll.enabled||!v.scroll.vertical)issues.Add(v.route+" should support vertical scrolling without a scrollbar");
                    continue;
                }
                if(v.route=="ProductDetail")
                {
                    if(bar||v.scroll.enabled||v.scroll.vertical||v.scroll.horizontal||v.scroll.content.Find("Exact price"))
                        issues.Add("Product Detail should use a fixed overview without the price button");
                    continue;
                }
                if(!bar||!bar.handleRect||!bar.targetGraphic||bar.targetGraphic.raycastTarget||!bar.GetComponent<Image>()||bar.GetComponent<Image>().raycastTarget||bar.interactable||v.scroll.verticalScrollbarVisibility!=ScrollRect.ScrollbarVisibility.AutoHide)issues.Add("Missing nonblocking scroll indicator: "+v.route);
            }
            Require(issues.Count==0,string.Join("; ",issues));
            return "PASS saved hierarchy: 25 dialogs, 5 staged achievement rows, 7 radial clocks, valid unique bindings, recovery guards, removed footers, 30 upgrade gutters; objects="+ui.GetComponentsInChildren<Transform>(true).Length;
        }
        static void Invoke(string method,params object[] args)=>typeof(ClassicUI).GetMethod(method,Flags).Invoke(UI,args);
        static string Bound(string key)=>UI.textBindings.Single(b=>b.key==key).text.text;
        static void Hide()=>Invoke("CloseAll");
        public static string ExactNavigation()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");
            ui.Bind();ui.Engine.State.reducedMotion=true;ui.Refresh();Hide();
            foreach(var choice in new[]{"tap","product"})
            {
                ui.Handle("Exact",choice);Require(ui.CurrentDialog=="Exact"&&Bound("exact-values").Contains("Current level quote"),"Price detail missing for "+choice);
                Hide();var cash=ui.textBindings.Single(b=>b.key=="cash").text.GetComponent<ClassicControl>();
                Require(cash&&cash.action=="Navigate"&&cash.parameter=="Exact","Cash control binding is missing");cash.Invoke();
                Require(ui.CurrentDialog=="Exact"&&Bound("exact-values").Contains("Automatic sales")&&Bound("exact-values").Contains("Per tap")&&!Bound("exact-values").Contains("Current level quote"),"Cash balance did not open the amounts overview after "+choice+" price");
                Hide();
            }
            return "PASS: tap and product price details return to the cash-balance overview";
        }
        public static string ExactCopyAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");
            ui.Bind();Require(ui.CurrentDialog=="Exact","Open the amounts dialog first");
            var text=ui.textBindings.Single(b=>b.key=="exact-values").text;var old=text.text;
            try
            {
                foreach(var sample in new[]{old,"Cash\n₹1.2345678901234567 × 10^999999\nAutomatic sales\n₹9.876543210987654 × 10^999999/sec\nPer tap\n₹1.2345678901234567 × 10^999999/tap","Celebration boxes\nCurrent level quote\n₹1.2345678901234567 × 10^999999\nDisplay rounding does not change the quote."})
                {
                    text.text=sample;Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();text.ForceMeshUpdate(true,true);
                    Require(!text.isTextOverflowing&&!text.isTextTruncated&&text.fontSize>=11.99f,"Amounts text does not fit at readable size: "+text.fontSize);
                }
                return "PASS "+Screen.width+"x"+Screen.height+" current amounts, long sampled values and price copy fit at "+text.fontSize+" units";
            }
            finally{text.text=old;ui.GetComponent<ClassicLayout>().Apply();}
        }
        public static string PrestigeLiveQuoteAudit()
        {
            var ui=UI;
            Require(EditorApplication.isPlaying&&ui.driver.IsDisposableGuest,"Play the disposable QA scene first");
            var state=ui.Engine.State;
            var earned=state.eligibleEarnings;
            var completed=state.completedPrestiges;
            bool driverEnabled=ui.driver.enabled;
            try
            {
                ui.driver.enabled=false;
                ui.SetTab("Legacy");
                state.eligibleEarnings=state.target/2;
                ui.Open("Prestige");
                var confirm=ui.dialogs.Single(d=>d.route=="Prestige").root
                    .GetComponentsInChildren<ClassicControl>(true).Single(c=>c.action=="Prestige").GetComponent<Button>();
                var progress = ui.textBindings.Single(b => b.key == "prestige-progress").text;
                Require(!confirm.IsInteractable() && progress.gameObject.activeInHierarchy &&
                    Bound("prestige-progress").Contains(state.target.ToString()), "Prestige target is missing below eligibility");
                state.eligibleEarnings=state.target;
                ui.Refresh();
                Require(confirm.IsInteractable() && !progress.gameObject.activeInHierarchy &&
                    Bound("prestige-product-income") == "×" + ui.Engine.PreviewPrestige().ResultingIncomeMultiplier,
                    "Open Prestige did not show the ready bonuses at the target");
                state.eligibleEarnings=state.target*4;
                ui.Refresh();
                var quote=ui.Engine.PreviewPrestige();
                Require(confirm.IsInteractable() &&
                    Bound("prestige-product-income") == "×" + quote.ResultingIncomeMultiplier &&
                    Bound("prestige-tap-earnings") == "×" + quote.ResultingTapIncomeMultiplier &&
                    Bound("prestige-talent-draws") == RedesignCardCopy.Count(quote.Credits),
                    "Open Prestige did not show the updated bonuses");
                Require(ReferenceEquals(ui.Engine.State,state)&&state.completedPrestiges.CompareTo(completed)==0,"Reviewing Prestige changed saved progress");
                return "PASS open Prestige updates eligibility, income bonuses and draw rewards while the run progresses";
            }
            finally
            {
                state.eligibleEarnings=earned;
                Hide();
                ui.SetTab("Home");
                ui.driver.enabled=driverEnabled;
            }
        }
        public static async System.Threading.Tasks.Task<string> ExactUnavailableAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            var s=ui.Engine.State;var levels=(int[])s.products.Clone();int tap=s.tapLevel;bool reduced=s.reducedMotion,driverEnabled=ui.driver.enabled,tutorialEnabled=ui.tutorial.enabled;var cash=s.cash;
            try
            {
                ui.driver.enabled=false;ui.tutorial.enabled=false;s.reducedMotion=true;ui.Refresh();
                Func<int,System.Threading.Tasks.Task> openProductPrice=async i=>{
                    Hide();ui.Open("ProductDetail:"+i);var view=ui.dialogs.Single(d=>d.route=="ProductDetail");
                    await System.Threading.Tasks.Task.Delay(100);
                    Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
                    Require(!view.scroll.enabled&&!view.scroll.verticalScrollbar&&!view.scroll.content.Find("Exact price"),"Product Detail has obsolete scrolling or pricing controls");
                    ui.Handle("Exact","product");
                    Require(ui.CurrentDialog=="Exact","Product price route opened the wrong view");
                };
                for(int i=1;i<8;i++)
                {
                    Array.Clear(s.products,0,s.products.Length);await openProductPrice(i);
                    Require(ui.CurrentDialog=="Exact"&&Bound("exact-values").Contains(ui.Engine.Data.Products[i-1].name)&&!Bound("exact-values").Contains("₹0"),"Locked product price explanation failed: "+i);
                }
                Array.Clear(s.products,0,s.products.Length);s.products[0]=Catalog.MaxLevel;await openProductPrice(0);
                Require(Bound("exact-values").Contains("Maximum level reached")&&!Bound("exact-values").Contains("₹0"),"Capped product price explanation failed");
                s.products[0]=0;s.cash=Amount.Zero;await openProductPrice(0);var first=ui.Engine.LevelQuote(0,1);
                string firstFull="₹"+first.cost.mantissa.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" × 10^"+first.cost.exponent;
                Require(Bound("exact-values").Contains("1 level")&&Bound("exact-values").Contains(firstFull),"First shelf price does not use the one-level quote");
                s.products[0]=1;s.cash=Amount.Zero;await openProductPrice(0);var quote=ui.Engine.LevelQuote(0,int.MaxValue);
                string full="₹"+quote.cost.mantissa.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" × 10^"+quote.cost.exponent;
                Require(Bound("exact-values").Contains("next level")&&Bound("exact-values").Contains(full),"Unaffordable Max price is not the next level quote");
                ui.Close();Require(ui.CurrentDialog=="ProductDetail","Back did not return to Product Detail");
                s.cash=new Amount(1000000);await openProductPrice(0);quote=ui.Engine.LevelQuote(0,int.MaxValue);
                full="₹"+quote.cost.mantissa.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" × 10^"+quote.cost.exponent;
                Require(quote.quantity>1&&Bound("exact-values").Contains(quote.quantity+" levels")&&Bound("exact-values").Contains(full),"Affordable Max quantity or exact quote is incorrect");
                s.tapLevel=Catalog.MaxLevel;Hide();ui.Open("TapTraining");
                ui.dialogs.Single(d=>d.route=="TapTraining").scroll.content.Find("Exact price").GetComponentInChildren<ClassicControl>().Invoke();
                Require(Bound("exact-values").Contains("Maximum level reached")&&!Bound("exact-values").Contains("₹0"),"Capped training price explanation failed");
                return "PASS fixed Product Detail, seven locked shelves, product and training caps, affordable and unaffordable Max quotes, and Back";
            }
            finally{Array.Copy(levels,s.products,levels.Length);s.tapLevel=tap;s.cash=cash;s.reducedMotion=reduced;Hide();ui.Refresh();ui.driver.enabled=driverEnabled;ui.tutorial.enabled=tutorialEnabled;}
        }
        public static string StatisticsCopyAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");
            ui.Bind();Require(ui.CurrentDialog=="Statistics","Open Statistics first");Canvas.ForceUpdateCanvases();
            float minLabel=100,minValue=100;int tested=0;
            foreach(var key in new[]{"earned","sales","taps","payout","upgrades","prestiges","discoveries","cards","earned-lifetime"})
            {
                var value=ui.textBindings.Single(b=>b.key=="stats-"+key).text;var label=value.transform.parent.Find("Label").GetComponent<TMP_Text>();var old=value.text;
                try
                {
                    label.ForceMeshUpdate(true,true);minLabel=Mathf.Min(minLabel,label.fontSize);var labelBounds=label.textBounds;var labelRect=label.rectTransform.rect;
                    Require(!label.isTextTruncated&&labelBounds.min.x>=labelRect.xMin-1&&labelBounds.max.x<=labelRect.xMax+1,"Statistics label extends outside its column: "+key);
                    foreach(var sample in new[]{old,"999999999","₹999.99zzzz/s"})
                    {
                        value.text=sample;value.ForceMeshUpdate(true,true);minValue=Mathf.Min(minValue,value.fontSize);
                        var bounds=value.textBounds;var rect=value.rectTransform.rect;
                        Require(!value.isTextTruncated&&bounds.min.x>=rect.xMin-1&&bounds.max.x<=rect.xMax+1,"Statistics value extends outside its column: "+key+" "+sample);
                        Require(!TextBounds(value).Overlaps(TextBounds(label)),"Statistics value overlaps its label: "+key+" "+sample);tested++;
                    }
                }
                finally{value.text=old;}
            }
            return "PASS "+Screen.width+"x"+Screen.height+" statistics samples="+tested+", minimum label="+minLabel+", minimum value="+minValue;
        }
        public static string AffordableUpgradesAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            ui.Engine.State.reducedMotion=true;ui.Refresh();ui.SetTab("Player");
            var control=ui.GetComponentsInChildren<ClassicControl>(true).Single(c=>c.action=="BuyAll"&&c.gameObject.activeInHierarchy);
            var button=control.GetComponent<Button>();var label=control.GetComponentInChildren<TMP_Text>();Canvas.ForceUpdateCanvases();label.ForceMeshUpdate(true,true);
            Require(label.text=="Buy affordable upgrades"&&!label.isTextTruncated&&!label.isTextOverflowing,"Affordable-upgrades label missing or does not fit");
            var quote=ui.Engine.QuoteBuyAll();var cash=ui.Engine.State.cash;int owned=ui.Engine.State.upgrades.Count;
            var remaining=cash;foreach(var price in quote.Prices)remaining-=price;
            Require(quote.Ids.Count>0&&button.interactable,"Fixture has no affordable upgrade");control.Invoke();
            Require(ui.Engine.State.upgrades.Count==owned+quote.Ids.Count&&ui.Engine.State.cash.CompareTo(remaining)==0,"Buy action differed from the quoted affordable batch");
            ui.Engine.State.cash=Amount.Zero;ui.Refresh();Require(!button.interactable,"Buy action should be disabled without cash");
            return "PASS "+Screen.width+"x"+Screen.height+" label fit, quoted purchase and disabled zero-cash state";
        }
        public static string UpgradeAffordabilityAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            var s=ui.Engine.State;var saved=s.cash;bool reduced=s.reducedMotion;
            try
            {
                s.reducedMotion=true;ui.Refresh();ui.SetTab("Player");var row=ui.nextUpgrades.First(r=>r.root.activeSelf);
                string revision=s.commandRevision.digits;s.cash=Amount.Zero;ui.Refresh();
                Require(!row.copy.text.Contains('\n')&&!row.buy.interactable,"Unaffordable Player row should show only its effect and disable the buy action");
                s.cash=ui.Engine.UpgradeCost(row.control.parameter);ui.Refresh();
                Require(!row.copy.text.Contains('\n')&&row.buy.interactable&&revision==s.commandRevision.digits,"Player affordability did not update without a command");
                ui.Open("Upgrades");s.cash=Amount.Zero;ui.Refresh();Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
                foreach(var item in ui.catalogueRows.Where(r=>r.root.activeSelf))
                {
                    Require(!item.copy.text.Contains('\n')&&!item.buy.interactable,"Unaffordable catalogue row should show only its effect and disable the buy action");
                    item.copy.ForceMeshUpdate(true,true);Require(!item.copy.isTextTruncated&&!item.copy.isTextOverflowing,"Catalogue affordability text does not fit");
                }
                s.cash=ui.Engine.UpgradeCost(ui.catalogueRows.First(r=>r.root.activeSelf).control.parameter);ui.Refresh();
                Require(ui.catalogueRows.Any(r=>r.root.activeSelf&&r.copy.text.EndsWith("Ready to buy")&&r.buy.interactable),"Catalogue affordability did not update");
                return "PASS "+Screen.width+"x"+Screen.height+" Player and catalogue affordability update without a command; sampled catalogue copy fits";
            }
            finally{s.cash=saved;s.reducedMotion=reduced;Hide();ui.Refresh();}
        }
        public static string UpgradeCopyMatrix()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            var s=ui.Engine.State;bool reduced=s.reducedMotion;int samples=0;float minimum=100;var failures=new List<string>();
            try
            {
                s.reducedMotion=true;ui.Refresh();ui.SetTab("Player");Canvas.ForceUpdateCanvases();
                void Check(TMP_Text text,string route)
                {
                    var original=text.text;
                    try
                    {
                        string ready=route=="Player"?"":"\nReady to buy";
                        foreach(var upgrade in ui.Engine.Data.Upgrades)foreach(var status in (ready.Length==0?new[]{""}:new[]{"",ready}))
                        {
                            text.text=RedesignUpgradeRow.Effect(upgrade,ui.Engine.Data)+status;text.ForceMeshUpdate(true,true);samples++;minimum=Mathf.Min(minimum,text.fontSize);
                            var bounds=text.textBounds;var rect=text.rectTransform.rect;
                            if(text.isTextOverflowing||text.isTextTruncated||bounds.min.x<rect.xMin-1||bounds.max.x>rect.xMax+1)failures.Add(route+" "+upgrade.id+" "+status);
                        }
                    }
                    finally{text.text=original;}
                }
                Check(ui.nextUpgrades.First(r=>r.root.activeSelf).copy,"Player");ui.Open("Upgrades");Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
                Check(ui.catalogueRows.First(r=>r.root.activeSelf).copy,"Catalogue");
                Require(failures.Count==0,"Upgrade descriptions overflow: "+string.Join(", ",failures.Take(8))+" ("+failures.Count+" failures)");
                return "PASS "+Screen.width+"x"+Screen.height+" "+samples+" Player and catalogue effect/status combinations; minimum font="+minimum;
            }
            finally{s.reducedMotion=reduced;Hide();ui.Refresh();}
        }
        public static string TutorialFallbackGoalAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            var s=ui.Engine.State;var t=s.tutorial;var progress=t.progress;var note=t.note;var version=t.version;var skipped=t.skipped;bool reduced=s.reducedMotion,offline=s.offline.pending,reveal=s.reveal.pending,tutorialEnabled=ui.tutorial.enabled;
            try
            {
                ui.tutorial.enabled=false;s.reducedMotion=true;s.offline.pending=false;s.reveal.pending=false;t.version=1;t.skipped=false;t.note=TutorialNote.None;
                Action<string,string> check=(copy,tab)=>{
                    Hide();ui.SetTab("Home");typeof(ClassicTutorial).GetMethod("RefreshCopy",Flags).Invoke(ui.tutorial,null);Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
                    Require(ui.tutorial.objective.text.Contains(copy),"Wrong fallback tutorial copy");
                    var goal=(RectTransform)ui.panels.Single(v=>v.route=="Home").root.transform.Find("Next display");var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,goal.TransformPoint(new Vector3(goal.rect.xMin+goal.rect.width*.3f,goal.rect.center.y,0))),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                    Require(hits.Count>0&&(hits[0].gameObject==goal.gameObject||hits[0].gameObject.transform.IsChildOf(goal)),"Fallback tutorial goal raycast blocked");ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);Require(ui.CurrentTab==tab,"Fallback goal opened "+ui.CurrentTab+" instead of "+tab);
                };
                t.progress=TutorialProgress.TrainingDone|TutorialProgress.ProductDone|TutorialProgress.UpgradeDone;check("check Player","Player");
                t.progress|=TutorialProgress.TalentDone;check("Talent stays","Legacy");
                return "PASS "+Screen.width+"x"+Screen.height+" tutorial fallback goal raycasts open Player and Legacy";
            }
            finally{t.progress=progress;t.note=note;t.version=version;t.skipped=skipped;s.offline.pending=offline;s.reveal.pending=reveal;s.reducedMotion=reduced;ui.tutorial.enabled=tutorialEnabled;Hide();ui.Refresh();}
        }
        public static string StoreNameFitAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            var state=ui.Engine.State;string old=state.storeName;bool reduced=state.reducedMotion,tutorialEnabled=ui.tutorial.enabled;float minimum=100;
            try
            {
                ui.tutorial.enabled=false;state.reducedMotion=true;Hide();ui.SetTab("Home");
                var label=ui.textBindings.Single(b=>b.key=="shop-name").text;
                foreach(var sample in new[]{new string('W',24),new string('M',24),"Celebration Fireworks Co","Étoile du Festival"})
                {
                    Require(GameState.TryStoreName(sample,out var valid)&&valid==sample,"Invalid name sample");state.storeName=sample;ui.Refresh();Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();label.ForceMeshUpdate(true,true);
                    var bounds=label.textBounds;var rect=label.rectTransform.rect;
                    Require(label.text==sample&&!label.isTextTruncated&&!label.isTextOverflowing&&bounds.min.x>=rect.xMin-1&&bounds.max.x<=rect.xMax+1,"Store name is clipped: "+sample);
                    minimum=Mathf.Min(minimum,label.fontSize);
                }
                return "PASS "+Screen.width+"x"+Screen.height+" four supported names; minimum font="+minimum;
            }
            finally{state.storeName=old;state.reducedMotion=reduced;ui.tutorial.enabled=tutorialEnabled;ui.Refresh();}
        }
        public static string Behaviors()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");
            ui.Bind();var e=ui.Engine;var s=e.State;var log=new List<string>();ui.motion.reduced=true;s.reducedMotion=true;
            ui.ErrorNotice("This action is unavailable. Your progress has not changed.");
            var notice=ui.toast.GetComponent<Canvas>();var noticeGroup=ui.toast.GetComponent<CanvasGroup>();
            Require(ui.toast.activeSelf&&Bound("toast").Contains("unavailable")&&notice&&notice.overrideSorting&&notice.sortingOrder>ui.GetComponent<Canvas>().sortingOrder&&noticeGroup&&!noticeGroup.blocksRaycasts,"Failure notice must be visible above the UI without blocking input");
            ui.toast.SetActive(false);log.Add("failure notice is visible and nonblocking");
            Hide();ui.SetTab("Home");int count=ui.GetComponentsInChildren<RectTransform>(true).Length;
            var before=s.cash;string resting=Bound("home-total");Invoke("Tap");Require(s.cash>before,"Accepted tap missing");Require(Bound("home-total")!=resting,"Combined rate did not change");e.Advance(1.01);ui.Refresh();Require(Bound("home-total")==Bound("home-income"),"Tap sample did not expire");log.Add("accepted tap rate + one-second expiry");
            for(int i=0;i<3;i++)
            {
                s.activeUntil[i]=s.readyAt[i]=0;ui.Refresh();ui.Handle("ActivateSkill",i.ToString());s=e.State;Require(ui.CurrentDialog=="","Home activation opened popup");Require(s.readyAt[i]>s.now,"Wrong skill activated");var c=ui.skillClocks[i];Require(!c.activate.interactable,"Skill repeated while unavailable");
                if(i<2){Require(s.activeUntil[i]>s.now&&c.ring.fillAmount>.99f,"Active ring missing");e.Advance(e.PreviewSkill(i).duration+.01);ui.Refresh();Require(c.artwork.material==ui.undiscoveredMaterial,"Cooldown art not grey");}
                else Require(s.activeUntil[i]<=s.now&&c.ring.fillAmount<.01f,"Instant skill did not enter cooldown");
                e.Advance(s.readyAt[i]-s.now+.01);ui.Refresh();Require(c.activate.interactable&&c.ring.fillAmount==1,"Skill did not become ready");
            }
            log.Add("all three skill guards, active gold / cooldown grey / ready ring, instant Bulk Order");
            ui.SetTab("Player");var opener=ui.GetComponentsInChildren<ClassicControl>(true).First(c=>c.parameter=="Skills"&&c.action=="Navigate"&&c.gameObject.activeInHierarchy).gameObject;
            EventSystem.current.SetSelectedGameObject(opener);ui.Open("Skills");var detail=ui.dialogs.Single(v=>v.route=="Skills").root.GetComponentsInChildren<ClassicControl>().First(c=>c.parameter=="SkillDetail:1").gameObject;
            EventSystem.current.SetSelectedGameObject(detail);ui.Open("SkillDetail:1");ui.Close();Require(ui.CurrentDialog=="Skills"&&EventSystem.current.currentSelectedGameObject==detail,"Parent/focus not restored");ui.Close();Require(ui.CurrentDialog==""&&EventSystem.current.currentSelectedGameObject==opener,"Opener focus not restored");log.Add("nested popup and invoking focus restoration");
            ui.Open("Settings");before=s.cash;Invoke("Tap");Require(s.cash.CompareTo(before)==0,"Backdrop input reached stall");
            Canvas.ForceUpdateCanvases();
            var pointer=new PointerEventData(EventSystem.current){position=new Vector2(2,Screen.height*.5f),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            var outside=ui.dialogs.Single(v=>v.route=="Settings").root.transform.Find("Outside dismissal").gameObject;ExecuteEvents.Execute(outside,pointer,ExecuteEvents.pointerClickHandler);Require(ui.CurrentDialog=="","Outside click did not close");Require(s.cash.CompareTo(before)==0,"Outside click earned money");
            ui.ShowRecovery("QA recovery");ui.Close();Require(ui.CurrentDialog=="SaveRecovery","Mandatory recovery dismissed");Hide();log.Add("modal gameplay block and mandatory recovery close guard");
            var owned=s.upgrades.ToList();s.upgrades.Clear();typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.Refresh();Require(ui.homeSkills.All(b=>!b.interactable)&&ui.skillClocks.Take(3).All(c=>!c.ring.enabled),"Locked skills appear ready");
            ui.SetTab("Player");ui.Open("Skills");Canvas.ForceUpdateCanvases();var subtitle=ui.textBindings.Single(b=>b.key=="skills-subtitle").text;subtitle.ForceMeshUpdate(true,true);Require(subtitle.text.Contains("Player's upgrades")&&!subtitle.isTextTruncated&&!subtitle.isTextOverflowing,"Locked skills lack readable unlock guidance");
            for(int i=0;i<3;i++){ui.Open("SkillDetail:"+i);Canvas.ForceUpdateCanvases();var hint=ui.textBindings.Single(b=>b.key=="skill-context").text;hint.ForceMeshUpdate(true,true);Require(hint.text.Contains("cash upgrades in Player")&&!hint.isTextTruncated&&!hint.isTextOverflowing,"Locked skill detail lacks readable unlock guidance: "+i);ui.Close();}
            Hide();s.upgrades=owned;typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.Refresh();Require(Bound("skills-subtitle")=="Three ways to boost your shop"&&!Bound("skill-context").Contains("Unlock this skill"),"Unlocked skill guidance did not update");log.Add("locked state disables activation and explains how to unlock skills");
            ui.driver.Session.OwnsSession=()=>false;ui.Refresh();Require(ui.homeSkills.All(b=>!b.interactable),"Blocked session enabled skills");before=e.State.cash;ui.Handle("ActivateSkill","2");Require(e.State.cash.CompareTo(before)==0,"Blocked skill granted income");ui.driver.Session.OwnsSession=()=>true;ui.Refresh();log.Add("save/session block does not grant skill rewards");
            ui.SetTab("Legacy");ui.Refresh();
            for(int i=0;i<ui.cards.Length;i++)
            {
                var card=ui.cards[i];bool discovered=!s.cardLevels[i].IsZero;
                Require(card.group.alpha==1,"Card labels faded: "+i);
                Require(card.button.interactable==discovered,"Card availability incorrect: "+i);
                Require(discovered?card.level.text.StartsWith("Lvl "):card.level.text=="LOCKED","Card state label incorrect: "+i);
                Require(discovered?card.art.material!=ui.undiscoveredMaterial:card.art.material==ui.undiscoveredMaterial,"Card artwork state incorrect: "+i);
            }
            log.Add("all card states retain readable labels and distinct grayscale artwork");
            var savedCash=s.cash;var savedCredits=s.freeCredits;var savedWallet=s.kajuKatli;
            bool savedOffline=s.offline.pending,savedReveal=s.reveal.pending;
            try
            {
                s.cash=0;s.freeCredits=0;s.kajuKatli=0;s.offline.pending=false;s.reveal.pending=false;ui.Refresh();
                var draw=ui.GetComponentsInChildren<ClassicControl>(true).First(c=>c.action=="Draw"&&c.parameter=="1");
                var drawButton=draw.GetComponent<Button>();var drawLabel=ui.textBindings.Single(b=>b.key=="draw-one").text;
                Require(!drawButton.interactable&&drawLabel.color==(Color)ClassicControl.DisabledTextColor,"Disabled draw label lacks readable color");
                Require(!ui.products[0].buy.interactable&&ui.products[0].cost.color==(Color)ClassicControl.DisabledTextColor,"Disabled product price lacks readable color");
                s.freeCredits=1;ui.Refresh();
                Require(drawButton.interactable&&drawLabel.color==(Color)new Color32(255,244,219,255),"Enabled draw did not restore its original label color");
            }
            finally{s.cash=savedCash;s.freeCredits=savedCredits;s.kajuKatli=savedWallet;s.offline.pending=savedOffline;s.reveal.pending=savedReveal;ui.Refresh();}
            log.Add("disabled draw and product labels remain readable and restore their enabled colors");
            double savedBoostUntil=s.shopProfitUntil;
            try
            {
                s.shopProfitUntil=0;ui.SetTab("Shop");ui.Refresh();var baseDay=e.ShopDayCash;
                s.shopProfitUntil=s.now+600;ui.Refresh();
                Require(Math.Abs(Amount.Ratio(e.ShopDayCash,baseDay)-1)<1e-9,"Shop cash reward incorrectly includes temporary profit boost");
                var cashCopy=ui.textBindings.Single(b=>b.key=="shop-day-cash").text;Canvas.ForceUpdateCanvases();cashCopy.ForceMeshUpdate(true,true);
                Require(cashCopy.text.Contains("before temporary boosts")&&!cashCopy.isTextTruncated&&!cashCopy.isTextOverflowing,"Shop cash basis is missing or clipped");
            }
            finally{s.shopProfitUntil=savedBoostUntil;ui.Refresh();}
            log.Add("shop cash basis excludes temporary boosts and fits");
            var savedProductLevels=(int[])s.products.Clone();var savedShopWallet=s.kajuKatli;var savedReconciliation=s.requiresDrawReconciliation;
            try
            {
                s.shopProfitUntil=0;s.requiresDrawReconciliation=false;s.kajuKatli=0;
                for(int i=0;i<s.products.Length;i++)s.products[i]=1;
                typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.SetTab("Shop");ui.Refresh();
                Require(!Bound("shop-cash-cost").Contains('\n')&&!Bound("shop-profit-cost").Contains('\n')&&
                    ui.GetComponentsInChildren<ClassicControl>().Where(c=>c.action=="BuyShopCash"||c.action=="BuyShopProfit").All(c=>!c.GetComponent<Button>().interactable),
                    "Offers must show only a price and disable purchasing when KK is insufficient");
                s.kajuKatli=500;for(int i=0;i<s.products.Length;i++)s.products[i]=0;typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.Refresh();
                Require(Bound("shop-cash-cost").Contains("Stock first")&&Bound("shop-day-cash").Contains("Stock a product"),"Shop cash does not explain missing income");
                s.products[0]=1;typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.Refresh();
                Require(Bound("shop-cash-cost").Contains("Buy cash")&&Bound("shop-profit-cost").Contains("Buy boost"),"Affordable shop offer labels are incorrect");
                s.requiresDrawReconciliation=true;ui.Refresh();
                Require(Bound("shop-cash-cost").Contains("Unavailable")&&Bound("shop-profit-cost").Contains("Unavailable"),"Blocked shop offers lack an availability label");
                s.requiresDrawReconciliation=false;s.shopProfitUntil=s.now+600;ui.Refresh();Require(Bound("shop-profit-cost")=="Active","Active boost is not labelled");
            }
            finally{Array.Copy(savedProductLevels,s.products,savedProductLevels.Length);s.kajuKatli=savedShopWallet;s.requiresDrawReconciliation=savedReconciliation;s.shopProfitUntil=savedBoostUntil;typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.Refresh();}
            log.Add("shop offers use price-only disabled buttons for insufficient KK and distinguish other purchase states");
            var savedProductsForLocks=(int[])s.products.Clone();var savedCashForLocks=s.cash;
            try
            {
                for(int i=0;i<s.products.Length;i++)s.products[i]=0;s.cash=0;typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.SetTab("Products");ui.Refresh();Canvas.ForceUpdateCanvases();
                Require(ui.products[0].cost.text.StartsWith("₹")&&!ui.products[0].buy.interactable,"First shelf must show its actual unaffordable price");
                for(int i=0;i<ui.products.Length;i++)
                {
                    var row=ui.products[i];row.level.ForceMeshUpdate(true,true);row.cost.ForceMeshUpdate(true,true);
                    var levelCorners=new Vector3[4];var buttonCorners=new Vector3[4];row.level.rectTransform.GetWorldCorners(levelCorners);((RectTransform)row.buy.transform).GetWorldCorners(buttonCorners);
                    Require(levelCorners[2].x<=buttonCorners[0].x+.01f&&!row.level.isTextTruncated&&!row.level.isTextOverflowing,"Product level overlaps its button or is clipped: "+i);
                    if(i>0)Require(row.cost.text=="Own\n"+e.Data.Products[i-1].name&&!row.buy.interactable&&!row.cost.isTextTruncated&&!row.cost.isTextOverflowing,"Locked shelf shows the wrong prerequisite or clips: "+i);
                }
            }
            finally{Array.Copy(savedProductsForLocks,s.products,savedProductsForLocks.Length);s.cash=savedCashForLocks;typeof(RedesignEngine).GetField("cached",Flags).SetValue(e,null);ui.Refresh();}
            log.Add("locked product rows show their prerequisite without a false zero price; level labels clear buttons");
            for(int tier=0;tier<3;tier++)
            {
                var indices=e.Data.Cards.Select((card,index)=>new{card,index}).Where(x=>(int)x.card.tier==tier).Select(x=>x.index).ToArray();
                int found=indices.Count(i=>!s.cardLevels[i].IsZero);
                Require(Bound("discovered-"+tier)==found+" / "+indices.Length+" discovered","Wrong rarity discovery count: "+tier);
            }
            log.Add("each rarity heading reports its own discovered cards");
            ui.Open("Upgrades");ui.Handle("Filter","view");
            Require(Bound("catalogue-count").StartsWith("0 matching")&&Bound("catalogue-empty")=="No locked upgrades. Unowned upgrades are available for cash.","Upcoming catalogue does not explain cash-only eligibility");
            var empty=ui.textBindings.Single(b=>b.key=="catalogue-empty").text;Canvas.ForceUpdateCanvases();empty.ForceMeshUpdate(true,true);
            Require(!empty.isTextTruncated&&!empty.isTextOverflowing,"Upcoming explanation does not fit");
            ui.searchInput.text="no-matching-upgrade-zzzz";
            Require(Bound("catalogue-empty")=="No upgrades match. Try a different filter or search.","Filtered empty state lost its search guidance");
            ui.searchInput.text="";ui.Handle("Filter","view");ui.Handle("Filter","view");ui.Handle("Filter","view");Hide();
            log.Add("catalogue empty states explain cash-only eligibility and failed searches");
            var originalName=s.storeName;
            try
            {
                s.storeName="\u0926\u0940\u0935\u093e\u0932\u0940";ui.Refresh();
                Require(Bound("shop-name")==GameState.StoreNameUpdateRequired&&s.storeName!="", "Unsupported saved name is not safely represented");
                if(ui.textBindings.Any(b=>b.key=="stats-shop-values")){ui.Open("Statistics");Require(Bound("stats-shop-values").Contains(GameState.StoreNameUpdateRequired),"Statistics shows unsupported saved glyphs");Hide();}
                ui.Open("Naming");var error=ui.textBindings.Single(b=>b.key=="naming-error").text;
                var rename=ui.GetComponentsInChildren<ClassicControl>(true).First(c=>c.action=="Rename").GetComponent<Button>();
                Require(!rename.interactable&&error.text.StartsWith("Use Latin letters")&&s.storeName=="\u0926\u0940\u0935\u093e\u0932\u0940","Unsupported input lacks an actionable error");
                foreach(var sample in new[]{"", "!!!", "\u0926\u0940\u0935\u093e\u0932\u0940", "Rocket Raja"})
                {
                    ui.nameInput.text=sample;ui.Refresh();bool valid=GameState.TryStoreName(sample,out _);
                    Require(rename.interactable==valid,"Name save availability incorrect");
                    if(!valid){Require(error.transform.parent.gameObject.activeSelf,"Invalid name has no explanation");Canvas.ForceUpdateCanvases();error.ForceMeshUpdate(true,true);Require(!error.isTextTruncated&&!error.isTextOverflowing,"Name error is clipped: "+error.text);}
                }
                Require(s.storeName=="\u0926\u0940\u0935\u093e\u0932\u0940","Editing the input changed the saved name");
            }
            finally{s.storeName=originalName;Hide();ui.Refresh();}
            log.Add("unsupported saved names remain intact and naming errors explain the fix");
            var savedCards=(Natural[])s.cardLevels.Clone();
            try
            {
                for(int i=0;i<s.cardLevels.Length;i++)s.cardLevels[i]=1;
                ui.SetTab("Legacy");ui.Refresh();
                for(int i=0;i<s.cardLevels.Length;i++)
                {
                    ui.Handle("Card",i.ToString());Canvas.ForceUpdateCanvases();
                    Require(ui.CurrentDialog=="CardDetail"&&Bound("full-name")==e.Data.Cards[i].name,"Wrong Talent detail: "+i);
                    LayoutAudit();ui.Close();
                }
                foreach(var value in new[]{999999999,1000000000})
                {
                    s.cardLevels[0]=value;ui.Refresh();ui.Handle("Card","0");Canvas.ForceUpdateCanvases();
                    Require(ui.CurrentDialog=="CardDetail","High-level Talent detail did not open");LayoutAudit();ui.Close();
                }
                for(int i=0;i<s.cardLevels.Length;i++)s.cardLevels[i]=999999999;
                ui.Refresh();Canvas.ForceUpdateCanvases();
                foreach(var card in ui.cards){card.level.ForceMeshUpdate(true,true);Require(!card.level.isTextTruncated&&!card.level.isTextOverflowing,"High Talent grid level is clipped");}
                for(int i=0;i<s.cardLevels.Length;i++)s.cardLevels[i]=1;
                ui.Refresh();Canvas.ForceUpdateCanvases();
                Require(ui.cards.All(c=>Mathf.Approximately(((RectTransform)c.level.transform.parent).anchorMin.x,.28f)),"Ordinary Talent badges did not return to their normal width");
            }
            finally{Array.Copy(savedCards,s.cardLevels,savedCards.Length);Hide();ui.Refresh();}
            log.Add("all 28 Talent detail names and sampled high levels fit without truncation; grid badges expand only when needed");
            var routes=ui.dialogs.Select(v=>v.route).Where(r=>r!="DrawReveal"&&r!="SaveRecovery"&&r!="RecoveryExit").ToArray();
            foreach(var route in routes){Hide();ui.Open(route);ui.Refresh();Require(ui.CurrentDialog==route,"Route failed: "+route);ui.Close();}
            Hide();Require(count==ui.GetComponentsInChildren<RectTransform>(true).Length,"Runtime UI structure changed");ui.SetTab("Home");log.Add(routes.Length+" ordinary dialog routes, controls retain preplaced hierarchy");
            return "PASS: "+string.Join("; ",log);
        }
        public static string HomeProductGoalAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();var s=ui.Engine.State;var levels=(int[])s.products.Clone();var topics=s.learnedTopics.ToArray();bool skipped=s.tutorial.skipped,reduced=s.reducedMotion,tutorial=ui.tutorial&&ui.tutorial.enabled;var cash=s.cash;
            try
            {
                if(ui.tutorial)ui.tutorial.enabled=false;s.tutorial.skipped=true;s.reducedMotion=true;foreach(var topic in RedesignGuidance.Topics)if(!s.learnedTopics.Contains(topic))s.learnedTopics.Add(topic);
                var goal=(RectTransform)ui.panels.Single(v=>v.route=="Home").root.transform.Find("Next display");var goalText=ui.textBindings.Single(b=>b.key=="home-goal").text;
                Action<string,int> check=(expected,target)=>{
                    ui.SetTab("Home");ui.Refresh();Canvas.ForceUpdateCanvases();goalText.ForceMeshUpdate(true,true);
                    Require(goal.gameObject.activeInHierarchy&&goalText.text==expected&&!goalText.isTextTruncated&&!goalText.isTextOverflowing,"Wrong or clipped Home goal: "+goalText.text+" expected "+expected);
                    var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,goal.TransformPoint(new Vector3(goal.rect.xMin+goal.rect.width*.3f,goal.rect.center.y,0))),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                    Require(hits.Count>0&&(hits[0].gameObject==goal.gameObject||hits[0].gameObject.transform.IsChildOf(goal)),"Home goal raycast blocked for "+expected+" at "+pointer.position+" by "+(hits.Count==0?"nothing":hits[0].gameObject.name));ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);Require(ui.CurrentTab=="Products","Home goal did not open Products");Canvas.ForceUpdateCanvases();
                    if(target>=0){var scroll=ui.panels.Single(p=>p.route=="Products").scroll;var row=(RectTransform)ui.products[target].buy.transform.parent;var center=scroll.viewport.InverseTransformPoint(row.TransformPoint(row.rect.center));Require(scroll.viewport.rect.Contains(center),"Home goal did not reveal its product: "+target);}
                    Require(s.cash.CompareTo(cash)==0,"Home goal changed cash");
                };
                for(int target=0;target<s.products.Length;target++){for(int i=0;i<s.products.Length;i++)s.products[i]=i<target?1:0;check("Stock "+ui.Engine.Data.Products[target].name+" · ₹"+ui.Engine.LevelQuote(target,1).cost,target);}
                for(int i=0;i<s.products.Length;i++)s.products[i]=1;check(ui.Engine.Data.Products[0].name+" · next Lvl 10",0);
                for(int i=0;i<s.products.Length;i++)s.products[i]=Catalog.MaxLevel;s.products[4]=49;check(ui.Engine.Data.Products[4].name+" · next Lvl 50",4);
                for(int target=0;target<s.products.Length;target++){for(int i=0;i<s.products.Length;i++)s.products[i]=Catalog.MaxLevel;s.products[target]=Catalog.MaxLevel-1;check(ui.Engine.Data.Products[target].name+" · next Lvl "+Catalog.MaxLevel,target);}
                for(int i=0;i<s.products.Length;i++)s.products[i]=Catalog.MaxLevel;check("Review products at max level",-1);
                return "PASS "+Screen.width+"x"+Screen.height+" eight stock goals, eight final milestones, cap and matching navigation";
            }
            finally{Array.Copy(levels,s.products,levels.Length);s.tutorial.skipped=skipped;s.reducedMotion=reduced;s.learnedTopics.Clear();s.learnedTopics.AddRange(topics);Hide();if(ui.tutorial)ui.tutorial.enabled=tutorial;ui.Refresh();}
        }
        public static string TalentGridAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();Require(ui.CurrentTab=="Legacy"&&ui.CurrentDialog=="","Open Legacy and let its layout settle first");var state=ui.Engine.State;var levels=(Natural[])state.cardLevels.Clone();bool reduced=state.reducedMotion;bool tutorial=ui.tutorial&&ui.tutorial.enabled;
            try
            {
                if(ui.tutorial)ui.tutorial.enabled=false;state.reducedMotion=true;ui.Refresh();var scroll=ui.panels.Single(v=>v.route=="Legacy").scroll;int count=ui.GetComponentsInChildren<Transform>(true).Length;float minName=100,minLong=100;
                foreach(var value in new[]{0,1,9999,999999999,1000000000})
                {
                    for(int i=0;i<levels.Length;i++)state.cardLevels[i]=value;ui.Refresh();Canvas.ForceUpdateCanvases();
                    for(int i=0;i<ui.cards.Length;i++)
                    {
                        var card=ui.cards[i];var badge=(RectTransform)card.level.transform.parent;card.name.ForceMeshUpdate(true,true);card.level.ForceMeshUpdate(true,true);
                        Require(card.name.text==ui.Engine.Data.Cards[i].name&&!card.name.isTextOverflowing&&!card.name.isTextTruncated,"Talent name clipped or incorrect: "+i);
                        Require(card.level.text==(value==0?"LOCKED":"Lvl "+RedesignCardCopy.Count(state.cardLevels[i]))&&!card.level.isTextOverflowing&&!card.level.isTextTruncated,"Talent level clipped or incorrect: "+i);
                        var br=RectBounds(badge);var nr=RectBounds(card.name.rectTransform);var ar=RectBounds(card.art.rectTransform);var fr=RectBounds((RectTransform)card.button.transform);
                        Require(br.xMin>=fr.xMin-.01f&&br.xMax<=fr.xMax+.01f&&!br.Overlaps(nr)&&br.yMax<=ar.yMin+.01f,"Talent badge overlaps frame, name or artwork: "+i);
                        minName=Mathf.Min(minName,card.name.fontSize);if(value==999999999)minLong=Mathf.Min(minLong,card.level.fontSize);
                    }
                }
                for(int i=0;i<levels.Length;i++)state.cardLevels[i]=999999999;ui.Refresh();Canvas.ForceUpdateCanvases();var chosen=ui.cards[5];var target=(RectTransform)chosen.button.transform;var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content,target);float overflow=scroll.content.rect.height-scroll.viewport.rect.height;if(overflow>0)scroll.verticalNormalizedPosition=1-Mathf.Clamp01((scroll.content.rect.yMax-bounds.center.y-scroll.viewport.rect.height*.5f)/overflow);scroll.StopMovement();Canvas.ForceUpdateCanvases();
                var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,chosen.level.transform.parent.position),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Require(hits.Count>0&&(hits[0].gameObject==chosen.button.gameObject||hits[0].gameObject.transform.IsChildOf(chosen.button.transform)),"Talent badge raycast blocked");ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);Require(ui.CurrentDialog=="CardDetail"&&Bound("full-name")==ui.Engine.Data.Cards[5].name&&Bound("full-level")=="Lvl 999999999","Talent badge opened wrong detail or level");ui.Close();
                Require(count==ui.GetComponentsInChildren<Transform>(true).Length,"Talent grid created runtime UI");return "PASS "+Screen.width+"x"+Screen.height+" 28 names and five level states, bounds and detail raycast; min name="+minName+" long level="+minLong;
            }
            finally{Array.Copy(levels,state.cardLevels,levels.Length);state.reducedMotion=reduced;Hide();if(ui.tutorial)ui.tutorial.enabled=tutorial;ui.Refresh();}
        }
        static Rect RectBounds(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);}
        public static string ShopStatusAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();Require(ui.CurrentTab=="Shop"&&ui.CurrentDialog=="","Open Shop and let its layout settle first");
            var view=ui.panels.Single(v=>v.route=="Shop");var balance=view.scroll.content.Find("Balance");var kicker=balance.Find("Kicker").GetComponent<TMP_Text>();var cash=balance.Find("KK").GetComponent<TMP_Text>();var status=view.scroll.content.Find("Store status").GetComponentInChildren<TMP_Text>(true);
            var messages=new[]{"Kaju Katli packs are not available yet.","Purchase pending — return to its pack to check the outcome.","Purchase could not be verified. No KK was granted.","Purchase cancelled. Nothing was charged.","Development purchase delivered."};
            try
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(view.scroll.content);view.scroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();
                foreach(var message in messages){status.text=message;status.ForceMeshUpdate(true,true);Require(!status.isTextOverflowing&&!status.isTextTruncated&&status.textInfo.lineCount==1&&status.fontSize>=10.99f,"Shop status does not fit: "+message);}
                foreach(var value in new[]{"0","400","999999999","1.00ac"})
                {
                    cash.text=value+" <size=28><sprite=0></size>";cash.ForceMeshUpdate(true,true);kicker.ForceMeshUpdate(true,true);
                    Require(!cash.isTextOverflowing&&!cash.isTextTruncated&&!TextBounds(cash).Overlaps(TextBounds(kicker)),"Shop balance does not fit: "+value);
                }
                var button=view.scroll.content.Find("24-hour cash offer/Buy").GetComponent<Button>();var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)button.transform).position)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Require(hits.Count>0&&(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform)),"First Shop offer is not reachable at the top of the list");
                return "PASS "+Screen.width+"x"+Screen.height+" five Shop statuses, four sample balances and first-offer raycast";
            }
            finally{ui.Refresh();}
        }
        public static string SkillTimingAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();Require(ui.CurrentDialog=="Skills","Open Skills and let its layout settle first");
            var view=ui.dialogs.Single(v=>v.route=="Skills");Canvas.ForceUpdateCanvases();var samples=new[]{"Duration: 1m 19s   Cooldown: 4m 59s","Duration: Instant   Cooldown: 10m","Duration: 30s   Cooldown: 4m 46s"};
            try
            {
                for(int i=0;i<3;i++)
                {
                    var row=view.scroll.content.Find("Skill "+i);var timing=row.Find("Timing").GetComponent<TMP_Text>();var effect=row.Find("Effect").GetComponent<TMP_Text>();var details=row.Find("Details").GetComponentInChildren<TMP_Text>(true);
                    effect.ForceMeshUpdate(true,true);details.ForceMeshUpdate(true,true);
                    foreach(var sample in samples)
                    {
                        timing.text=sample;timing.ForceMeshUpdate(true,true);
                        Require(!timing.isTextOverflowing&&!timing.isTextTruncated&&timing.textInfo.lineCount==1&&timing.fontSize>=11.99f,"Skill timing does not fit: "+i+" "+sample);
                        Require(!TextBounds(timing).Overlaps(TextBounds(effect))&&!TextBounds(timing).Overlaps(TextBounds(details)),"Skill timing overlaps other visible text: "+i);
                    }
                }
                return "PASS "+Screen.width+"x"+Screen.height+" three skill timings and sampled long values fit without text overlap";
            }
            finally{ui.Refresh();}
        }
        static Rect TextBounds(TMP_Text text)
        {
            var b=text.textBounds;var lo=text.transform.TransformPoint(b.min);var hi=text.transform.TransformPoint(b.max);return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
        }
        public static string NavigationAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();ui.motion.reduced=true;ui.Engine.State.reducedMotion=true;ui.SetTab("Home");
            int count=ui.GetComponentsInChildren<Transform>(true).Length;
            Action<int> check=selected=>{for(int i=0;i<ui.navigation.Length;i++){var button=ui.navigation[i];var label=button.transform.Find("Label").GetComponent<TMP_Text>();Require(!button.transform.Find("Selected indicator"),"Obsolete navigation bar: "+i);Require(label.color==(Color)(i==selected?new Color32(255,216,110,255):new Color32(255,244,219,255)),"Wrong navigation label color: "+i);}};
            check(-1);
            for(int i=0;i<ui.navigation.Length;i++)
            {
                Canvas.ForceUpdateCanvases();var button=ui.navigation[i];var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)button.transform).position),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Require(hits.Count>0&&(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform)),"Navigation raycast blocked: "+i);
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);Require(ui.CurrentTab==ui.panels[i+1].route,"Wrong tab opened: "+i);check(i);
                ui.Open("Settings");check(i);ui.Close();check(i);
                ui.SetTab("Home");check(-1);
            }
            Require(count==ui.GetComponentsInChildren<Transform>(true).Length,"Navigation created runtime UI");return "PASS "+Screen.width+"x"+Screen.height+" four tab raycasts, persistent selected markers and Home reset";
        }
        public static string SettingsCopyAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");
            ui.Bind();Require(ui.CurrentDialog=="Settings","Open Settings and let its layout settle first");
            var view=ui.dialogs.Single(v=>v.route=="Settings");view.scroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
            foreach(var key in new[]{"music","sound","motion"})
            {
                var row=view.scroll.content.Find(key);var text=row.Find("Copy").GetComponent<TMP_Text>();var title=row.Find("Title").GetComponent<TMP_Text>();var toggle=row.GetComponentInChildren<ClassicSettingsSwitch>(true);
                text.ForceMeshUpdate(true,true);var a=new Vector3[4];var b=new Vector3[4];var c=new Vector3[4];text.rectTransform.GetWorldCorners(a);title.rectTransform.GetWorldCorners(b);((RectTransform)toggle.transform).GetWorldCorners(c);
                Require(!text.isTextOverflowing&&!text.isTextTruncated&&text.textInfo.lineCount==1&&text.fontSize>=12.99f,"Settings description does not fit: "+key);
                Require(a[1].y<=b[0].y+.01f&&a[2].x<=c[0].x+.01f,"Settings description overlaps title or switch: "+key);
                var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,toggle.track.position),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Require(hits.Count>0&&(hits[0].gameObject==toggle.gameObject||hits[0].gameObject.transform.IsChildOf(toggle.transform)),"Settings switch raycast blocked: "+key);
                Func<bool> value=()=>key=="music"?ui.Engine.State.music:key=="sound"?ui.Engine.State.sound:ui.Engine.State.reducedMotion;bool before=value();
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);Require(value()!=before,"Settings switch did not change: "+key);
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);Require(value()==before,"Settings switch did not restore: "+key);
            }
            return "PASS "+Screen.width+"x"+Screen.height+" three Settings descriptions fit and switches respond";
        }
        public static string ShelfHitAudit()
        {
            Require(EditorApplication.isPlaying,"Play disposable scene first");var ui=UI;Require(ui.driver.IsDisposableGuest,"QA must be isolated");ui.Bind();
            var s=ui.Engine.State;var products=(int[])s.products.Clone();bool reduced=s.reducedMotion;bool tutorial=ui.tutorial&&ui.tutorial.enabled;
            try
            {
                if(ui.tutorial)ui.tutorial.enabled=false;s.reducedMotion=true;for(int i=0;i<products.Length;i++)s.products[i]=1;
                Hide();ui.SetTab("Home");ui.Refresh();Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
                for(int i=0;i<ui.shelfProducts.Length;i++)
                {
                    var slot=ui.shelfProducts[i].transform.parent;var graphic=slot.GetComponent<Graphic>();var rect=graphic.rectTransform.rect;var pad=graphic.raycastPadding;
                    Require(rect.width-pad.x-pad.z>=47.99f&&rect.height-pad.y-pad.w>=47.99f,"Shelf hit area below 48 reference units: "+i);
                    foreach(var target in new[]{(RectTransform)slot.Find("Nameplate"),(RectTransform)ui.shelfProducts[i].transform})
                    {
                        var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,target.position),button=PointerEventData.InputButton.Left};
                        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                        Require(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(slot),"Shelf "+i+" raycast reaches "+(hits.Count==0?"nothing":hits[0].gameObject.name));
                        var taps = ui.Engine.State.manualTaps;
                        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
                        Require(ui.CurrentDialog==""&&ui.Engine.State.manualTaps.Value==taps.Value,"Shelf touch opened a dialog or earned a tap: "+i);
                    }
                }
                var counter=ui.tapTarget.GetComponent<Graphic>();var counterBounds=HitBounds(counter);
                for(int i=0;i<ui.shelfProducts.Length;i++)
                {
                    var a=HitBounds(ui.shelfProducts[i].transform.parent.GetComponent<Graphic>());
                    Require(!a.Overlaps(counterBounds),"Shelf hit area overlaps the counter: "+i);
                    for(int j=0;j<i;j++)Require(!a.Overlaps(HitBounds(ui.shelfProducts[j].transform.parent.GetComponent<Graphic>())),"Shelf hit areas overlap: "+j+"/"+i);
                }
                var cp=counter.raycastPadding;var cr=counter.rectTransform.rect;
                Require(cr.width-cp.x-cp.z>=47.99f&&cr.height-cp.y-cp.w>=47.99f,"Counter hit area below 48 reference units");
                var tap=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,ui.motion.tapHint.position)};var tapHits=new List<RaycastResult>();EventSystem.current.RaycastAll(tap,tapHits);
                Require(tapHits.Count>0&&tapHits[0].gameObject==ui.tapTarget.gameObject,"Tap invitation is obscured by a shelf");
                return "PASS "+Screen.width+"x"+Screen.height+" eight shelf labels and artworks give no action, 48-unit bounds and counter";
            }
            finally{Array.Copy(products,s.products,products.Length);s.reducedMotion=reduced;Hide();if(ui.tutorial)ui.tutorial.enabled=tutorial;ui.Refresh();}
        }
        static Rect HitBounds(Graphic graphic)
        {
            var r=graphic.rectTransform.rect;var p=graphic.raycastPadding;var t=graphic.rectTransform;
            var low=t.TransformPoint(new Vector3(r.xMin+p.x,r.yMin+p.y,0));var high=t.TransformPoint(new Vector3(r.xMax-p.z,r.yMax-p.w,0));
            return Rect.MinMaxRect(low.x,low.y,high.x,high.y);
        }
        public static string Route(string route)
        {
            var ui=UI;ui.Bind();Hide();ui.motion.reduced=true;ui.Engine.State.reducedMotion=true;
            if(route=="Home"||route=="Player"||route=="Products"||route=="Legacy"||route=="Shop")ui.SetTab(route);
            else if(route=="DrawReveal"){ui.SetTab("Legacy");if(ui.Engine.State.reveal.pending)ui.Open("DrawReveal");else ui.Handle("Draw","1");}
            else {ui.SetTab("Player");ui.Open(route);}
            Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
            return ui.CurrentTab+"/"+ui.CurrentDialog;
        }
        public static string Capture(string path)
        {
            var ui=UI;Canvas.ForceUpdateCanvases();ui.GetComponent<ClassicLayout>().Apply();Canvas.ForceUpdateCanvases();
            return ClassicImportQA.Capture(path);
        }
        public static string LayoutAudit()
        {
            var ui=UI;var issues=new List<string>();var v=ui.dialogs.FirstOrDefault(d=>d.route==ui.CurrentDialog);
            if(ui.CurrentTab=="Home"&&ui.CurrentDialog=="")
            {
                var next=ui.panels.Single(p=>p.route=="Home").root.transform.Find("Next display") as RectTransform;
                var income=ui.GetComponent<ClassicLayout>().income;
                if(next&&next.gameObject.activeInHierarchy&&income&&income.gameObject.activeInHierarchy)
                {
                    var nextCorners=new Vector3[4];var incomeCorners=new Vector3[4];
                    next.GetWorldCorners(nextCorners);income.GetWorldCorners(incomeCorners);
                    if(nextCorners[0].y<incomeCorners[2].y)issues.Add("Home goal overlaps income");
                    var goalButton=next.GetComponent<Button>();
                    if(goalButton&&goalButton.interactable&&(!goalButton.targetGraphic||!goalButton.targetGraphic.raycastTarget))issues.Add("Home goal cannot receive pointer input");
                }
                foreach(var key in new[]{"cash","shop-name"})
                {
                    var text=ui.textBindings.Single(b=>b.key==key).text;
                    text.ForceMeshUpdate(true,true);
                    if(text.isTextTruncated||text.isTextOverflowing)issues.Add("Home "+key+" text does not fit");
                }
                for(int i=0;i<ui.shelfProducts.Length;i++)
                {
                    var merchandise=ui.shelfProducts[i];
                    var label=merchandise.transform.parent.Find("Nameplate").GetComponent<TMP_Text>();
                    label.ForceMeshUpdate(true,true);
                    var artCorners=new Vector3[4];var labelCorners=new Vector3[4];
                    ((RectTransform)merchandise.transform).GetWorldCorners(artCorners);label.rectTransform.GetWorldCorners(labelCorners);
                    if(label.text!=ui.Engine.Data.Products[i].name)issues.Add("Home shelf name differs from its product: "+i);
                    if(label.isTextTruncated||label.isTextOverflowing||label.textInfo.lineCount>1)issues.Add("Home shelf name does not fit on one line: "+label.text);
                    if(artCorners[0].y<labelCorners[2].y-.01f)issues.Add("Home shelf artwork overlaps name: "+label.text);
                }
            }
            if(ui.CurrentTab=="Legacy"&&ui.CurrentDialog=="")
            {
                foreach(var card in ui.cards)
                {
                    card.name.ForceMeshUpdate(true,true);card.level.ForceMeshUpdate(true,true);
                    if(card.name.isTextTruncated||card.name.isTextOverflowing||card.level.isTextTruncated||card.level.isTextOverflowing)issues.Add("Talent card text does not fit: "+card.name.text);
                }
            }
            if(v!=null)
            {
                var corners=new Vector3[4];v.window.GetWorldCorners(corners);
                if(corners[0].x<-.5f||corners[0].y<-.5f||corners[2].x>Screen.width+.5f||corners[2].y>Screen.height+.5f)issues.Add("window outside screen");
                if(v.scroll&&v.scroll.content.rect.width>v.scroll.viewport.rect.width+1)issues.Add("horizontal content overflow");
                if(v.route!="SaveRecovery"&&v.route!="RecoveryExit")Require(v.root.transform.Find("Outside dismissal").GetComponent<Button>().interactable,"Missing dismiss target");
                var title=v.window.Find("Header/Title");if(title&&title.GetComponent<TMP_Text>().isTextOverflowing)issues.Add("title overflow");
                if(v.route=="ProductDetail")
                {
                    foreach (var key in new[] { "product-detail-level", "product-next-level", "product-earnings", "product-progress-label", "synergy-progress-label" })
                    {
                        var label=ui.textBindings.Single(binding=>binding.key==key).text;
                        if (!label.gameObject.activeInHierarchy) continue;
                        label.ForceMeshUpdate(true,true);
                        if(label.isTextTruncated||label.isTextOverflowing)issues.Add("Product label does not fit: "+label.text);
                    }
                }
                if(v.route=="CardDetail")
                {
                    var name=ui.textBindings.Single(b=>b.key=="full-name").text;name.ForceMeshUpdate(true,true);
                    if(name.isTextTruncated||name.isTextOverflowing)issues.Add("Talent card name does not fit: "+name.text);
                    var level=ui.textBindings.Single(b=>b.key=="full-level").text;level.ForceMeshUpdate(true,true);
                    if(level.isTextTruncated||level.isTextOverflowing)issues.Add("Talent card level does not fit: "+level.text);
                    var rarity=ui.textBindings.Single(b=>b.key=="full-rarity").text;rarity.ForceMeshUpdate(true,true);
                    if(rarity.isTextTruncated||rarity.isTextOverflowing)issues.Add("Talent rarity does not fit: "+rarity.text);
                    var permanent=v.window.Find("Permanent").GetComponent<TMP_Text>();permanent.ForceMeshUpdate(true,true);
                    var flavor=ui.textBindings.Single(b=>b.key=="full-flavor").text;var permanentCorners=new Vector3[4];var flavorCorners=new Vector3[4];permanent.rectTransform.GetWorldCorners(permanentCorners);flavor.rectTransform.GetWorldCorners(flavorCorners);
                    if(permanent.isTextTruncated||permanent.isTextOverflowing||permanentCorners[2].y>flavorCorners[0].y+.01f)issues.Add("Talent permanent-bonus label does not fit");
                    var nameCorners=new Vector3[4];var badgeCorners=new Vector3[4];var rarityCorners=new Vector3[4];
                    name.rectTransform.GetWorldCorners(nameCorners);((RectTransform)level.transform.parent).GetWorldCorners(badgeCorners);rarity.rectTransform.GetWorldCorners(rarityCorners);
                    if(nameCorners[0].y<badgeCorners[2].y-.01f||rarityCorners[2].x>badgeCorners[0].x+.01f)issues.Add("Talent title, rarity and level regions overlap");
                }
            }
            Require(issues.Count==0,ui.CurrentDialog+": "+string.Join(",",issues));return "PASS "+Screen.width+"x"+Screen.height+" "+ui.CurrentTab+"/"+ui.CurrentDialog;
        }
        public static string Hierarchy(string path)
        {
            var root=UI.transform;
            string Name(Transform t)=>t==root?t.name:Name(t.parent)+"/"+t.name;
            var rows=root.GetComponentsInChildren<RectTransform>(true).Select(t=>Name(t)+"|"+string.Join(",",t.GetComponents<Component>().Where(c=>c).Select(c=>c.GetType().FullName).OrderBy(n=>n))).OrderBy(s=>s);
            File.WriteAllLines(path,rows);return "Saved UI hierarchy and component types: "+path;
        }
        public static string Restore()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Stop Play before restoring");
            for(int i=0;i<SceneManager.sceneCount;i++)Require(!SceneManager.GetSceneAt(i).isDirty,"QA scene dirty; inspect first");
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity",OpenSceneMode.Single);
            AssetDatabase.DeleteAsset(QAPath);
            return "Restored original Bootstrap scene; disposable QA scene removed and excluded from builds";
        }
    }
}
