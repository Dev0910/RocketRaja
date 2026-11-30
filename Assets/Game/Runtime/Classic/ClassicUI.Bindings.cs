using System;
using System.Linq;
using RocketRaja.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicUI
    {
        public void Refresh()
        {
            if(Engine==null)return;var e=Engine;var s=e.State;bool can=driver.Session.CanMutate;
            if(adPrivacyRow)adPrivacyRow.SetActive(offlineAds.PrivacyOptionsRequired);
            motion.reduced=s.reducedMotion;
            if(progression)progression.Refresh();
            Text("cash",Cash(s.cash));Text("shop-name",DisplayStoreName(s.storeName));
            Text("home-income",Cash(s.activeUntil[0]>s.now?e.NormalIncome()*e.PreviewSkill(0).power:e.NormalIncome()));Text("home-tap",Cash(e.TapPayout()));
            if(grandFinale && e.CanLightGrandFinale)Text("home-goal",ClassicGrandFinale.LightAction);
            else if(!e.TutorialActive)Text("home-goal",HomeProductGoalCopy());
            Text("product-total","Automatic sales · "+Cash(e.NormalIncome())+"/s");Text("quantity",quantity==int.MaxValue?"Buy Max":"Buy ×"+quantity);Text("tap-quantity",tapQuantity==int.MaxValue?"Buy Max":"Buy ×"+tapQuantity);
            var tapQuote=e.LevelQuote(-1,LevelQuantity(-1));
            Text("tap-row-title","Salesmanship  ·  Level "+s.tapLevel);Text("tap-row-income",Cash(e.TapPayout())+" per tap");Text("tap-row-cost",s.tapLevel>=Catalog.MaxLevel?"Max level":Cash(tapQuote.cost)+"\nBuy ×"+Math.Max(1,tapQuote.quantity));Enable("BuyLevels","-1",can&&tapQuote.affordable);
            Text("prestige-perks","Products ×"+ProgressionNumbers.FameMultiplier(s.fame)+" · taps ×"+ProgressionNumbers.TapFameMultiplier(s.fame));
            for(int i=0;i<8;i++)
            {
                var row=products[i];var q=e.LevelQuote(i,LevelQuantity(i));int n=s.products[i];row.name.text=e.Data.Products[i].name;row.level.text="Lvl : "+n;row.income.text=Cash(e.ProductIncome(i))+"/s";
                row.cost.text=n>=Catalog.MaxLevel?"Max level":!e.ProductAvailable(i)?"Own\n"+e.Data.Products[i-1].name:Cash(q.cost)+"\n"+(n==0?"Stock shelf":"Upgrade ×"+Math.Max(1,q.quantity));row.buy.interactable=can&&q.affordable;
                SetButtonSkin(row.buy,row.buy.interactable);
                motion.Fill(row.progress,MilestoneProgress(n));shelfProducts[i].SetActive(n>0);
            }
            for(int i=0;i<3;i++)
            {
                string state=SkillState(i);Text("home-skill-"+i,state=="READY"?"READY":state=="LOCKED"?"VIEW UNLOCK":state=="ACTIVE"?"ACTIVE · "+TimeLabel(s.activeUntil[i]-s.now):"WAIT · "+TimeLabel(s.readyAt[i]-s.now));
                var artwork=homeSkillImages[i];
                artwork.sprite=e.SkillOwned(i)?skillArt[i]:lockArt;
                bool hasClock=Array.Exists(skillClocks,clock=>clock.ring&&clock.artwork==artwork);
                motion.skillGlows[i].gameObject.SetActive(!hasClock&&(state=="READY"||state=="ACTIVE"));
                motion.SkillState(i,state);Text("skills-state-"+i,state);
            }
            Text("legacy-kk",Count(s.kajuKatli)+(legacyCurrencyIcon?"":" KK"));Text("shop-kk",Count(s.kajuKatli)+" KK");
            RefreshShopOffers();
            RefreshDailyAd();
            if(dailyLogin)dailyLogin.RefreshEntry();
            for(int tier=0;tier<3;tier++)
            {
                var rarity=(CardTier)tier;int total=e.Data.TierCount(rarity),discovered=0;
                for(int i=0;i<total;i++)if(!s.cardLevels[e.Data.CardInTier(rarity,i)].IsZero)discovered++;
                Text("discovered-"+tier,discovered+" / "+total+" discovered");
            }
            Text("draw-one","1× pull\n"+(!s.freeCredits.IsZero?"1 free pull":"100 KK"));Text("draw-five","5× pull\n"+(s.freeCredits.Value>=4?"4 free pulls":"400 KK"));
            Enable("Draw","1",can&&e.CanDraw(!s.freeCredits.IsZero));Enable("Draw","5",can&&e.CanDrawFive(s.freeCredits.Value>=4));
            Text("legacy-state",s.requiresDrawReconciliation?"Backup recovered · Draws need reward recovery.":"");
            for(int i=0;i<cards.Length;i++)
            {
                bool owned=!s.cardLevels[i].IsZero;
                cards[i].level.text=owned?"Lvl "+Count(s.cardLevels[i]):"LOCKED";
                var badge=cards[i].level.transform.parent as RectTransform;
                if(badge)
                {
                    float edge=owned&&cards[i].level.text.Length>7?.08f:.28f;
                    if(!Mathf.Approximately(badge.anchorMin.x,edge)||!Mathf.Approximately(badge.anchorMax.x,1-edge))
                    {badge.anchorMin=new Vector2(edge,badge.anchorMin.y);badge.anchorMax=new Vector2(1-edge,badge.anchorMax.y);}
                }
                cards[i].button.interactable=owned;
                // Dim the artwork through its existing grayscale material, not the
                // whole card: reducing the group alpha also washes out its labels.
                cards[i].group.alpha=1;
                cards[i].art.color=Color.white;
                cards[i].art.material=cards[i].frame.material=owned?null:undiscoveredMaterial;
            }
            Text("shop-status",s.HasDevelopmentShop?(s.developmentShop.status=="pending"?"Purchase pending — return to its pack to check the outcome.":s.developmentShop.status=="failed"?"Purchase could not be verified. No KK was granted.":s.developmentShop.status=="cancelled"?"Purchase cancelled. Nothing was charged.":s.developmentShop.status=="delivered"?"Development purchase delivered.":""):"");
            if (!isolatedPreview) RefreshGooglePlayPacks();
            if(lastRevision!=s.commandRevision.digits)
            {
                lastRevision=s.commandRevision.digits;var eligible=e.Data.Upgrades.Where(u=>e.Eligible(u.id)).OrderBy(u=>e.UpgradeCost(u.id)).ThenBy(u=>u.id,StringComparer.Ordinal).Take(10).ToArray();
                BindUpgrades(nextUpgrades,eligible);Text("upgrade-count",s.upgrades.Count+" / "+e.Data.Upgrades.Count);
                Text("upgrade-empty",eligible.Length==0?"All upgrades purchased this run.":"");RefreshCatalogue();
            }
            RefreshUpgradeAvailability(nextUpgrades, showReadyStatus:false, can);
            RefreshUpgradeAvailability(catalogueRows, showReadyStatus:true, can);
            Enable("BuyAll","",can&&e.Data.Upgrades.Any(u=>e.Eligible(u.id)&&e.UpgradeCost(u.id)<=s.cash));RefreshDialog();RefreshHTMLPresentation();RefreshAchievements();
        }
        void RefreshUpgradeAvailability(ClassicUpgradeRow[] rows,bool showReadyStatus,bool can)
        {
            var e=Engine;
            foreach(var row in rows)if(row.root.activeSelf&&e.Data.TryUpgrade(row.control.parameter,out _))
            {
                bool eligible=e.Eligible(row.control.parameter),affordable=eligible&&e.UpgradeCost(row.control.parameter)<=e.State.cash;
                row.buy.interactable=can&&affordable;
                if(eligible)
                {
                    string status=!can?"Unavailable":affordable&&showReadyStatus?"Ready to buy":"";
                    string copy=row.copy.text;int line=copy.LastIndexOf('\n');
                    if(status.Length==0)
                    {
                        if(line>=0)row.copy.text=copy.Substring(0,line);
                    }
                    else if(line<0)row.copy.text=copy+"\n"+status;
                    else if(copy.Length-line-1!=status.Length||string.CompareOrdinal(copy,line+1,status,0,status.Length)!=0)
                        row.copy.text=copy.Substring(0,line+1)+status;
                }
                SetButtonSkin(row.buy,row.buy.interactable);
            }
        }
        static string TimeLabel(double value)=>TimeSpan.FromSeconds(Math.Max(0,value)).ToString(@"mm\:ss");
        int HomeProductGoalIndex()
        {
            var e=Engine;var levels=e.State.products;
            for(int i=0;i<levels.Length;i++)if(levels[i]==0&&e.ProductAvailable(i))return i;
            int target=-1,gap=int.MaxValue;
            for(int i=0;i<levels.Length;i++)if(levels[i]>0&&levels[i]<Catalog.MaxLevel)
            {
                int next=NextMilestone(levels[i]);int remaining=next-levels[i];
                if(next>levels[i]&&remaining<gap){target=i;gap=remaining;}
            }
            return target;
        }
        string HomeProductGoalCopy()
        {
            int target=HomeProductGoalIndex();if(target<0)return "Review products at max level";
            var e=Engine;string name=e.Data.Products[target].name;int level=e.State.products[target];
            return level==0?"Stock "+name+" · "+Cash(e.LevelQuote(target,1).cost):name+" · next Lvl "+NextMilestone(level);
        }
        void OpenHomeProductGoal()
        {
            int target = HomeProductGoalIndex();
            SetTab("Products");
            if (target >= 0 && products[target].buy)
                RevealInScroll(panels.First(panel => panel.route == "Products").scroll, (RectTransform)products[target].buy.transform.parent);
        }
        internal static void RevealInScroll(ScrollRect scroll, RectTransform target)
        {
            if (!target || !scroll || !scroll.content || !scroll.viewport) return;
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content, target);
            float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            if (overflow > 0)
                scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((scroll.content.rect.yMax - bounds.center.y - scroll.viewport.rect.height * .5f) / overflow);
            scroll.StopMovement();
        }
        void OpenHomeGoal(bool shortcut = false)
        {
            if (CurrentTab != "Home" || CurrentDialog != "") return;
            if (grandFinale && Engine.CanLightGrandFinale)
            {
                if (shortcut)
                {
                    var goal = texts["home-goal"].GetComponentInParent<Button>();
                    if (goal) motion.Pulse((RectTransform)goal.transform);
                    return;
                }
                if (!Command(e => e.LightGrandFinale())) return;
                if (festivalFeel) festivalFeel.Finale();
                if (audioFeedback) audioFeedback.Feedback("reward");
                return;
            }
            if (tutorial && tutorial.Active) tutorial.GoToGoal();
            else OpenHomeProductGoal();
        }
        string SkillState(int i)=>!Engine.SkillOwned(i)?"LOCKED":Engine.State.activeUntil[i]>Engine.State.now?"ACTIVE":Engine.State.readyAt[i]>Engine.State.now?"COOLDOWN":"READY";
        static int NextMilestone(int level)=>EconomyBalance.NextMilestone(level);
        static float MilestoneProgress(int level){if(level>=100000)return 1;int previous=EconomyBalance.PreviousMilestone(level);return (float)(level-previous)/(NextMilestone(level)-previous);}
        void BindUpgrades(ClassicUpgradeRow[] rows,CashUpgrade[] upgrades)
        {
            for(int i=0;i<rows.Length;i++)
            {
                var row=rows[i];row.root.SetActive(i<upgrades.Length);if(i>=upgrades.Length)continue;var u=upgrades[i];row.control.parameter=u.id;row.title.text=u.name;bool owned=Engine.State.upgrades.Contains(u.id);
                if(row.artwork&&upgradeTypeIcons.Length>(int)u.effect)row.artwork.sprite=upgradeTypeIcons[(int)u.effect];
                row.copy.text=RedesignUpgradeRow.Effect(u,Engine.Data)+"\n"+(owned?"Owned this run":Engine.Eligible(u.id)?"Available":RedesignUpgradeRow.Requirements(u,Engine.Data));row.cost.text=owned?"Purchased":Cash(Engine.UpgradeCost(u.id))+"\nBuy upgrade";
                row.buy.interactable=!owned&&driver.Session.CanMutate&&Engine.Eligible(u.id)&&Engine.UpgradeCost(u.id)<=Engine.State.cash;SetButtonSkin(row.buy,row.buy.interactable);
            }
        }
        void RefreshCatalogue()
        {
            if(Engine==null)return;var list=Engine.Data.Upgrades.Where(u=>
                (category=="All"||UpgradeScope.MatchesCategory(u,(UpgradeCategory)Enum.Parse(typeof(UpgradeCategory),category)))&&
                (string.IsNullOrEmpty(search)||(u.id+" "+u.name+" "+u.effectText).IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0)&&
                (view=="Full"||view=="Owned"&&Engine.State.upgrades.Contains(u.id)||view=="Available"&&Engine.Eligible(u.id)||view=="Upcoming"&&!Engine.State.upgrades.Contains(u.id)&&!Engine.Eligible(u.id))).ToArray();
            int pages=Math.Max(1,(list.Length+19)/20);page=Math.Min(page,pages-1);BindUpgrades(catalogueRows,list.Skip(page*20).Take(20).ToArray());
            Text("catalogue-count",list.Length+" matching · "+category+" / "+view);Text("catalogue-page",(page+1)+" / "+pages);Text("catalogue-view",view);Text("catalogue-category",category);
            string empty="";
            if(list.Length==0)
            {
                if(view=="Upcoming"&&category=="All"&&string.IsNullOrEmpty(search))
                    empty=Engine.State.upgrades.Count>=Engine.Data.Upgrades.Count?"All upgrades are purchased this run.":"No locked upgrades. Unowned upgrades are available for cash.";
                else empty="No upgrades match. Try a different filter or search.";
            }
            Text("catalogue-empty",empty);Enable("Page","previous",page>0);Enable("Page","next",page+1<pages);
        }
        void RefreshDialog()
        {
            if(stack.Count==0||Engine==null)return;var e=Engine;var s=e.State;
            if(CurrentDialog=="CardDetail")
            {
                int tier=(int)e.Data.Cards[selectedCard].tier;Color ink=tier==2?new Color32(154,39,57,255):tier==1?new Color32(116,39,70,255):new Color32(22,75,112,255);
                texts["full-name"].color=texts["full-rarity"].color=texts["full-flavor"].color=ink;texts["full-level"].transform.parent.GetComponent<UnityEngine.UI.Image>().color=ink;
            }
            switch(CurrentDialog)
            {
                case "ProductDetail":
                    if(images.TryGetValue("product-next-art",out var nextArt)){RefreshProductLook(e,nextArt);break;}
                    var p=e.Data.Products[product];int level=s.products[product],next=NextMilestone(level);Text("product-title",p.name);Text("product-detail-name",p.name);Text("product-detail-level","Lvl : "+level);
                    int look=e.ProductAppearance(product);
                    string display=RedesignProductArt.Label(look);
                    if(look>=0&&look+1<RedesignEngine.ProductAppearanceCount)
                        display+=" · Next look at Lv "+RedesignEngine.ProductAppearanceLevel(look+1);
                    Text("product-subtitle",display);Picture("product-detail-art",progression?progression.ProductSprite(product):productArt[product]);
                    bool atCap=level>=Catalog.MaxLevel;
                    Text("product-earnings","Earns "+Cash(e.ProductIncome(product))+" / second");Text("product-milestone",atCap?"All level milestones reached":"Lvl "+next+" · profit ×"+EconomyBalance.MilestoneReward(next));Text("product-progress-label",atCap?"Maximum level":"Lvl "+next);motion.Fill(images["product-progress"],MilestoneProgress(level));
                    Text("product-milestone-reward",atCap?"Fully levelled":"Milestone reward");
                    Text("product-milestone-copy",atCap?"All automatic level bonuses are active.":"Milestones apply automatically. Buy cash upgrades for boosts, then use Max to level up.");
                    int minimum=s.products.Min(), synergy=EconomyBalance.NextSynergy(minimum);
                    Text("synergy-title",synergy==0?"Synergy complete":"Next synergy bonus");
                    Text("synergy-progress-label",synergy==0?"Complete":s.products.Count(n=>n>=synergy)+"/8 products at Lvl "+synergy);
                    motion.Fill(images["synergy-progress"],synergy==0?1:(float)s.products.Count(n=>n>=synergy)/8);
                    Text("synergy-reward","All products: ×"+EconomyBalance.SynergyMultiplier(minimum)+(synergy==0?"":" → another ×2"));
                    Text("synergy-copy",synergy==0?"All synergy milestones reached.":string.Join(", ",Enumerable.Range(0,8).Where(i=>s.products[i]<synergy).Select(i=>e.Data.Products[i].name+" ("+s.products[i]+")")));
                    break;
                case "TapTraining":var q=e.PreviewLevels(-1,LevelQuantity(-1));Text("tap-detail","Level "+q.beforeLevel+" → "+q.afterLevel+"\nPer tap "+Cash(q.tapBefore)+" → "+Cash(q.tapAfter)+"\n"+(q.nextMilestone==0?"All milestones reached":"Next: Lvl "+q.nextMilestone+" · ×"+EconomyBalance.MilestoneReward(q.nextMilestone)));Text("tap-buy",s.tapLevel>=Catalog.MaxLevel?"Max level":Cash(q.quote.cost)+" · Train ×"+Math.Max(1,q.quote.quantity));Enable("BuyLevels","-1",driver.Session.CanMutate&&q.quote.affordable);break;
                case "SkillDetail":var sk=e.PreviewSkill(skill);Text("skill-title",SkillNames[skill]);Picture("skill-art",skillArt[skill]);Text("skill-state",SkillState(skill));Text("skill-copy",skill==0?UpgradeEffectCopy.Multiplier(sk.power)+" automatic sales for "+UpgradeEffectCopy.Whole(sk.duration)+"s. Manual and Helping Hands taps receive +25%.":skill==1?UpgradeEffectCopy.Whole(sk.power)+" automatic taps each second for "+UpgradeEffectCopy.Whole(sk.duration)+"s.":"Pays "+Cash(sk.orderPayout)+" immediately ("+UpgradeEffectCopy.Whole(sk.power)+" seconds of normal sales).");Text("skill-timing","Cooldown · "+UpgradeEffectCopy.Whole(sk.cooldown)+" seconds\nNormal sales are the base for tap links and Bulk Order.");Text("skill-activate",SkillState(skill)=="READY"?"Activate "+SkillNames[skill]:SkillState(skill));Enable("ActivateSkill","",driver.Session.CanMutate&&SkillState(skill)=="READY");break;
                case "CardDetail":var c=e.Data.Cards[selectedCard];int tier=(int)c.tier;Picture("full-outer",outerFrames[tier]);Picture("full-inner",innerFrames[tier]);Picture("full-art",cardArt[selectedCard]);Text("full-name",c.name);Text("full-level","Lvl "+Count(s.cardLevels[selectedCard]));Text("full-rarity","· "+c.tier.ToString().ToUpperInvariant()+" ·");Text("full-benefit",RedesignCardCopy.Effect(c,s.cardLevels[selectedCard]));Text("full-flavor",c.effect==CardEffect.ProductProfit?"A brighter display. A busier shop.":c.effect==CardEffect.ProductCost?"Stock up wisely. Grow your shop.":"A little talent. A brighter festival.");break;
                case "DrawReveal":
                {
                    var r = s.reveal;
                    if (!e.Data.TryCard(r.cardId, out int ci)) break;
                    var card = e.Data.Cards[ci];
                    Text("reveal-progress", r.batch != null && r.batch.Length > 0 ? "Card " + (r.batchIndex + 1) + " / " + r.batch.Length : "Your card awaits");
                    ClassicTalentNameplates.PlaceOnMini(texts["reveal-name"], card.tier);
                    Text("reveal-name", card.name);
                    Text("reveal-level", "Lvl " + Count(r.after));
                    Text("reveal-rarity", card.tier.ToString());
                    Picture("reveal-frame", miniFrames[(int)card.tier]);
                    Picture("reveal-art", cardArt[ci]);
                    Text("reveal-result", r.before.IsZero ? "New card discovered!" : "Level " + Count(r.before) + " → " + Count(r.after));
                    Text("reveal-effect", RedesignCardCopy.Effect(card, r.after));
                    Text("reveal-continue", r.batch != null && r.batchIndex + 1 < r.batch.Length ? "Next card" : "Continue");
                    break;
                }
                case "Prestige":
                    RefreshPrestige(e);
                    break;
                case "Settings":Text("setting-music",s.music?"ON":"OFF");Text("setting-sound",s.sound?"ON":"OFF");Text("setting-motion",s.reducedMotion?"ON":"OFF");break;
                case "Offline":RefreshOffline();break;
                case ClassicBazaarPatron.Route:if(bazaarPatron)bazaarPatron.RefreshOffer();break;
                case ClassicDailyLogin.Route:if(dailyLogin)dailyLogin.RefreshCalendar();break;
                case ClassicRocketCourier.Route:if(rocketCourier)rocketCourier.RefreshOffer();break;
                case "Statistics":Text("stats-run","Earned this run: "+Cash(s.eligibleEarnings)+"\nNormal sales: "+Cash(e.NormalIncome())+" /s\nManual taps: "+Count(s.manualTaps)+"\nTap payout: "+Cash(e.TapPayout())+"\nOwned upgrades: "+s.upgrades.Count+" / 1,000");Text("stats-lifetime","Prestiges: "+Count(s.completedPrestiges)+"\nDiscovered upgrades: "+s.UniqueCount+" / 1,000\nTalent cards: "+s.cardLevels.Count(n=>!n.IsZero)+" / 28\nLifetime earnings: "+Cash(s.lifetimeEarnings));break;
                case "Purchase": RefreshKajuPack(); break;
                case "BuyAll":Text("batch-copy",batch==null?"No quote available":batch.Ids.Count+" upgrades · "+Cash(batch.Cost)+"\n"+string.Join("\n",batch.Ids.Select(id=>e.Data.Upgrades.First(u=>u.id==id).name)));Enable("ConfirmBatch","",batch!=null&&e.CanCommitBuyAll(batch));break;
            }
        }

        void RefreshProductLook(RedesignEngine engine, UnityEngine.UI.Image nextArt)
        {
            var levels = engine.State.products;
            int level = levels[product];
            int nextLook = engine.ProductAppearance(product) + 1;
            bool hasNext = nextLook < RedesignEngine.ProductAppearanceCount;
            bool locked = level == 0 && !engine.ProductAvailable(product);
            Text("product-title", engine.Data.Products[product].name);
            Text("product-detail-level", locked ? "Locked" : level == 0 ? "Not stocked" : "Now · Lv " + level);
            Text("product-earnings", Cash(engine.ProductIncome(product)) + " / sec");
            var currentArt = images["product-detail-art"];
            currentArt.sprite = locked ? lockArt : progression ? progression.ProductSprite(product) : productArt[product];
            currentArt.color = level == 0 && !locked ? new Color(1, 1, 1, .28f) : Color.white;
            var current = (RectTransform)currentArt.transform.parent;
            current.anchorMin = new Vector2(hasNext ? 0 : .27f, 0);
            current.anchorMax = new Vector2(hasNext ? .46f : .73f, 1);
            nextArt.transform.parent.gameObject.SetActive(hasNext);
            images["product-preview-arrow"].gameObject.SetActive(hasNext);
            if (hasNext)
            {
                nextArt.sprite = progression ? progression.ProductSprite(product, nextLook) : productArt[product];
                Text("product-next-level", "Next look · Lv " + RedesignEngine.ProductAppearanceLevel(nextLook));
            }

            int milestone = NextMilestone(level);
            bool atCap = level >= Catalog.MaxLevel;
            Text("product-progress-label", atCap ? "Max level" : "Lv " + milestone);
            Text("product-milestone-reward", atCap ? "All milestones reached" : "×" + EconomyBalance.MilestoneReward(milestone) + " this product");
            motion.Fill(images["product-progress"], MilestoneProgress(level));

            int minimum = levels.Min();
            int synergy = EconomyBalance.NextSynergy(minimum);
            int ready = levels.Count(value => value >= synergy);
            Text("synergy-progress-label", synergy == 0 ? "Complete" : ready + "/8 at Lv " + synergy);
            Text("synergy-reward", (synergy == 0 ? "×" + EconomyBalance.SynergyMultiplier(minimum) : "×2") + " all products");
            motion.Fill(images["synergy-progress"], ready / 8f);
        }

        void RefreshPrestige(RedesignEngine engine)
        {
            prestige = engine.PreviewPrestige();
            bool ready = prestige.Eligible;
            if (texts.TryGetValue("prestige-product-income", out var bonus))
                bonus.transform.parent.parent.gameObject.SetActive(ready);
            if (texts.TryGetValue("prestige-progress", out var progress))
                progress.transform.parent.gameObject.SetActive(!ready);
            if (prestigeProgressFill)
                motion.Fill(prestigeProgressFill, Mathf.Clamp01((float)Amount.Ratio(engine.State.eligibleEarnings, prestige.CurrentTarget)));
            Text("prestige-product-income", "×" + prestige.ResultingIncomeMultiplier);
            Text("prestige-tap-earnings", "×" + prestige.ResultingTapIncomeMultiplier);
            Text("prestige-talent-draws", Count(prestige.Credits));
            if (bazaarPatron) bazaarPatron.RefreshPrestige(prestige);
            Text("prestige-progress", Cash(engine.State.eligibleEarnings) + " / " + Cash(prestige.CurrentTarget));
            Enable("Prestige", "", driver.Session.CanMutate && engine.CanCommitPrestige(prestige));
        }
    }
}
