using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>The numbers behind how well a settler works and fights.</summary>
    public static class WorkMath
    {
        /// <summary>The food value of the best meals in the game, about.</summary>
        public const float BestMeal = 150f;

        private const float SlowestFromFood = 0.75f;
        private const float FastestFromFood = 1.5f;
        private const float HungryFactor = 0.5f;
        private const float ShortestCraftTime = 0.2f;
        private const float FirstStamina = 100f;
        private const float StaminaForRank = 25f;
        private const float FirstRegain = 5f;
        private const float RegainForRank = 0.1f;
        private const float FirstArmour = 0.5f;
        private const float ArmourForLevel = 0.1f;

        /// <summary>Damage that a player with some practice does, as a share of what the axe says. The skill decides this in the game.</summary>
        private const float ShareOfAxeDamage = 0.7f;
        private const int FewestSwings = 3;
        private const int MostSwings = 80;

        /// <param name="mealValue">Health, stamina and eitr of the last meal together. 0 means hungry.</param>
        /// <param name="comfort">The comfort of the home, from 1.</param>
        /// <param name="comfortBonus">How much each level of comfort above 1 adds, such as 0.03.</param>
        public static float Efficiency(float mealValue, int comfort, float comfortBonus)
        {
            float fromFood = mealValue <= 0f ? HungryFactor : Mathf.Lerp(SlowestFromFood, FastestFromFood, mealValue / BestMeal);
            return fromFood * (1f + Mathf.Max(0, comfort - 1) * comfortBonus);
        }

        /// <summary>As many as a player needs: first for the tree, and then for each log.</summary>
        /// <param name="healthOfParts">Of the standing tree, and of all logs that it turns into.</param>
        /// <param name="damage">What the axe says.</param>
        public static int SwingsNeeded(IEnumerable<float> healthOfParts, float damage)
        {
            float each = Mathf.Max(1f, damage * ShareOfAxeDamage);
            return Mathf.Clamp(healthOfParts.Sum(health => Mathf.CeilToInt(health / each)), FewestSwings, MostSwings);
        }

        /// <summary>Of the normal time.</summary>
        /// <param name="rank">How often it was upgraded.</param>
        public static float CraftTime(int rank, float bonus) => Mathf.Max(ShortestCraftTime, 1f - rank * bonus);

        /// <summary>The most stamina of a guard or thrall.</summary>
        public static float StaminaOf(int rank) => FirstStamina + rank * StaminaForRank;

        /// <summary>How much of their armour helps settlers. With all upgrades they use it as well as a player.</summary>
        public static float ArmourShare(int level) => Mathf.Min(1f, FirstArmour + level * ArmourForLevel);

        /// <summary>For each second without an attack.</summary>
        public static float StaminaRegain(int rank) => FirstRegain * (1f + rank * RegainForRank);

        /// <summary>Settlers rest at home between two rounds of work. Good food and a comfortable home make the rest shorter.</summary>
        public static float RestSeconds(float normalSeconds, float efficiency) => normalSeconds / Mathf.Max(0.1f, efficiency);

        /// <summary>Turns an average such as 1.2 into a whole number: mostly 1 and sometimes 2.</summary>
        /// <param name="chance">A random number from 0 to 1.</param>
        public static int WholeAmount(float average, float chance)
        {
            int always = Mathf.FloorToInt(average);
            return always + (chance < average - always ? 1 : 0);
        }
    }
}
