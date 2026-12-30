using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Lines that follow the ground around an area, or the surface where there is water.</summary>
    internal static class Ground
    {
        private const float MetresBetweenPoints = 1f;

        /// <param name="aboveGround">In metres.</param>
        public static Vector3 PointOn(Vector3 point, float aboveGround)
        {
            bool isKnown = ZoneSystem.instance.GetGroundHeight(point, out float height);
            return new Vector3(point.x, Mathf.Max(isKnown ? height : point.y, FishingZone.WaterLevel) + aboveGround, point.z);
        }

        /// <returns>Points from the start to just before the end.</returns>
        public static List<Vector3> LineBetween(Vector3 start, Vector3 end, float aboveGround)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Utils.DistanceXZ(start, end) / MetresBetweenPoints));
            return Enumerable.Range(0, count).Select(i => PointOn(Vector3.Lerp(start, end, (float)i / count), aboveGround)).ToList();
        }

        public static List<Vector3> LineAround(AreaRectangle area, float aboveGround)
        {
            Vector3[] corners = area.Corners();
            return Enumerable.Range(0, corners.Length).SelectMany(i => LineBetween(corners[i], corners[(i + 1) % corners.Length], aboveGround)).ToList();
        }
    }
}
