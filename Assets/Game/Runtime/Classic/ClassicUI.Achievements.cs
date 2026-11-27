using System;
using System.Linq;
using RocketRaja.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [Serializable] public sealed class ClassicAchievementRow
    {
        public string id;
        public TMP_Text progress, reward, action;
        public TMP_Text title, description;
        public Button claim;
        public Image fill, rewardIcon;
        public GameObject readyBadge;
    }

    public sealed partial class ClassicUI
    {
        public ClassicAchievementRow[] achievementRows = Array.Empty<ClassicAchievementRow>();
        public TMP_Text achievementSummary, achievementTabLabel;
        public TMP_Text achievementClaimedCount, achievementReadyCount, achievementWallet;
        public Sprite achievementClaimReady, achievementClaimProgress, achievementClaimed;
        public int achievementRowOffset = 1;

        void RefreshAchievements()
        {
            var state = Engine.State;
            if (achievementTabLabel) achievementTabLabel.text = "Achievements";
            if (CurrentDialog != "Achievements") return;
            int ready = RedesignAchievements.ReadyCount(state);
            foreach (var row in achievementRows)
            {
                if (!row.title || !RedesignAchievements.TryGet(row.id, out var original)) continue;
                var stage = RedesignAchievements.CurrentStage(state, original.Metric);
                row.id = stage.Id;
                row.claim.GetComponent<ClassicControl>().parameter = stage.Id;
                row.title.text = stage.Title;
                row.description.text = "Stage " + RedesignAchievements.StageNumber(stage) + "/" + RedesignAchievements.StageCount(stage.Metric) + " · " + stage.Description;
            }
            if (achievementClaimedCount)
            {
                achievementClaimedCount.text = (state.claimedAchievements?.Count ?? 0) + " / " + RedesignAchievements.All.Count;
                achievementReadyCount.text = ready.ToString();
                achievementWallet.text = Count(state.kajuKatli) + " KK";
            }
            else if (achievementSummary)
                achievementSummary.text = (state.claimedAchievements?.Count ?? 0) + " / " + RedesignAchievements.All.Count
                    + " claimed   ·   " + Count(state.kajuKatli) + " Kaju Katli\n"
                    + (ready > 0 ? ready + " reward" + (ready == 1 ? "" : "s") + " ready to collect" : "Keep growing your stall. Every milestone counts.");
            var ordered = achievementRows.Select(row =>
            {
                RedesignAchievements.TryGet(row.id, out var definition);
                bool claimed = RedesignAchievements.Claimed(state, row.id);
                bool complete = definition != null && definition.Complete(state);
                double fraction = complete || claimed ? 1 : definition == null ? 0
                    : definition.Metric == AchievementMetric.Earnings
                        ? Amount.Ratio(state.lifetimeEarnings, definition.EarningsTarget)
                        : (double)definition.Current(state) / definition.Target;
                return (row, definition, claimed, complete, fraction);
            }).OrderBy(item => item.claimed)
                .ThenByDescending(item => item.fraction)
                .ThenByDescending(item => item.complete);

            int index = achievementRowOffset;
            foreach (var (row, definition, claimed, complete, fraction) in ordered)
            {
                var card = row.claim.transform.parent;
                if (card.GetSiblingIndex() != index) card.SetSiblingIndex(index);
                index++;
                if (definition == null) continue;
                row.progress.text = definition.Progress(state);
                row.reward.text = "+" + Engine.AchievementReward(definition) + (row.rewardIcon || row.readyBadge ? "" : " Kaju Katli");
                row.action.text = claimed ? "Claimed" : complete ? "Claim" : "In progress";
                row.claim.interactable = driver.Session.CanMutate && Engine.CanClaimAchievement(row.id);
                if (row.rewardIcon)
                {
                    var face = (Image)row.claim.targetGraphic;
                    face.enabled = row.claim.interactable;
                    if (complete && !claimed && !row.claim.interactable) row.action.text = "Reward ready";
                    row.action.color = row.claim.interactable ? new Color32(255, 244, 219, 255)
                        : claimed ? new Color32(37, 99, 89, 255) : new Color32(72, 96, 116, 255);
                    row.fill.color = complete ? new Color32(181, 125, 39, 255) : new Color32(42, 135, 126, 255);
                }
                else if (row.readyBadge)
                {
                    row.readyBadge.SetActive(complete && !claimed);
                    var face = (Image)row.claim.targetGraphic;
                    var surface = claimed ? achievementClaimed : complete ? achievementClaimReady : achievementClaimProgress;
                    face.sprite = surface ? surface : complete && !claimed ? (popupPrimary ? popupPrimary : blueButton) : (popupSecondary ? popupSecondary : ivoryButton);
                    face.color = surface || complete && !claimed ? Color.white : claimed ? new Color32(205, 198, 179, 255) : new Color32(192, 216, 232, 255);
                    row.action.fontSize = row.action.fontSizeMax = complete && !claimed ? 14 : 11;
                    row.action.color = complete && !claimed ? new Color32(255, 244, 219, 255)
                        : claimed ? new Color32(83, 98, 103, 255) : new Color32(25, 72, 113, 255);
                }
                else SetButtonSkin(row.claim, row.claim.interactable);
                row.fill.fillAmount = Mathf.Clamp01((float)fraction);
                if (!row.rewardIcon) row.fill.color = claimed ? new Color32(72, 145, 129, 255) : new Color32(203, 151, 58, 255);
            }
        }
    }
}
