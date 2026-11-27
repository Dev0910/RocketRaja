using System;
using RocketRaja.Core;
using UnityEngine;

namespace RocketRaja
{
    /// <summary>Level-based product sprites shared by shelves, rows and product details.</summary>
    public sealed class RedesignProductArt : ScriptableObject
    {
        public Sprite[] appearances = new Sprite[8 * RedesignEngine.ProductAppearanceCount];
        public Sprite At(int product, int tier)
        {
            if (product < 0 || product >= 8 || tier < 0 || tier >= RedesignEngine.ProductAppearanceCount)
                throw new ArgumentOutOfRangeException();
            return appearances[product * RedesignEngine.ProductAppearanceCount + tier];
        }
        public static string Label(int tier) => tier < 0 ? "Empty" : tier == 0 ? "Basic" : $"Look {tier + 1}/{RedesignEngine.ProductAppearanceCount}";
    }
}
