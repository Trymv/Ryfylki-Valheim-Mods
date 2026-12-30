using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildables.Geometry;
using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>Makes trapdoors easy to climb through. The opening is larger for climbers than it looks, but a closed lid still stops them.</summary>
    internal static class HatchPassage
    {
        private const float BodyHeight = 1.85f;

        /// <summary>From a trapdoor to the end of a ladder.</summary>
        private const float LargestGap = 0.6f;

        private const float LargestDistance = 0.8f;

        /// <summary>A ladder in the middle of a trapdoor has no better side.</summary>
        private const float SmallestDistance = 0.1f;

        /// <summary>The upward part of the direction. Trapdoors in a slope or wall are left alone.</summary>
        private const float FlattestTrapdoor = 0.9f;

        /// <summary>The frame, and the lid when it is open.</summary>
        public static bool IsOpenPart(Collider collider)
        {
            TrapdoorLid trapdoor = collider.GetComponentInParent<TrapdoorLid>();
            return trapdoor != null && (trapdoor.IsRoomToPass || !collider.transform.IsChildOf(trapdoor.Lid));
        }

        /// <summary>Moves a place on a ladder sideways, so that the body fits through a trapdoor there.</summary>
        /// <param name="up">Along the ladder.</param>
        public static Vector3 MoveInto(Vector3 feet, Vector3 up)
        {
            Vector3 best = Vector3.zero;
            float bestShare = 0f;
            foreach (TrapdoorLid trapdoor in TrapdoorLid.Built)
            {
                Transform hatch = trapdoor.transform;
                float height = (hatch.position.y - feet.y) / up.y;
                float share = HatchGap.ShareOfMove(height, BodyHeight);
                if (share > bestShare && hatch.up.y > FlattestTrapdoor)
                {
                    Vector3 offset = hatch.InverseTransformPoint(feet + (up * height));
                    Vector2 move = HatchGap.FindMove(new Vector2(offset.x, offset.z));
                    if (move != Vector2.zero)
                    {
                        best = hatch.TransformDirection(new Vector3(move.x, 0f, move.y)) * share;
                        bestShare = share;
                    }
                }
            }

            return feet + best;
        }

        /// <summary>The side of a ladder where a trapdoor is, or null when there is none at this ladder and those above and below it.</summary>
        public static Vector3? FindSide(ClimbableLadder ladder, Vector3 feet)
        {
            Vector3 front = ladder.transform.forward;
            float lowest = LastOf(ladder, front, false).Bottom.y - LargestGap;
            float highest = LastOf(ladder, front, true).Top.y + LargestGap;
            bool isPlayerInFront = Vector3.Dot(feet - ladder.Bottom, front) >= 0f;
            List<Vector3> trapdoors = TrapdoorLid.Built
                .Select(trapdoor => trapdoor.transform.position)
                .Where(place => place.y > lowest && place.y < highest && IsBeside(ladder, place))
                .ToList();
            if (trapdoors.Count == 0)
            {
                return null;
            }

            // With one on each side at the same height, the player chooses.
            Vector3 closest = trapdoors
                .OrderBy(place => Mathf.Round(Mathf.Abs(place.y - feet.y)))
                .ThenBy(place => DistanceInFront(ladder, place) > 0f == isPlayerInFront ? 0 : 1)
                .First();
            return DistanceInFront(ladder, closest) > 0f ? front : -front;
        }

        private static ClimbableLadder LastOf(ClimbableLadder ladder, Vector3 outward, bool isUpwards)
        {
            ClimbableLadder last = ladder;
            ClimbableLadder next = ladder;
            while (next != null)
            {
                last = next;
                next = isUpwards ? last.FindAbove(outward) : last.FindBelow(outward);
            }

            return last;
        }

        private static bool IsBeside(ClimbableLadder ladder, Vector3 trapdoor)
        {
            return FromLadder(ladder, trapdoor).magnitude < LargestDistance && Mathf.Abs(DistanceInFront(ladder, trapdoor)) > SmallestDistance;
        }

        private static float DistanceInFront(ClimbableLadder ladder, Vector3 trapdoor) => Vector3.Dot(FromLadder(ladder, trapdoor), ladder.transform.forward);

        /// <summary>From the ladder, or the line where it would continue, to a trapdoor at the same height.</summary>
        private static Vector3 FromLadder(ClimbableLadder ladder, Vector3 trapdoor)
        {
            return trapdoor - (ladder.Bottom + (ladder.Up * ((trapdoor.y - ladder.Bottom.y) / ladder.Up.y)));
        }
    }
}
