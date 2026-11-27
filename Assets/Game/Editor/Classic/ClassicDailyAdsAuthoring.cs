using System;
using System.Linq;
using RocketRaja.Classic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RocketRaja.Editor
{
    public static partial class BuildClassicUI
    {
        [MenuItem("Rocket Raja/Classic/Author daily rewarded offers")]
        public static string AuthorDailyAdOffers()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode before authoring daily ads.");
            ui = scene.GetRootGameObjects().Single(g => g.name == RootName).GetComponent<ClassicUI>();
            var shop = ui.panels.Single(p => p.route == "Shop").scroll.content;
            var legacy = ui.panels.Single(p => p.route == "Legacy").scroll.content;
            var storeStatus = shop.Find("Store status");
            var drawButtons = legacy.Find("Draw buttons");
            if (!storeStatus || !drawButtons)
                throw new InvalidOperationException("The production Shop and Talent offer anchors are missing.");
            var video = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/rewarded-ad-video.png");
            if (!video) throw new InvalidOperationException("The shared rewarded-ad video sprite is missing.");
            var savedParcel = shop.Find("Daily Bazaar Parcel");
            var savedTalent = legacy.Find("Daily Talent draw");
            if (savedParcel && savedTalent)
            {
                var parcelWatch = savedParcel.Find("Watch rewarded ad");
                var talentWatch = savedTalent.Find("Watch rewarded ad");
                if (!parcelWatch || !talentWatch)
                    throw new InvalidOperationException("The daily reward buttons are missing.");
                bool parcelUpdated = AddDailyAdIcon(parcelWatch, video);
                bool talentUpdated = AddDailyAdIcon(talentWatch, video);
                if (parcelUpdated || talentUpdated) SaveDailyAdOffers(scene);
                return "Both daily reward buttons use the shared video ad icon.";
            }
            if (savedParcel || savedTalent)
                throw new InvalidOperationException("Main contains an incomplete daily ad layout.");

            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Body SDF.asset");
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            var clock = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/shop-cash-clock.png");
            var card = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "Art/shared-card-back.png");
            if (!body || !bold || !clock || !card)
                throw new InvalidOperationException("Daily offers require the existing Classic fonts and reward art.");
            blue = ui.blueButton;
            ivory = ui.ivoryButton;
            row = Sprite("Ivory Row Frame");
            texts.Clear();

            Undo.RegisterCompleteObjectUndo(ui, "Author daily rewarded offers");
            Undo.RecordObjects(new UnityEngine.Object[] { shop, legacy }, "Show daily offers near the top");
            BuildDailyOffer(shop, "Daily Bazaar Parcel", "parcel-ad-", "WatchParcelAd",
                "15 min of normal sales", clock, video).SetSiblingIndex(storeStatus.GetSiblingIndex());
            BuildDailyOffer(legacy, "Daily Talent draw", "talent-ad-", "WatchTalentAd",
                "1 bonus Talent draw", card, video).SetSiblingIndex(drawButtons.GetSiblingIndex() + 1);
            shop.anchoredPosition = new Vector2(shop.anchoredPosition.x, 0);
            legacy.anchoredPosition = new Vector2(legacy.anchoredPosition.x, 0);
            ui.textBindings = ui.textBindings.Concat(texts).ToArray();
            EditorUtility.SetDirty(ui);
            SaveDailyAdOffers(scene);
            return "Saved the daily parcel in Shop and the daily draw below Legacy's Talent controls.";
        }

        static void SaveDailyAdOffers(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Main.");
        }

        static RectTransform BuildDailyOffer(RectTransform content, string title, string key, string action,
            string reward, Sprite icon, Sprite video)
        {
            var offer = Row(title, content, 110);
            Picture("", Region("Reward art", offer, .029f, .24f, .153f, .76f), icon);
            Label("", Region("Title", offer, .174f, .70f, .96f, .955f), title, 16, true);
            Label(key + "reward", Region("Reward", offer, .174f, .35f, .66f, .71f), reward, 12, true);
            Label(key + "status", Region("Availability", offer, .174f, .075f, .66f, .37f), "Once per day", 11, false, Muted);
            var watch = Region("Watch rewarded ad", offer, .70f, .19f, .973f, .68f);
            Button(watch, action, "", key + "button",
                "Watch ad", blue, 13);
            AddDailyAdIcon(watch, video);
            return offer;
        }

        static bool AddDailyAdIcon(Transform watch, Sprite video)
        {
            if (watch.Find("Video ad icon")) return false;
            var label = (RectTransform)watch.Find("Label");
            Undo.RecordObject(label, "Fit rewarded ad label");
            Put(label, .08f, .105f, .92f, .46f);

            var icon = Region("Video ad icon", watch, .5f, .71f, .5f, .71f);
            icon.sizeDelta = new Vector2(25, 25);
            Picture("", icon, video);
            return true;
        }
    }
}
