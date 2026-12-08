using System;
using System.Collections.Generic;
using System.Linq;
using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [Serializable] public sealed class ClassicTextBinding { public string key; public TMP_Text text; }
    [Serializable] public sealed class ClassicImageBinding { public string key; public Image image; }
    [Serializable] public sealed class ClassicView { public string route; public GameObject root; public RectTransform window; public CanvasGroup group; public ScrollRect scroll; public float preferredHeight; }
    [Serializable] public sealed class ClassicProductRow { public TMP_Text name,level,income,cost; public Button buy; public Image progress; public RectTransform artFrame; }
    [Serializable] public sealed class ClassicCardRow { public TMP_Text name,level; public Button button; public Image frame,art; public CanvasGroup group; }
    [Serializable] public sealed class ClassicUpgradeRow { public GameObject root; public TMP_Text title,copy,cost; public Button buy; public ClassicControl control; public Image artwork; }

    /// <summary>Bindings and navigation for saved native Classic screens. Owns no UI factories.</summary>
    public sealed partial class ClassicUI : MonoBehaviour
    {
        public RedesignRuntimeDriver driver;
        public ClassicMotion motion;
        public ClassicView[] panels,dialogs;
        public ClassicTextBinding[] textBindings;
        public ClassicImageBinding[] imageBindings;
        public ClassicProductRow[] products;
        public ClassicCardRow[] cards;
        public ClassicUpgradeRow[] nextUpgrades,catalogueRows;
        public Sprite[] productArt,cardArt,miniFrames,outerFrames,innerFrames;
        public Sprite blueButton,ivoryButton,disabledButton,redButton;
        public Button[] navigation,homeSkills;
        public GameObject[] shelfProducts;
        public Image[] homeSkillImages;
        public Sprite[] skillArt;
        public Sprite lockArt;
        public Sprite[] upgradeTypeIcons=Array.Empty<Sprite>();
        public Image legacyCurrencyIcon;
        public Material undiscoveredMaterial;
        public TMP_InputField nameInput,searchInput;
        public GameObject toast,revealFront,revealBack,revealResult;
        public RectTransform revealCard;
        public Button revealContinue;
        public RedesignTapTarget tapTarget;
        public bool isolatedPreview=true;
        public ClassicApplication application;
        public TMP_Text recoveryMessage;
        public ClassicTutorial tutorial;
        public ClassicProgression progression;
        public RedesignAudio audioFeedback;
        public ClassicFestivalFeel festivalFeel;
        public ClassicBazaarPatron bazaarPatron;
        public ClassicDailyLogin dailyLogin;
        public ClassicRocketCourier rocketCourier;
        public ClassicGrandFinale grandFinale;
        public ClassicLeaderboards leaderboards;
        public GameObject developerResetDialog;
        Image prestigeProgressFill;
        public string CurrentTab { get; private set; }="Home";
        public string CurrentDialog => stack.Count==0?"":stack[stack.Count-1].route;
        public RedesignEngine Engine => driver.Session?.Engine;
        readonly Dictionary<string,TMP_Text> texts=new Dictionary<string,TMP_Text>();
        readonly Dictionary<string,Image> images=new Dictionary<string,Image>();
        readonly List<ClassicView> stack=new List<ClassicView>();
        readonly List<ClassicControl> controls=new List<ClassicControl>();
        int quantity=int.MaxValue,tapQuantity=int.MaxValue,product,skill,selectedCard,pack,page;
        string search="",view="Available",category="All",lastRevision="";
        float refreshAt,noticeUntil;bool closing,initialized;
        CashBatchQuote batch;FameQuote prestige;ClassicDrawQuote five;TalentDrawQuote one;
        static readonly string[] SkillNames={"Festival Rush","Helping Hands","Bulk Order"};
        static readonly int[] Quantities={1,10,100,int.MaxValue};
        int LevelQuantity(int index) => index < -1 || index >= 8 ? 1 : (index < 0 ? Engine.State.tapLevel : Engine.State.products[index]) == 0 ? 1 : index < 0 ? tapQuantity : quantity;
        void Awake()
        {
            if(developerResetDialog)developerResetDialog.SetActive(false);
            if(!driver||!motion||products.Length!=8||cards.Length!=28||nextUpgrades.Length!=10||catalogueRows.Length!=20)throw new InvalidOperationException("Classic UI is missing its Editor-authored bindings");
            foreach(var b in textBindings)texts.Add(b.key,b.text);foreach(var b in imageBindings)images.Add(b.key,b.image);
            if (texts.TryGetValue("prestige-progress", out var progress))
                prestigeProgressFill = progress.transform.parent.Find("Prestige progress track/Track inset/Fill")?.GetComponent<Image>();
            BindDailyAdOffers();
            controls.AddRange(GetComponentsInChildren<ClassicControl>(true));
            BindPackPurchaseControls();
            tapTarget.Tap=Tap;searchInput.onValueChanged.AddListener(Search);
        }
        void Start(){if(driver.Initialized)Bind();}
        public void Bind()
        {
            if(initialized)return;if(!driver.Initialized)throw new InvalidOperationException("Bind Classic after its session initializes");initialized=true;driver.Changed+=OnChanged;Refresh();
            InitializeOfflineAds();
            if(!application){if(Engine.State.reveal.pending)Open("DrawReveal");else if(Engine.State.offline.HasPendingPopup)Open("Offline");}
        }
        void OnDestroy(){CancelOfflineAd();ClearDailyAd();offlineAds.Dispose();if(driver)driver.Changed-=OnChanged;if(searchInput)searchInput.onValueChanged.RemoveListener(Search);if(tapTarget)tapTarget.Tap=null;}
        void OnChanged(){if(initialized)Refresh();}
        void Update()
        {
            if(!initialized)return;offlineAds.Tick();SettleDailyAd();if(Time.unscaledTime>=refreshAt){refreshAt=Time.unscaledTime+.1f;Refresh();}
            if(toast&&toast.activeSelf&&Time.unscaledTime>=noticeUntil)toast.SetActive(false);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if (festivalFeel && festivalFeel.PrestigeAnimating) festivalFeel.SkipPrestige();
                else if(stack.Count>0)Close();
                else SetTab("Home");
            }
        }
        void Text(string key,string value){if(texts.TryGetValue(key,out var t)&&t.text!=value)t.text=value;}
        void Picture(string key,Sprite value){if(images.TryGetValue(key,out var image))image.sprite=value;}
        static string Cash(Amount value)=>"₹"+value;
        static string Count(Natural n)=>RedesignCardCopy.Count(n);
        static string DisplayStoreName(string value)
        {
            if(string.IsNullOrEmpty(value))return "DIWALI DUKAAN";
            return GameState.TryStoreName(value,out var name)?name:GameState.StoreNameUpdateRequired;
        }
        void Enable(string action,string parameter,bool enabled)
        {
            foreach(var control in controls)if(control.action==action&&control.parameter==parameter){var b=control.GetComponent<Button>();b.interactable=enabled;if(b.targetGraphic is Image img&&control.action!="Card"){if(control.htmlStyle>0)SetButtonSkin(b,enabled);else {img.sprite=enabled?blueButton:disabledButton;control.SetAvailabilityText(enabled);}}}
        }
        // Transient banners are disabled; retain this entry point for existing callers.
        public void Notice(string message){if(toast)toast.SetActive(false);}
        public void ErrorNotice(string message)
        {
            if(!toast)return;
            Text("toast",message);
            noticeUntil=Time.unscaledTime+4;
            toast.SetActive(true);
        }
        bool Command(Func<RedesignEngine,bool> action){if(!driver.Command(action)){ErrorNotice(driver.RecoveryNotice??"This action is unavailable. Your progress has not changed.");return false;}return true;}

        void BuyLevels(int product)
        {
            var engine = Engine;
            bool isShelf = product >= 0;
            int levelBefore = isShelf ? engine.State.products[product] : engine.State.tapLevel;
            int stallBefore = isShelf ? engine.StallAppearance : 0;
            if (!Command(e => e.BuyLevels(product, LevelQuantity(product)))) return;

            bool stallUpgrade = isShelf && progression && progression.QueueStallReveal(stallBefore);
            var purchaseArt = isShelf ? products[product].artFrame : texts["tap-row-cost"].rectTransform;
            motion.Success(purchaseArt);
            if (isShelf) motion.Pulse((RectTransform)shelfProducts[product].transform);
            Notice("Purchase complete");
            if (!festivalFeel) return;

            festivalFeel.Ring(purchaseArt.position);
            int levelAfter = isShelf ? engine.State.products[product] : engine.State.tapLevel;
            festivalFeel.Levels(product, levelBefore, levelAfter, stallUpgrade);
        }

        void ConfirmPrestige()
        {
            if (CurrentDialog != "Prestige" || prestige == null) return;
            if (festivalFeel) festivalFeel.PreparePrestige();
            if (!Command(e => e.Prestige(prestige)))
            {
                if (festivalFeel) festivalFeel.FinishPrestige();
                return;
            }

            CloseAll();
            SetTab("Home");
            if (festivalFeel && festivalFeel.prestigeCinematic) festivalFeel.Prestige();
            else motion.Success(texts["shop-name"].rectTransform, 2, 22);
            Notice("A brighter beginning!");
        }

        public void SetTab(string tab)
        {
            if (!driver.Initialized || !driver.Session.CanMutate) return;
            if(!panels.Any(v=>v.route==tab))return;CloseAll(keepCourierFlight: true);CurrentTab=tab;
            foreach(var v in panels){motion.ResetView(v.root.transform);v.root.SetActive(v.route==tab);}
            for(int i=0;i<navigation.Length;i++)
            {
                ((Image)navigation[i].targetGraphic).sprite=blueButton;
                bool selected=panels[i+1].route==tab;
                var label=navigation[i].transform.Find("Label");if(label&&label.TryGetComponent<TMP_Text>(out var text))text.color=selected?new Color32(255,216,110,255):new Color32(255,244,219,255);
            }
            tapTarget.gameObject.SetActive(true);driver.Session.GameplayInputEnabled=true;motion.dialogOpen=false;
            if (tab == "Shop" && !isolatedPreview) driver.OpenKajuShop();
            var active=panels.First(v=>v.route==tab);Refresh();motion.Enter((RectTransform)active.root.transform,0,14);
            motion.Content(active.scroll?(RectTransform)active.scroll.transform:(RectTransform)active.root.transform);
            for(int i=0;i<navigation.Length;i++)if(panels[i+1].route==tab)motion.Pulse((RectTransform)navigation[i].transform.Find("Icon"));
        }
        bool postTutorialNaming;
        internal bool IsPostTutorialNamingOpen => postTutorialNaming && !closing && CurrentDialog == "Naming" &&
            Engine.PostTutorialNamingPending;

        internal bool TryOpenPostTutorialNaming(bool afterAchievement = false)
        {
            if (!Engine.PostTutorialNamingPending || Engine.State.reveal.pending || Engine.State.offline.HasPendingPopup)
                return false;
            if (CurrentDialog != "" && !(afterAchievement && CurrentDialog == "Achievements")) return false;
            OpenView("Naming", true);
            return CurrentDialog == "Naming";
        }

        public void Open(string route) => OpenView(route, false);

        void OpenView(string route, bool automaticNaming)
        {
            if(route=="DeveloperReset" && !driver.CanResetDevelopmentGame)return;
            if (IsAccountRoute(route)) return;
            if (!driver.Initialized || !driver.Session.CanMutate) return;
            var parts=route.Split(':');route=parts[0];if(parts.Length>1&&int.TryParse(parts[1],out int value)){if(route=="ProductDetail")product=value;if(route=="SkillDetail")skill=value;if(route=="CardDetail")selectedCard=value;}
            if (route == ClassicLeaderboards.Route && (!leaderboards || !leaderboards.Unlocked)) return;
            if(route=="Offline"&&!Engine.State.offline.HasPendingPopup)return;
            if(route==ClassicBazaarPatron.Route&&(!bazaarPatron||!bazaarPatron.CanOpen))return;
            if(route==ClassicDailyLogin.Route&&(!dailyLogin||!dailyLogin.CanOpen))return;
            if(route==ClassicGrandFinale.IntroRoute&&(!grandFinale||!Engine.GrandFinaleIntroPending))return;
            if(panels.Any(v=>v.route==route)){SetTab(route);return;}
            var next=dialogs.FirstOrDefault(v=>v.route==route);if(next==null){ErrorNotice("This view is unavailable.");return;}
            if(closing)return;
            if(route==ClassicRocketCourier.Route&&(!rocketCourier||!rocketCourier.PrepareOffer()))return;
            if(stack.Contains(next))
            {
                while(stack[stack.Count-1]!=next)
                {
                    var removed=stack[stack.Count-1];motion.ResetView(removed.root.transform);
                    removed.root.SetActive(false);stack.RemoveAt(stack.Count-1);dialogFocus.Remove(removed);
                }
                UpdateDialogLayers();RefreshDialog();RefreshHTMLPresentation();return;
            }
            if(stack.Count>0)motion.ResetView(stack[stack.Count-1].root.transform);
            if(route==ClassicBazaarPatron.Route)bazaarPatron.PrepareOffer();
            if(route==ClassicDailyLogin.Route)dailyLogin.Prepare();
            RememberDialogFocus(next);stack.Add(next);next.root.transform.SetAsLastSibling();next.root.SetActive(true);
            UpdateDialogLayers();
            if(route==ClassicGrandFinale.IntroRoute)grandFinale.BeginIntro();
            if (route == "Naming")
            {
                postTutorialNaming = automaticNaming;
                var back = next.window.Find("Back");
                var label = back ? back.GetComponentInChildren<TMP_Text>(true) : null;
                if (label) label.text = automaticNaming ? "Later" : "Back";
                nameInput.SetTextWithoutNotify(Engine.State.storeName ?? "");
            }
            RefreshDialog();RefreshHTMLPresentation();RefreshAchievements();
            if((route=="Prestige"||route=="Offline")&&next.scroll)
            {
                next.scroll.StopMovement();
                Canvas.ForceUpdateCanvases();
                next.scroll.verticalNormalizedPosition=1;
            }
            motion.Enter(next.window,0,20,.33f,.96f);motion.Backdrop(next.root.GetComponent<Image>());
            if(next.scroll)motion.Content((RectTransform)next.scroll.transform);
            if(route=="CardDetail")motion.Enter(images["full-art"].rectTransform,0,0,.45f,.96f,.3f);
            if(route=="DrawReveal")StartReveal();
        }
        void UpdateDialogLayers()
        {
            // Keep the parent's live view and scroll state underneath its child.
            // CanvasGroup blocks mouse, touch, scroll and keyboard interaction with covered views.
            for(int i=0;i<stack.Count;i++)
                stack[i].group.interactable=stack[i].group.blocksRaycasts=i==stack.Count-1;
            motion.dialogOpen=stack.Count>0;driver.Session.GameplayInputEnabled=stack.Count==0;
        }
        void CloseAll(bool keepCourierFlight = false){CancelOfflineAd();if(bazaarPatron&&stack.Exists(v=>v.route==ClassicBazaarPatron.Route))bazaarPatron.CloseVisit();if(dailyLogin&&stack.Exists(v=>v.route==ClassicDailyLogin.Route))dailyLogin.Interrupt();if(rocketCourier)rocketCourier.Interrupt(keepCourierFlight);if(grandFinale)grandFinale.StopIntro();closing=false;motion.SettleFlip();foreach(var v in stack){motion.ResetView(v.root.transform);v.root.SetActive(false);v.group.alpha=1;}stack.Clear();dialogFocus.Clear();motion.dialogOpen=false;}
        static bool IsAccountRoute(string route) => route == "Account" || route == "Welcome" || route == "AccountCompare" || route == "Handoff" || route == "SignOut" || route == "Promote" || route == "RecoveryConfirm";
        public void InvalidateQuotes() { lastRevision = ""; batch = null; prestige = null; five = null; one = null; Refresh(); }
        public void ShowRecovery(string message)
        {
            if (recoveryMessage) recoveryMessage.text = message;
            if (CurrentDialog != "SaveRecovery")
            {
                CloseAll();
                var view = dialogs.First(v => v.route == "SaveRecovery");
                stack.Add(view); view.root.transform.SetAsLastSibling(); view.root.SetActive(true); view.group.alpha = 1;
                view.group.interactable = view.group.blocksRaycasts = true;
            }
            motion.dialogOpen = true;
            if (driver.Session != null) driver.Session.GameplayInputEnabled = false;
        }
        public void ReturnFromRecovery()
        {
            CloseAll();
            UpdateDialogLayers();
            Refresh();
        }
        public void Close()
        {
            if (!driver.Initialized || !driver.Session.CanMutate) return;
            if(closing||stack.Count==0)return;
            if(CurrentDialog=="SaveRecovery"||CurrentDialog=="RecoveryExit")return;
            if (IsPostTutorialNamingOpen && !Command(e => e.DeferStoreName())) return;
            if(CurrentDialog=="Offline"&&Engine.State.offline.pending&&!Command(e=>e.DismissOffline()))return;
            if(CurrentDialog=="Offline")CancelOfflineAd();
            if(CurrentDialog==ClassicBazaarPatron.Route&&bazaarPatron)bazaarPatron.CloseVisit();
            if(CurrentDialog==ClassicDailyLogin.Route&&dailyLogin)dailyLogin.Interrupt();
            if(CurrentDialog==ClassicRocketCourier.Route&&rocketCourier)rocketCourier.Interrupt();
            if(CurrentDialog==ClassicGrandFinale.IntroRoute&&grandFinale&&!grandFinale.CloseIntro())return;
            var top=stack[stack.Count-1];
            if(top.route=="DrawReveal")
            {
                if(!Command(e=>e.DismissReveal(e.State.reveal.operationId)))return;
                motion.SettleFlip();
                motion.ResetView(top.root.transform);
                FinishClose(top);
                return;
            }
            closing=true;top.group.interactable=false;
            motion.Backdrop(top.root.GetComponent<Image>(),true);
            motion.Exit(top.window,()=>FinishClose(top));
        }
        void FinishClose(ClassicView view)
        {
            if (!this) return;
            view.root.SetActive(false);
            stack.Remove(view);
            closing = false;
            UpdateDialogLayers();
            if (stack.Count > 0) RefreshDialog();
            RestoreDialogFocus(view);
        }
        void Search(string value){search=value;page=0;RefreshCatalogue();}
        void Tap()
        {
            if (!initialized || !driver.Initialized || !driver.Session.CanMutate) return;
            if(stack.Count>0)return;var beforeTap=Engine.State.cash;if(!driver.TapGameplaySurface())return;RecordAcceptedTap(Engine.State.cash-beforeTap);
            if(audioFeedback)audioFeedback.Feedback("tap");
            var origin=tapTarget.LastTapWorldPosition??tapTarget.transform.position;
            motion.Burst(origin,0,7);motion.Coins(origin,texts["cash"].rectTransform);motion.Pulse(texts["cash"].rectTransform);motion.Pulse(motion.tapHint);
            if(festivalFeel)festivalFeel.Tap(origin,Cash(Engine.State.cash-beforeTap));
        }
        internal void PlayHelpingHandsTap(Vector3 origin) => motion.HandTap(origin, texts["cash"].rectTransform);

        public void Handle(string action,string arg)
        {
            if (festivalFeel && festivalFeel.PrestigeAnimating)
            {
                if (action == ClassicPrestigeCinematic.SkipAction) festivalFeel.SkipPrestige();
                return;
            }
            if (application)
            {
                if (action == "Retry") { application.Retry(); return; }
                if (action == "Account" || action == "Navigate" && IsAccountRoute(arg)) return;
                if (action == "RecoveryExit") { GameView.BackgroundTask(); return; }
            }
            if(!initialized||closing)return;
            if (!driver.Session.CanMutate) return;
            string revision=Engine.State.commandRevision.digits;
            switch(action)
            {
                case "TutorialObjective":OpenHomeGoal();break;
                case "HomeGoalShortcut":OpenHomeGoal(shortcut: true);break;
                case "DeveloperReset":
                    if(CurrentDialog=="DeveloperReset" && driver.ResetDevelopmentGame())
                    {
                        acceptedTaps.Clear();quantity=tapQuantity=int.MaxValue;
                        InvalidateQuotes();CloseAll();SetTab("Home");
                    }
                    break;
                case "AdPrivacyOptions":offlineAds.PrivacyOptions();break;
                case "OpenPrivacyPolicy":
                    Application.OpenURL("https://devpatel0910.github.io/rocket-raja-privacy/");
                    break;
                case "BuyShopCash":if(Command(e=>e.BuyShopCash()))Notice("24 hours of cash collected");break;
                case "BuyShopProfit":if(Command(e=>e.BuyShopProfit()))Notice("Double profits active for 24 hours");break;
                case "Tab":SetTab(CurrentTab==arg?"Home":arg);if(audioFeedback)audioFeedback.Feedback("navigate");break;
                case "Navigate":{if(arg=="Exact")exactSelection="overview";string previous=CurrentDialog;Open(arg);if(audioFeedback&&previous!=CurrentDialog)audioFeedback.Feedback("open");break;}
                case "Exact":exactSelection=arg;Open("Exact");break;
                case "Close":if(audioFeedback&&stack.Count>0)audioFeedback.Feedback("close");Close();break;
                case "Card":if(int.TryParse(arg,out selectedCard)&&!Engine.State.cardLevels[selectedCard].IsZero)Open("CardDetail");break;
                case "Quantity":if(arg=="tap")tapQuantity=Quantities[(Array.IndexOf(Quantities,tapQuantity)+1)%4];else quantity=Quantities[(Array.IndexOf(Quantities,quantity)+1)%4];Refresh();break;
                case "BuyLevels":BuyLevels(int.Parse(arg));break;
                case "BuyUpgrade":if(Command(e=>e.BuyUpgrade(arg))){Notice("Upgrade purchased");var target=CurrentDialog=="Upgrades"?dialogs.First(d=>d.route=="Upgrades").window:texts["upgrade-count"].rectTransform;motion.Success(target);if(festivalFeel)festivalFeel.Ring(target.position);}break;
                case "ClaimAchievement":
                {
                    var source = achievementRows.FirstOrDefault(r => r.id == arg);
                    var origin = source != null ? source.claim.transform.position : transform.position;
                    if (Command(e => e.ClaimAchievement(arg)))
                    {
                        if (achievementSummary) motion.Success(achievementSummary.rectTransform);
                        if (festivalFeel) festivalFeel.Reward(origin);
                        TryOpenPostTutorialNaming(afterAchievement: true);
                    }
                    break;
                }
                case "BuyAll":batch=Engine.QuoteBuyAll();if(batch.Ids.Count>0&&Command(e=>e.CommitBuyAll(batch))){Notice(batch.Ids.Count+" upgrades purchased");motion.Success(texts["upgrade-count"].rectTransform,0,22);}break;
                case "ReviewBatch":batch=Engine.QuoteBuyAll(new UpgradeScope{search=search});Open("BuyAll");break;
                case "RefreshBatch":batch=Engine.QuoteBuyAll(new UpgradeScope{search=search});break;
                case "ConfirmBatch":if(batch!=null&&Command(e=>e.CommitBuyAll(batch))){Close();Notice("Reviewed upgrades purchased");motion.Success(texts["upgrade-count"].rectTransform,0,22);}break;
                case "ActivateSkill":{int target=string.IsNullOrEmpty(arg)?skill:int.Parse(arg);if(target>=0&&target<3&&SkillState(target)=="READY"&&Command(e=>e.ActivateSkill(target))){Notice(SkillNames[target]+" activated");motion.Success(homeSkillImages[target].rectTransform,1,22);if(festivalFeel)festivalFeel.Skill(target);}}break;
                case "Draw":Draw(int.Parse(arg));break;
                case "ContinueReveal":ContinueReveal();break;
                case "Prestige":ConfirmPrestige();break;
                case "Setting":Command(e=>e.ToggleSetting(arg));break;
                case "Rename":if(Command(e=>e.SetStoreName(nameInput.text))){Close();Notice("Shop name updated");}break;
                case "Offline":Close();break;
                case "OfflineAd":WatchOfflineAd();break;
                case ParcelAdAction:WatchDailyAd(DailyAdReward.Parcel);break;
                case TalentAdAction:WatchDailyAd(DailyAdReward.Talent);break;
                case "PatronReview":Open(ClassicBazaarPatron.Route);break;
                case "DailyLoginOpen":Open(ClassicDailyLogin.Route);break;
                case "LeaderboardOpen":if(leaderboards)leaderboards.Open(arg);break;
                case "LeaderboardName":if(leaderboards)leaderboards.OpenNaming();break;
                case "LeaderboardRetry":if(leaderboards)leaderboards.Retry();break;
                case "DailyLoginSelect":if(dailyLogin&&int.TryParse(arg,out int day))dailyLogin.Select(day);break;
                case "DailyLoginClaim":if(dailyLogin&&Enum.TryParse(arg,out DailyLoginMode mode))dailyLogin.Claim(mode);break;
                case "PatronWatch":if(bazaarPatron)bazaarPatron.AcceptOffer();break;
                case "PatronDetails":if(bazaarPatron)bazaarPatron.ToggleDetails();break;
                case "CourierReview":Open(ClassicRocketCourier.Route);break;
                case "CourierClaim":if(rocketCourier)rocketCourier.AcceptOffer();break;
                case "FinalePlayback":if(grandFinale)grandFinale.TogglePlayback();break;
                case "Page":page=Math.Max(0,page+(arg=="next"?1:-1));RefreshCatalogue();break;
                case "Filter":if(arg=="view")view=view=="Available"?"Upcoming":view=="Upcoming"?"Owned":view=="Owned"?"Full":"Available";else category=category=="All"?"Products":category=="Products"?"Tapping":category=="Tapping"?"Skills":category=="Skills"?"Shop":"All";page=0;RefreshCatalogue();break;
                case "Purchase": OpenKajuPack(arg); break;
                case "PurchaseResult":
                    if (isolatedPreview) PurchaseOutcome(arg);
                    else if (arg == "delivered") ConfirmGooglePlayPurchase();
                    break;
                case "Retry":if(driver.RetrySaving()){ReturnFromRecovery();Notice("Saving recovered");}else ErrorNotice(driver.RecoveryNotice??"Still unavailable. Your saved progress is retained.");break;
                case "Account":break;
                case "RecoveryExit":CloseAll();Open("RecoveryExit");break;
            }
            if(audioFeedback && revision!=Engine.State.commandRevision.digits)
            {
                string cue=action=="Prestige"?"prestige":action=="ActivateSkill"?"skill":action=="ClaimAchievement"?"reward":action=="Setting"?"click":action=="Draw"||action=="ContinueReveal"&&CurrentDialog=="DrawReveal"?"reveal":action=="BuyLevels"||action=="BuyUpgrade"||action=="BuyAll"||action=="ConfirmBatch"?"purchase":null;
                if(cue!=null)audioFeedback.Feedback(cue);
            }
            Refresh();
        }
        void Draw(int count)
        {
            if(count==5)
            {
                if(five==null||!Engine.CanCommitDrawFive(five))five=Engine.QuoteDrawFive();
                if(five==null){ErrorNotice("Not enough resources, or a saved card result is still pending.");return;}
                if(!Command(e=>e.DrawFive(five)))return;
                five=null;
            }
            else
            {
                bool credit=!Engine.State.freeCredits.IsZero;
                if(one==null||one.UseCredit!=credit||!Engine.CanCommitDraw(one))one=Engine.QuoteDraw(credit);
                if(one==null){ErrorNotice("Not enough resources, or a saved card result is still pending.");return;}
                if(!Command(e=>e.Draw(one)))return;
                one=null;
            }
            Open("DrawReveal");
        }
        void StartReveal()
        {
            revealContinue.interactable=false;motion.ResetView(revealResult.transform);revealResult.SetActive(true);var resultGroup=revealResult.GetComponent<CanvasGroup>();resultGroup.alpha=0;resultGroup.interactable=resultGroup.blocksRaycasts=false;RefreshDialog();
            if(motion.revealGlowImage&&Engine.Data.TryCard(Engine.State.reveal.cardId,out int cardIndex))motion.revealGlowImage.color=(int)Engine.Data.Cards[cardIndex].tier==2?new Color32(237,186,75,255):(int)Engine.Data.Cards[cardIndex].tier==1?new Color32(201,121,173,255):new Color32(98,158,180,255);
            motion.Reveal(revealCard,revealFront,revealBack,()=>{revealContinue.interactable=true;resultGroup.alpha=1;motion.Enter((RectTransform)revealResult.transform,0,7,.25f);if(Engine.Data.TryCard(Engine.State.reveal.cardId,out int i)){motion.Burst(revealCard,(int)Engine.Data.Cards[i].tier,22);if(festivalFeel)festivalFeel.Ring(revealCard.position,96,(int)Engine.Data.Cards[i].tier);}});
        }
        void ContinueReveal()
        {
            if(!revealContinue.interactable)return;var r=Engine.State.reveal;
            if(r.batch!=null&&r.batchIndex+1<r.batch.Length){if(Command(e=>e.AdvanceClassicReveal(r.operationId)))StartReveal();}else Close();
        }
        void PurchaseOutcome(string result)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!isolatedPreview||!driver.IsDisposableGuest||CurrentDialog!="Purchase"){ErrorNotice("Store purchases are not available yet.");return;}
            if(!Engine.State.HasDevelopmentShop&&!Command(e=>e.EnableDevelopmentShop(DevelopmentShopState.Namespace)))return;
            string id=Engine.State.developmentShop.status=="pending"?Engine.State.developmentShop.operationId:null;
            if(id==null&&!Command(e=>{id=e.BeginDevelopmentPurchase(e.Data.Packs[pack].id);return id!=null;}))return;
            if(result=="pending"){Close();Notice("Development purchase pending. No currency granted.");return;}
            var outcome=result=="delivered"?DevelopmentPurchaseOutcome.Delivered:result=="cancelled"?DevelopmentPurchaseOutcome.Cancelled:DevelopmentPurchaseOutcome.Failed;
            if(Command(e=>e.ResolveDevelopmentPurchase(id,outcome))){Close();Notice("Development purchase "+result+". No real payment.");if(result=="delivered")motion.Success((RectTransform)texts["shop-kk"].transform.parent,0,22);}
#else
            ErrorNotice("Store verification is unavailable in this importer scene.");
#endif
        }
        void AccountAction(string action) { } // Removed serialized preview action.
    }
}
