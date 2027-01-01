using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>
    /// The outline of the step block from its end: down the inner wall, along the upper step, down and along the lower step.
    /// It is as long as the outline of the whole block that it replaces, which goes along the top and down the front.
    /// </summary>
    internal static class StepProfile
    {
        /// <summary>Half of the height and thickness of the whole block.</summary>
        public const float Half = 0.5f;

        /// <summary>Height and depth of the lower step. Players walk over edges up to about 0.4 m, but not over the inner wall.</summary>
        public const float LowStep = 0.25f;

        /// <summary>Height of the lower step, and so the lowest place that is changed.</summary>
        public const float Bottom = LowStep - Half;

        /// <summary>Close to an edge the uneven surface is turned little by little, so that the sides still meet.</summary>
        private const float SoftEdge = 0.08f;

        /// <summary>Where the changed part begins and ends.</summary>
        private static readonly float[] s_ends = { 0f, Length };

        /// <summary>Between the upper step and the lower one.</summary>
        private static readonly float[] s_newEdges = { Half + LowStep, Half + (2f * LowStep) };

        /// <summary>The corners of the outline, with the height first.</summary>
        private static readonly Vector2[] s_corners =
        {
            new Vector2(Half, 0f), Vector2.zero, new Vector2(0f, LowStep), new Vector2(Bottom, LowStep), new Vector2(Bottom, Half)
        };

        private const float Length = Half + (3f * LowStep);

        /// <summary>The part of the end that stays, below and behind the steps.</summary>
        public static bool IsInside(Vector3 place) => place.z < 0f || place.y < Bottom || (place.y < 0f && place.z < LowStep);

        /// <summary>Whether a place on the outline belongs to a wall and not to a step.</summary>
        public static bool IsWall(Vector3 place) =>
            Mathf.Min(Mathf.Abs(place.z), Mathf.Abs(place.z - LowStep)) < Mathf.Min(Mathf.Abs(place.y), Mathf.Abs(place.y - Bottom));

        /// <summary>The end of the block bulges, but not beside the steps. The bulge runs out there, as at the edges of a whole block.</summary>
        /// <param name="place">On a part of the block that is not folded.</param>
        public static Vector3 FlattenEnd(Vector3 place, float halfLength)
        {
            float length = Mathf.Abs(place.x);
            if (length > halfLength)
            {
                Vector2 fromEnd = new Vector2(place.y, place.z);
                float toOutline = Enumerable.Range(1, s_corners.Length - 1).Min(corner => DistanceToLine(fromEnd, s_corners[corner - 1], s_corners[corner]));
                place.x = Mathf.Sign(place.x) * Mathf.Lerp(halfLength, length, Soft(toOutline));
            }

            return place;
        }

        /// <param name="along">From the start of the changed part, over the old edge of the block.</param>
        /// <param name="bump">How far the uneven surface sticks out here.</param>
        /// <param name="outwards">How much of the bump is left. The ends of the block have none.</param>
        public static Vector3 PlaceAt(float x, float along, float bump, float outwards)
        {
            // The old edge of the block was worn off, so the bump counts too: both sides must reach the inner corner together.
            float toInnerCorner = Mathf.Max(0f, Mathf.Abs(along - Half) + bump);
            float toOldEdge = Mathf.Min(toInnerCorner, s_ends.Min(end => Mathf.Abs(along - end)));
            float toNewEdge = s_newEdges.Min(edge => Mathf.Abs(along - edge));
            float onOutline = along + (Mathf.Sign(along - Half) * bump * (1f - Soft(toOldEdge)));
            float height = bump * outwards * Soft(Mathf.Min(toOldEdge, toNewEdge));
            if (along < Half)
            {
                return new Vector3(x, Half - Mathf.Min(onOutline, Half), height);
            }

            if (along < s_newEdges[0])
            {
                return new Vector3(x, height, Mathf.Max(onOutline, Half) - Half);
            }

            return along < s_newEdges[1]
                ? new Vector3(x, s_newEdges[0] - onOutline, LowStep + height)
                : new Vector3(x, Bottom + height, onOutline - s_newEdges[1] + LowStep);
        }

        /// <summary>Turns a direction with the part of the block that it belongs to. The wall of the lower step is not turned.</summary>
        public static Vector3 Turn(Vector3 direction, float along)
        {
            if (along < Half)
            {
                return new Vector3(direction.x, -direction.z, direction.y);
            }

            bool isLowWall = along > s_newEdges[0] && along < s_newEdges[1];
            return isLowWall ? direction : new Vector3(direction.x, direction.z, -direction.y);
        }

        private static float DistanceToLine(Vector2 place, Vector2 from, Vector2 to)
        {
            Vector2 line = to - from;
            float share = Mathf.Clamp01(Vector2.Dot(place - from, line) / line.sqrMagnitude);
            return Vector2.Distance(place, from + (line * share));
        }

        private static float Soft(float distance) => Mathf.SmoothStep(0f, 1f, distance / SoftEdge);
    }
}
