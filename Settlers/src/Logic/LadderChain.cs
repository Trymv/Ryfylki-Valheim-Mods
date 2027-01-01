using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>One ladder in the world. The game has an own class with the shorter name.</summary>
    public readonly struct LadderEnds
    {
        public LadderEnds(Vector3 bottom, Vector3 top)
        {
            Bottom = bottom;
            Top = top;
        }

        public Vector3 Bottom { get; }

        public Vector3 Top { get; }
    }

    /// <summary>Finds the ladders between two floors, such as those inside a tower with small landings in between.</summary>
    public static class LadderChain
    {
        /// <summary>All in metres.</summary>
        private const float SmallestClimb = 1.5f;
        private const float SameFloor = 0.6f;
        private const float FarthestOnTop = 9f;
        private const float FarthestOnLanding = 2.6f;
        private const float AtBottom = 0.5f;

        /// <summary>Somebody can stand in the middle of the lowest ladder, but not above its top.</summary>
        private const float DeepestBelow = 1.9f;

        /// <param name="isSameFloor">Whether somebody can walk from the top of a ladder to the higher one of the two places.</param>
        /// <returns>The ends of the ladders in the order of the walk. Empty when no ladder leads there.</returns>
        public static List<Vector3> Find(IReadOnlyCollection<LadderEnds> ladders, Vector3 from, Vector3 to, Func<Vector3, Vector3, bool> isSameFloor)
        {
            if (Mathf.Abs(to.y - from.y) < SmallestClimb)
            {
                return new List<Vector3>();
            }

            bool isUp = to.y > from.y;
            Vector3 high = isUp ? to : from;
            float lowest = Mathf.Min(from.y, to.y);
            List<Vector3> wayDown = ladders
                .Where(ladder => IsLevel(ladder.Top, high) && Distance(ladder.Top, high) < FarthestOnTop && isSameFloor(ladder.Top, high))
                .OrderBy(ladder => Distance(ladder.Top, high))
                .Take(1)
                .SelectMany(ladder => Follow(ladders, ladder, lowest))
                .ToList();
            if (isUp)
            {
                wayDown.Reverse();
            }

            return wayDown;
        }

        /// <summary>From one ladder down to the next, until the ground is reached or no other ladder begins there.</summary>
        private static IEnumerable<Vector3> Follow(IReadOnlyCollection<LadderEnds> ladders, LadderEnds first, float lowest)
        {
            LadderEnds? current = first;
            int left = ladders.Count;
            while (current.HasValue && left > 0)
            {
                Vector3 bottom = current.Value.Bottom;
                yield return current.Value.Top;
                yield return bottom;
                left--;
                current = bottom.y <= lowest + AtBottom ? null : NextBelow(ladders, bottom, lowest - DeepestBelow);
            }
        }

        private static LadderEnds? NextBelow(IReadOnlyCollection<LadderEnds> ladders, Vector3 landing, float deepest)
        {
            return ladders
                .Where(ladder => IsLevel(ladder.Top, landing) && ladder.Bottom.y > deepest && Distance(ladder.Top, landing) < FarthestOnLanding)
                .OrderBy(ladder => Distance(ladder.Top, landing))
                .Select(ladder => (LadderEnds?)ladder)
                .FirstOrDefault();
        }

        private static bool IsLevel(Vector3 first, Vector3 second) => Mathf.Abs(first.y - second.y) < SameFloor;

        private static float Distance(Vector3 first, Vector3 second) => new Vector2(first.x - second.x, first.z - second.z).magnitude;
    }
}
