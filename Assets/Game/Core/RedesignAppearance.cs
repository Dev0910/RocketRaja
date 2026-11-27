using System;
using System.Linq;

namespace RocketRaja.Core
{
    public sealed partial class RedesignEngine
    {
        public const int ProductAppearanceCount = 10;

        public static int ProductAppearanceLevel(int tier)
        {
            if (tier < 0 || tier >= ProductAppearanceCount) throw new ArgumentOutOfRangeException(nameof(tier));
            return tier == 0 ? 1 : tier == 1 ? 50 : (tier - 1) * 100;
        }

        public int ProductAppearance(int product)
        {
            if (product < 0 || product >= 8) throw new ArgumentOutOfRangeException(nameof(product));
            return AppearanceForLevel(State.products[product]);
        }

        public int StallAppearance => Math.Max(0, AppearanceForLevel(State.products.Min()));

        static int AppearanceForLevel(int level)
        {
            for (int tier = ProductAppearanceCount - 1; tier >= 0; tier--)
                if (level >= ProductAppearanceLevel(tier)) return tier;
            return -1;
        }
    }
}
