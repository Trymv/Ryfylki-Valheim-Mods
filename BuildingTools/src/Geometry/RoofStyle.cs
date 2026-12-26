using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    public enum RoofStyle
    {
        /// <summary>Rises from every wall.</summary>
        Hip,

        /// <summary>Has open triangles at the ends.</summary>
        Gable,

        /// <summary>One slope over the whole room.</summary>
        Shed
    }

    public static class RoofStyles
    {
        private const float SmallestGableCornerDegrees = 60f;
        private const float LargestGableCornerDegrees = 120f;
        private const float OutsideTolerance = 0.01f;

        /// <summary>
        /// Finds the sides that the roof rises from. The direction chooses between the possible ways to turn
        /// the roof. Returns null when the room has no place for this style.
        /// </summary>
        public static List<int> FindSlopingSides(RoofOutline outline, RoofStyle style, int direction)
        {
            List<int> allSides = Enumerable.Range(0, outline.Count).ToList();
            switch (style)
            {
                case RoofStyle.Gable:
                    return ChooseByDirection(FindGableChoices(outline, allSides), direction);
                case RoofStyle.Shed:
                    return ChooseByDirection(FindShedChoices(outline, allSides), direction);
                default:
                    return allSides;
            }
        }

        private static List<int> ChooseByDirection(List<List<int>> choices, int direction)
        {
            return choices.Count == 0 ? null : choices[(int)Mathf.Repeat(direction, choices.Count)];
        }

        /// <summary>Shortest ends first, because a roof normally follows the length of the house.</summary>
        private static List<List<int>> FindGableChoices(RoofOutline outline, List<int> allSides)
        {
            List<int> possibleEnds = allSides
                .Where(side => CanBeGableCorner(outline, side) && CanBeGableCorner(outline, (side + 1) % outline.Count))
                .OrderBy(side => Vector2.Distance(outline.StartOf(side), outline.EndOf(side)))
                .ToList();
            return possibleEnds
                .Select(firstEnd => ChooseEnds(outline, possibleEnds, firstEnd))
                .GroupBy(ends => string.Join(",", ends.OrderBy(end => end)))
                .Select(sameEnds => allSides.Except(sameEnds.First()).ToList())
                .ToList();
        }

        private static List<int> ChooseEnds(RoofOutline outline, List<int> possibleEnds, int firstEnd)
        {
            List<int> ends = new List<int> { firstEnd };
            foreach (int candidate in possibleEnds)
            {
                bool isFree = !ends.Exists(end => end == candidate
                    || outline.SideBefore(end) == candidate
                    || outline.SideBefore(candidate) == end);
                if (isFree)
                {
                    ends.Add(candidate);
                }
            }

            return ends;
        }

        private static bool CanBeGableCorner(RoofOutline outline, int corner)
        {
            float turn = RoofOutline.TurnAt(outline.Corners, corner);
            return turn >= SmallestGableCornerDegrees && turn <= LargestGableCornerDegrees;
        }

        /// <summary>The low side must have the whole room behind it, starting with the longest side.</summary>
        private static List<List<int>> FindShedChoices(RoofOutline outline, List<int> allSides)
        {
            List<int> lowSides = allSides
                .Where(side => outline.Corners.All(corner => outline.DistanceFrom(side, corner) > -OutsideTolerance))
                .ToList();
            int longest = lowSides
                .OrderByDescending(side => Vector2.Distance(outline.StartOf(side), outline.EndOf(side)))
                .FirstOrDefault();
            int firstIndex = Mathf.Max(0, lowSides.IndexOf(longest));
            return lowSides.Skip(firstIndex)
                .Concat(lowSides.Take(firstIndex))
                .Select(side => new List<int> { side })
                .ToList();
        }
    }
}
