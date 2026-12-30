using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>From which side somebody attacks an enemy. All directions are in degrees, seen from the enemy.</summary>
    public static class AttackPlace
    {
        private const float DegreesBetweenPlaces = 30f;
        private const int Places = 12;

        /// <summary>Those who stand closer together than this are hit by the same swing.</summary>
        private const float RoomForOne = 50f;

        /// <summary>How bad one degree is: of walking, away from the back of the enemy, and too near to somebody else.</summary>
        private const float CostOfWalking = 0.5f;
        private const float CostBesideBack = 1f;
        private const float CostOfCrowd = 4f;

        /// <param name="own">Where the attacker is now.</param>
        /// <param name="facing">Where the enemy looks.</param>
        /// <param name="isTarget">The enemy fights this attacker and would only turn around with them.</param>
        /// <param name="taken">Where others attack the same enemy.</param>
        /// <param name="isFree">Whether there is room to stand in a direction.</param>
        /// <returns>The own direction when no other one is free.</returns>
        public static float Choose(float own, float facing, bool isTarget, IReadOnlyCollection<float> taken, Func<float, bool> isFree)
        {
            float Cost(float place)
            {
                float besideBack = isTarget ? 0f : Mathf.Abs(Mathf.DeltaAngle(place, facing + 180f)) * CostBesideBack;
                float crowd = taken.Sum(other => Mathf.Max(0f, RoomForOne - Mathf.Abs(Mathf.DeltaAngle(place, other)))) * CostOfCrowd;
                return Mathf.Abs(Mathf.DeltaAngle(place, own)) * CostOfWalking + besideBack + crowd;
            }

            return Enumerable.Range(0, Places)
                .Select(index => own + index * DegreesBetweenPlaces)
                .OrderBy(Cost)
                .Where(isFree)
                .DefaultIfEmpty(own)
                .First();
        }

        /// <summary>One step on the way around the enemy, so nobody runs straight through it.</summary>
        public static float StepTowards(float own, float goal, float largestStep) => own + Mathf.Clamp(Mathf.DeltaAngle(own, goal), -largestStep, largestStep);
    }
}
