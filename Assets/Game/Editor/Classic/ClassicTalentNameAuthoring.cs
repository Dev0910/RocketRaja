using System;
using System.Linq;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RocketRaja.Editor
{
    public static partial class BuildClassicUI
    {
        [MenuItem("Rocket Raja/Classic/Fit Talent card names")]
        public static void FitSavedTalentNames()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Edit Mode required when fitting Talent names.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            if (scene.isDirty) throw new InvalidOperationException("Save Main before fitting Talent names.");
            var owner = scene.GetRootGameObjects().Single(root => root.name == RootName).GetComponent<ClassicUI>();
            var catalogue = RedesignRuntimeContent.Load();
            if (owner.cards.Length != catalogue.Cards.Count)
                throw new InvalidOperationException("The saved Talent grid does not match the catalogue.");

            for (int i = 0; i < owner.cards.Length; i++)
                FitMiniTalentName(owner.cards[i].name, catalogue.Cards[i].tier, reveal: false);
            FitMiniTalentName(owner.textBindings.Single(binding => binding.key == "reveal-name").text, CardTier.Common, reveal: true);
            FitFullTalentName(owner.textBindings.Single(binding => binding.key == "full-name").text);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the fitted Talent names.");
            Debug.Log("Saved fitted Talent names for the collection, draw reveal and full cards.");
        }

        static void FitMiniTalentName(TMP_Text label, CardTier tier, bool reveal)
        {
            Undo.RecordObjects(new UnityEngine.Object[] { label, label.rectTransform }, "Fit the painted Talent nameplate");
            ClassicTalentNameplates.PlaceOnMini(label, tier);
            FormatTalentName(label, reveal ? 9 : 6, reveal ? 15 : 9, allowWrap: true);
        }

        static void FitFullTalentName(TMP_Text label)
        {
            var rect = label.rectTransform;
            Undo.RecordObjects(new UnityEngine.Object[] { label, rect }, "Center the full Talent title");
            var bottom = rect.offsetMin.y;
            var top = rect.offsetMax.y;
            rect.anchorMin = new Vector2(.11f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(.89f, rect.anchorMax.y);
            rect.offsetMin = new Vector2(0, bottom);
            rect.offsetMax = new Vector2(0, top);
            FormatTalentName(label, 11, 21, allowWrap: false);
        }

        static void FormatTalentName(TMP_Text label, float minimum, float maximum, bool allowWrap)
        {
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
            label.margin = Vector4.zero;
            label.enableAutoSizing = true;
            label.fontSize = label.fontSizeMax = maximum;
            label.fontSizeMin = minimum;
            label.textWrappingMode = allowWrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = allowWrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            label.characterWidthAdjustment = 0;
            label.lineSpacing = allowWrap ? -20 : 0;
        }
    }
}
