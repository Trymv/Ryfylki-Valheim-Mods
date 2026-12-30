using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>Finds out where a player fits and where there is a floor to stand on.</summary>
    internal static class ClimbSpace
    {
        private const float BodyRadius = 0.3f;
        private const float BodyHeight = 1.85f;
        private const float FloorMargin = 0.06f;
        private const float ChestHeight = 1f;
        private const float HeadHeight = 1.7f;

        /// <summary>Upward part of the normal. Steeper ground makes the player slide.</summary>
        private const float FlattestNormal = 0.7f;

        /// <summary>A place further down this list must be this much closer in height to be chosen.</summary>
        private const float CostOfNextPlace = 0.04f;

        /// <summary>Out from the ladder and to the side, counted from the ladder: on the side of the player.</summary>
        private static readonly Vector2[] s_placesInFront =
        {
            new Vector2(0.55f, 0f), new Vector2(0.9f, 0f), new Vector2(0.55f, 0.85f), new Vector2(0.55f, -0.85f), new Vector2(1.3f, 0f), new Vector2(0.55f, 1.15f), new Vector2(0.55f, -1.15f)
        };

        /// <summary>Behind the ladder, where the floor at the top usually is.</summary>
        private static readonly Vector2[] s_placesBehind = { new Vector2(-0.6f, 0f), new Vector2(-0.95f, 0f), new Vector2(-1.3f, 0f) };

        /// <summary>At equal heights the player stays on the side where they climb.</summary>
        private static readonly Vector2[] s_inFrontFirst = s_placesInFront.Concat(s_placesBehind).ToArray();

        private static readonly Vector2[] s_behindFirst = s_placesBehind.Concat(s_placesInFront).ToArray();

        private static readonly Collider[] s_touched = new Collider[32];
        private static int s_solidLayers;

        public static int SolidLayers
        {
            get
            {
                if (s_solidLayers == 0)
                {
                    s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
                }

                return s_solidLayers;
            }
        }

        /// <param name="feet">Where the player would stand.</param>
        public static bool IsFree(Vector3 feet) => !IsTouching(feet, Vector3.up, FloorMargin);

        /// <summary>Only the upper body, because the ground beside a ladder is often uneven.</summary>
        /// <param name="up">Along the body, which follows the ladder.</param>
        public static bool IsChestFree(Vector3 feet, Vector3 up) => FindObstacle(feet, up, 0.7f) == null;

        /// <summary>The first thing in the way that is not a ladder or an open trapdoor, or null.</summary>
        public static Collider FindObstacle(Vector3 feet, Vector3 up) => FindObstacle(feet, up, FloorMargin);

        /// <param name="from">The part of the body below this height does not count.</param>
        private static Collider FindObstacle(Vector3 feet, Vector3 up, float from)
        {
            int count = Touch(feet, up, from);
            for (int i = 0; i < count; i++)
            {
                if (!IsLadder(s_touched[i]) && !HatchPassage.IsOpenPart(s_touched[i]))
                {
                    return s_touched[i];
                }
            }

            return null;
        }

        /// <param name="outward">From the ladder to the side where the player climbs.</param>
        /// <param name="lowest">How far below the feet the floor may be, as a negative number.</param>
        /// <param name="highest">How far above the feet the floor may be.</param>
        /// <param name="isAtTop">True when the player climbed all the way up, and wants to get over to the other side.</param>
        /// <returns>The floor that is closest in height, or null when there is none.</returns>
        public static Vector3? FindStandingPlace(Vector3 ladder, Vector3 feet, Vector3 outward, float lowest, float highest, bool isAtTop)
        {
            Vector2[] places = isAtTop ? s_behindFirst : s_inFrontFirst;
            Vector3 flatOutward = Vector3.ProjectOnPlane(outward, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flatOutward);
            Vector3? best = null;
            float bestCost = float.MaxValue;
            for (int i = 0; i < places.Length; i++)
            {
                Vector3 place = new Vector3(ladder.x, feet.y, ladder.z) + (flatOutward * places[i].x) + (side * places[i].y);
                foreach (Vector3 floor in FindFloors(place, lowest, highest))
                {
                    float cost = Mathf.Abs(floor.y - feet.y) + (i * CostOfNextPlace);
                    if (cost < bestCost && IsFree(floor) && IsWayFree(feet, floor))
                    {
                        best = floor;
                        bestCost = cost;
                    }
                }
            }

            return best;
        }

        private static IEnumerable<Vector3> FindFloors(Vector3 place, float lowest, float highest)
        {
            Vector3 start = place + (Vector3.up * highest);
            RaycastHit[] hits = Physics.RaycastAll(start, Vector3.down, highest - lowest, SolidLayers, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (hit.normal.y > FlattestNormal && !IsLadder(hit.collider))
                {
                    yield return hit.point;
                }
            }
        }

        /// <summary>Up or down beside the ladder first and then sideways, so nobody comes through a wall or a closed trapdoor.</summary>
        private static bool IsWayFree(Vector3 feet, Vector3 floor)
        {
            float height = Mathf.Max(feet.y, floor.y);
            Vector3 chest = new Vector3(feet.x, height + ChestHeight, feet.z);
            Vector3 head = new Vector3(feet.x, height + HeadHeight, feet.z);
            Vector3 chestAtFloor = new Vector3(floor.x, height + ChestHeight, floor.z);
            return IsLineFree(feet + (Vector3.up * ChestHeight), head) && IsLineFree(chest, chestAtFloor) && IsLineFree(chestAtFloor, floor + (Vector3.up * BodyRadius));
        }

        private static bool IsLineFree(Vector3 from, Vector3 to)
        {
            Vector3 line = to - from;
            RaycastHit[] hits = Physics.RaycastAll(from, line, line.magnitude, SolidLayers, QueryTriggerInteraction.Ignore);
            return Array.TrueForAll(hits, hit => IsLadder(hit.collider));
        }

        private static bool IsTouching(Vector3 feet, Vector3 up, float from)
        {
            int count = Touch(feet, up, from);
            bool isTouching = false;
            for (int i = 0; i < count && !isTouching; i++)
            {
                isTouching = !IsLadder(s_touched[i]);
            }

            return isTouching;
        }

        private static int Touch(Vector3 feet, Vector3 up, float from)
        {
            Vector3 low = feet + (up * (from + BodyRadius));
            Vector3 high = feet + (up * (BodyHeight - BodyRadius));
            return Physics.OverlapCapsuleNonAlloc(low, high, BodyRadius, s_touched, SolidLayers, QueryTriggerInteraction.Ignore);
        }

        private static bool IsLadder(Collider collider) => collider.GetComponent<ClimbableLadder>() != null;
    }
}
