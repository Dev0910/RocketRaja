using System;
using System.Linq;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    public static partial class BuildClassicUI
    {
        const int PrestigeDistrictCount = 10;

        [MenuItem("Rocket Raja/Classic/Apply stall appearances")]
        public static void ApplyOpenShelves()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stall authoring requires Edit Mode.");

            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var target = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var world = target.transform.Find("SafeArea/Shop");
            PositionOpenShelves(target, world);
            ConnectStallLooks(target, world);
            PositionOpenShelvesDecorations(target.progression.shop);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save stall appearances in Main.");
        }

        static Sprite LoadStallLook(int look)
        {
            int level = look == 0 ? 0 : RedesignEngine.ProductAppearanceLevel(look);
            var path = $"{Local}Art/Stall Looks/{level:D3}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new InvalidOperationException("Missing stall artwork " + path);
            return sprite;
        }

        static void ConnectStallLooks(ClassicUI target, Transform world)
        {
            var looks = new Sprite[RedesignEngine.ProductAppearanceCount];
            for (int look = 0; look < looks.Length; look++)
            {
                looks[look] = LoadStallLook(look);
                if (looks[look].rect.size != looks[0].rect.size)
                    throw new InvalidOperationException("Stall artwork canvas must match the starter: " + looks[look].name);
            }

            var progression = target.progression;
            progression.stall = world.Find("Painted Stall").GetComponent<Image>();
            progression.stallLooks = looks;
            progression.stall.sprite = looks[0];
            ConnectPrestigeDistricts(progression, world);
            AuthorStallReveal(target, world);
        }

        static Sprite LoadPrestigeDistrict(int index)
        {
            var path = $"{Local}Art/Prestige Districts/{index:D2}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new InvalidOperationException("Missing prestige district " + path);
            return sprite;
        }

        static void ConnectPrestigeDistricts(ClassicProgression progression, Transform world)
        {
            var districts = new Sprite[PrestigeDistrictCount];
            for (int index = 0; index < districts.Length; index++)
            {
                districts[index] = LoadPrestigeDistrict(index);
                if (districts[index].rect.size != districts[0].rect.size)
                    throw new InvalidOperationException("Prestige backgrounds must share the same dimensions.");
            }

            progression.prestigeBackground = world.Find("Festival Background").GetComponent<Image>();
            progression.prestigeDistricts = districts;
            progression.prestigeBackground.sprite = districts[0];
        }

        static void AuthorStallReveal(ClassicUI target, Transform world)
        {
            var progression = target.progression;
            if (progression.stallReceipt) return;

            var art = progression.stall.rectTransform;
            var outgoing = Face(Fill("Retiring stall", art), Color.white);
            outgoing.type = Image.Type.Filled;
            outgoing.fillMethod = Image.FillMethod.Vertical;
            outgoing.fillOrigin = (int)Image.OriginVertical.Top;
            outgoing.gameObject.SetActive(false);
            progression.retiringStall = outgoing;

            var sweep = Region("Stall reveal glow", art, .02f, 0, .98f, 0);
            sweep.sizeDelta = new Vector2(0, 44);
            var glow = AssetDatabase.LoadAssetAtPath<Sprite>(Local + "FestivalFeel/warm-glow.png");
            if (!glow) throw new InvalidOperationException("Missing festival glow for the stall reveal.");
            progression.stallSweep = Picture("", sweep, glow, false);
            sweep.gameObject.SetActive(false);

            var receipt = Region("Stall upgrade receipt", world, .075f, .152f, .795f, .152f);
            receipt.sizeDelta = new Vector2(0, 25);
            Face(receipt, Color.white, target.ivoryButton);
            var group = receipt.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Local + "Fonts/Bold SDF.asset");
            var text = Label("", Fill("Stall upgrade label", receipt, 3), "Stall upgraded", 13,
                true, Ink, TextAlignmentOptions.Center, font);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 9;
            text.fontSizeMax = 13;
            progression.stallReceipt = group;
            progression.stallReceiptText = text;
            receipt.gameObject.SetActive(false);
        }

        static void PositionOpenShelves(ClassicUI target, Transform world)
        {
            // Coordinates use the painted sign and cream nameplates as registration marks.
            Put((RectTransform)world.Find("Painted Stall"), .01f, .01f, .99f, .95f);
            Put((RectTransform)world.Find("Cash caption"), .2f, .843f, .8f, .896f);
            PositionOpenShelvesSign(world.Find("Shop sign").GetComponent<TMP_Text>());

            float[] plaqueCenters = { .188f, .398f, .61f, .82f };
            for (int index = 0; index < target.shelfProducts.Length; index++)
            {
                var merchandise = (RectTransform)target.shelfProducts[index].transform;
                var slot = (RectTransform)merchandise.parent;
                var label = (RectTransform)slot.Find("Nameplate");
                float center = .181f + (index % 4) * .213f;
                bool upper = index < 4;
                Put(slot, center - .104f, upper ? .45f : .227f, center + .104f, upper ? .703f : .447f);
                Put(merchandise, .006f, upper ? .155f : .175f, .994f, .985f);
                // The painted plaques are slightly offset from the merchandise slots.
                float labelShift = (plaqueCenters[index % 4] - center) / .208f;
                Put(label, .19f + labelShift, .01f, .81f + labelShift, upper ? .15f : .17f);
                label.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Midline;
            }

            Put(target.motion.keeper, .803f, .075f, .978f, .221f);
            Put((RectTransform)target.tapTarget.transform, 0, 0, 1, .215f);
        }

        static void PositionOpenShelvesSign(TMP_Text sign)
        {
            Put(sign.rectTransform, .277f, .687f, .723f, .739f);
            sign.alignment = TextAlignmentOptions.Midline;
            sign.margin = Vector4.zero;
            sign.fontSizeMin = 7;
            sign.fontSizeMax = 19;
        }

        static void PositionOpenShelvesDecorations(RedesignShopVisuals shop)
        {
            shop.transform.SetSiblingIndex(2);
            Put((RectTransform)shop.layers[0].transform.Find("garland"), .12f, .681f, .88f, .716f);
            var lanterns = shop.layers[1].transform;
            Put((RectTransform)lanterns.GetChild(0), .005f, .555f, .065f, .694f);
            Put((RectTransform)lanterns.GetChild(1), .935f, .555f, .995f, .694f);
            Put((RectTransform)shop.layers[2].transform.Find("apron"), .11f, .088f, .79f, .183f);
            Put((RectTransform)shop.layers[3].transform.Find("bunting"), .15f, .758f, .85f, .807f);
            Put((RectTransform)shop.layers[4].transform.Find("crest"), .455f, .127f, .568f, .196f);
        }
    }
}
