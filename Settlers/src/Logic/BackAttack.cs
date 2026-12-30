using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>
    /// Whether somebody can hit an enemy in the back while it uses a heavy attack. The heavy attacks of the game only hit in front.
    /// All directions are in degrees, seen from the enemy.
    /// </summary>
    public static class BackAttack
    {
        /// <summary>This far from where the enemy looks there is no danger, with some room for an enemy that turns a little.</summary>
        private const float SafeFromFront = 100f;

        /// <summary>From here it is a short way to the back, and leads out of the danger.</summary>
        private const float BesideFromFront = 70f;

        private const float NearBack = 60f;

        /// <param name="place">Where the settler stands.</param>
        /// <param name="facing">Where the enemy looks.</param>
        public static bool IsSafe(float place, float facing) => FromFront(place, facing) >= SafeFromFront;

        public static bool IsBehind(float place, float facing) => FromFront(place, facing) >= 180f - NearBack;

        /// <summary>Before the attack begins there is time to walk around the enemy from everywhere.</summary>
        /// <param name="followsSettler">The enemy turns with this settler, so its back cannot be reached.</param>
        public static bool HasChance(float place, float facing, bool followsSettler, bool isAttacking) =>
            !followsSettler && (!isAttacking || FromFront(place, facing) >= BesideFromFront);

        private static float FromFront(float place, float facing) => Mathf.Abs(Mathf.DeltaAngle(place, facing));
    }
}
