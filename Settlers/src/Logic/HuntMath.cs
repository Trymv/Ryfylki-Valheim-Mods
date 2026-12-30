using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>How strong a bow must be for an animal.</summary>
    public static class HuntMath
    {
        /// <summary>A hunter gives up on animals that need more hits than this.</summary>
        private const float MostHits = 20f;

        /// <summary>The bow that players have in each biome: any, fine wood, a better fine wood, huntsman, draugr fang, spine snap and ash fang.</summary>
        private static readonly float[] s_smallestDamage = { 0f, 32f, 37f, 42f, 52f, 65f, 75f, 82f };

        /// <param name="level">The level of the first biome where the animal lives, from 1.</param>
        public static float BowDamageNeeded(int level, float health)
        {
            int index = Math.Max(0, Math.Min(level - 1, s_smallestDamage.Length - 1));
            return Math.Max(s_smallestDamage[index], health / MostHits);
        }
    }
}
