using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using Random = UnityEngine.Random;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>
    /// What a field or forest gives while nobody is near. Each plant is taken and planted again each time it had time to grow, so the
    /// place looks the same afterwards and nothing in the world has to change.
    /// </summary>
    internal static class SteadyHarvest
    {
        /// <param name="stand">How many of each kind stand there for this settler.</param>
        /// <param name="secondsForEach">To take one and plant the next.</param>
        /// <param name="tryTake">Takes one. False when there is nothing to plant in its place.</param>
        public static void Take(IEnumerable<KeyValuePair<SaplingKind, float>> stand, float elapsedSeconds, float workSeconds, Func<SaplingKind, float> secondsForEach, Func<SaplingKind, bool> tryTake)
        {
            float secondsLeft = workSeconds;
            foreach (KeyValuePair<SaplingKind, float> kind in stand.OrderBy(_ => Random.value).ToList())
            {
                int grown = WorkMath.WholeAmount(kind.Value * elapsedSeconds / SecondsToGrow(kind.Key), Random.value);
                bool isPossible = true;
                for (int i = 0; i < grown && isPossible && secondsLeft > 0f; i++)
                {
                    isPossible = tryTake(kind.Key);
                    secondsLeft -= secondsForEach(kind.Key);
                }
            }
        }

        private static float SecondsToGrow(SaplingKind kind) => Math.Max(60f, (kind.Plant.m_growTime + kind.Plant.m_growTimeMax) * 0.5f);
    }
}
