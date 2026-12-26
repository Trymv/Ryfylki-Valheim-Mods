using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    public static class GridSnapping
    {
        /// <summary>
        /// How far a piece must move, so that one of its points lies where two lines of the grid cross. Uses the
        /// point that is closest to such a place already.
        /// </summary>
        public static Vector2 OffsetToGrid(IEnumerable<Vector2> points, float size)
        {
            return points.Select(point => Closest(point, size) - point).OrderBy(offset => offset.sqrMagnitude).First();
        }

        private static Vector2 Closest(Vector2 point, float size)
        {
            return new Vector2(Mathf.Round(point.x / size), Mathf.Round(point.y / size)) * size;
        }
    }
}
