using System;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>When a raid may come, how large it is, and from where.</summary>
    public static class RaidRules
    {
        public const float SecondsOfWarning = 300f;
        public const float SecondsAfterDeath = 300f;

        /// <summary>For each level of the town above the first.</summary>
        private const float GrowthEachLevel = 0.25f;

        /// <summary>1 for the normal size of the game.</summary>
        public static float SizeAt(int townLevel) => 1f + GrowthEachLevel * Math.Max(0, townLevel - 1);

        /// <returns>The later one of the planned time and the end of the peace after a death.</returns>
        public static float StartAfterDeath(float plannedStart, float timeOfDeath) => Math.Max(plannedStart, timeOfDeath + SecondsAfterDeath);

        /// <returns>The direction out of the town at a point on or near its border.</returns>
        public static Vector3 DirectionOut(AreaRectangle town, Vector3 gate)
        {
            Vector3 own = town.ToOwnDirection(gate - town.Center);
            bool isAtSide = Math.Abs(own.x) * town.Length > Math.Abs(own.z) * town.Width;
            Vector3 ownDirection = isAtSide ? new Vector3(Math.Sign(own.x), 0f, 0f) : new Vector3(0f, 0f, own.z < 0f ? -1f : 1f);
            return town.ToWorldDirection(ownDirection);
        }

        /// <param name="share">From 0 to 1, once around the town.</param>
        public static Vector3 PointOnBorder(AreaRectangle town, float share)
        {
            float side = share * 4f;
            float along = side - (float)Math.Floor(side);
            switch ((int)Math.Floor(side) % 4)
            {
                case 0:
                    return town.PointAt(along, 0f);
                case 1:
                    return town.PointAt(1f, along);
                case 2:
                    return town.PointAt(along, 1f);
                default:
                    return town.PointAt(0f, along);
            }
        }
    }
}
