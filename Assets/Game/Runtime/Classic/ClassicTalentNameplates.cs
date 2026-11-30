using RocketRaja.Core;
using TMPro;
using UnityEngine;

namespace RocketRaja.Classic
{
    public static class ClassicTalentNameplates
    {
        // Insets inside the painted plaques, normalized from the bottom of the frame.
        // The Rare plate has flowers on either side of its usable text area.
        public static Rect MiniBounds(CardTier tier) => tier switch
        {
            CardTier.Rare => Rect.MinMaxRect(.248f, .096f, .752f, .238f),
            CardTier.Legendary => Rect.MinMaxRect(.18f, .116f, .82f, .240f),
            _ => Rect.MinMaxRect(.18f, .114f, .82f, .246f)
        };

        public static void PlaceOnMini(TMP_Text label, CardTier tier)
        {
            var bounds = MiniBounds(tier);
            var rect = label.rectTransform;
            if (rect.anchorMin == bounds.min && rect.anchorMax == bounds.max &&
                rect.offsetMin == Vector2.zero && rect.offsetMax == Vector2.zero) return;
            rect.anchorMin = bounds.min;
            rect.anchorMax = bounds.max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
