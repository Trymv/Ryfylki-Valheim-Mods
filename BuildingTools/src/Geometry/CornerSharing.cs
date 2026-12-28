using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Decides which of the two thick walls in every corner runs through to the outside. Usually each wall gets one of
    /// its corners. When that needs cut pieces, a wall can also get both of its corners, or none of them.
    /// </summary>
    internal static class CornerSharing
    {
        /// <summary>Every corner doubles the number of ways to try.</summary>
        private const int MostCornersToTry = 10;
        private const float WholeLengthTolerance = 0.02f;

        /// <summary>An uneven angle, so that walls seldom lie exactly along or across it.</summary>
        private static readonly Vector2 PreferredDirection = new Vector2(0.8f, 0.6f);

        /// <summary>For the corner where each wall starts: true when that wall gets it, false when the wall before does.</summary>
        public static bool[] Choose(IReadOnlyList<WallPath> runs, CourseSettings settings)
        {
            bool[] best = new bool[runs.Count];
            if (settings.CornerThickness > 0f && runs.Count <= MostCornersToTry)
            {
                best = FindFewestCuts(runs, settings);
            }

            return settings.IsCornerSwapped ? Opposite(best) : best;
        }

        private static bool[] FindFewestCuts(IReadOnlyList<WallPath> runs, CourseSettings settings)
        {
            bool[] best = new bool[runs.Count];
            int fewestCuts = CountCutsInBothRows(runs, best, settings);
            float bestPreference = float.MaxValue;
            int wayCount = fewestCuts == 0 ? 0 : 1 << runs.Count;
            for (int way = 1; way < wayCount; way++)
            {
                bool[] sharing = Enumerable.Range(0, runs.Count).Select(corner => (way & (1 << corner)) != 0).ToArray();
                int cuts = CountCutsInBothRows(runs, sharing, settings);
                float preference = PreferenceFor(runs, sharing);
                if (cuts < fewestCuts || (cuts == fewestCuts && preference > bestPreference))
                {
                    best = sharing;
                    fewestCuts = cuts;
                    bestPreference = preference;
                }
            }

            return best;
        }

        /// <summary>The next row has the opposite corners, so that its joints are not above the joints of this one.</summary>
        private static int CountCutsInBothRows(IReadOnlyList<WallPath> runs, bool[] sharing, CourseSettings settings)
        {
            return CountCuts(runs, sharing, settings) + CountCuts(runs, Opposite(sharing), settings);
        }

        private static int CountCuts(IReadOnlyList<WallPath> runs, bool[] sharing, CourseSettings settings)
        {
            return Enumerable.Range(0, runs.Count).Count(run =>
            {
                float length = runs[run].Length + ((CornersOf(run, sharing) - 1) * settings.CornerThickness);
                return Mathf.Repeat(length + WholeLengthTolerance, settings.PieceLength) > WholeLengthTolerance * 2f;
            });
        }

        private static int CornersOf(int run, bool[] sharing)
        {
            return (sharing[run] ? 1 : 0) + (sharing[(run + 1) % sharing.Length] ? 0 : 1);
        }

        /// <summary>
        /// Rows above each other are planned one by one and can start in different corners. This only depends on where
        /// the walls are, so every row makes the same choice.
        /// </summary>
        private static float PreferenceFor(IReadOnlyList<WallPath> runs, bool[] sharing)
        {
            return Enumerable.Range(0, runs.Count).Sum(run =>
            {
                Vector2 start = runs[run].PointAt(0f);
                Vector2 end = runs[run].PointAt(runs[run].Length);
                float place = Vector2.Dot((start + end) * 0.5f, PreferredDirection);
                float direction = Mathf.Abs(Vector2.Dot((end - start).normalized, PreferredDirection));
                return (CornersOf(run, sharing) - 1) * (place + direction);
            });
        }

        private static bool[] Opposite(bool[] sharing) => sharing.Select(isOfNextRun => !isOfNextRun).ToArray();
    }
}
