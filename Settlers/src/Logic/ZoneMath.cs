using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>The game loads the world in squares. This tells which of them a town needs.</summary>
    public static class ZoneMath
    {
        /// <summary>In metres, as in the game.</summary>
        public const float ZoneSize = 64f;

        /// <summary>In metres outside the town, for walls and ballistas there.</summary>
        public const float Margin = 20f;

        /// <summary>
        /// From the edge of the town to the middle of the square that the player is in. The player is up to 45 m away from that
        /// middle, so everybody within 50 m of the town counts as near.
        /// </summary>
        private const float NearDistance = 96f;

        /// <summary>More than any town needs, so a broken save never loads the whole world.</summary>
        private const int MostZones = 49;

        public static (int X, int Y) ZoneAt(Vector3 point) => (Mathf.FloorToInt((point.x + ZoneSize * 0.5f) / ZoneSize), Mathf.FloorToInt((point.z + ZoneSize * 0.5f) / ZoneSize));

        public static Vector3 MiddleOf(int x, int y) => new Vector3(x * ZoneSize, 0f, y * ZoneSize);

        /// <param name="x">Of the square that the player is in.</param>
        /// <param name="y">Of the square that the player is in.</param>
        public static bool IsNear(AreaRectangle town, int x, int y) => !town.IsEmpty && town.DistanceTo(MiddleOf(x, y)) <= NearDistance;

        /// <param name="table">The game only lets a town live when all squares around its table are loaded too.</param>
        public static List<(int X, int Y)> ZonesOf(AreaRectangle town, Vector3 table)
        {
            const int stepsAlongSide = 32;
            AreaRectangle whole = new AreaRectangle(town.Center, town.Width + Margin * 2f, town.Length + Margin * 2f, town.Yaw);
            IEnumerable<int> steps = Enumerable.Range(0, stepsAlongSide + 1);
            (int X, int Y) middle = ZoneAt(table);
            IEnumerable<(int X, int Y)> aroundTable = Enumerable.Range(-1, 3).SelectMany(x => Enumerable.Range(-1, 3).Select(y => (middle.X + x, middle.Y + y)));
            IEnumerable<(int X, int Y)> inTown = steps.SelectMany(x => steps.Select(y => ZoneAt(whole.PointAt((float)x / stepsAlongSide, (float)y / stepsAlongSide))));
            return aroundTable.Concat(town.IsEmpty ? Enumerable.Empty<(int X, int Y)>() : inTown).Distinct().Take(MostZones).ToList();
        }
    }
}
