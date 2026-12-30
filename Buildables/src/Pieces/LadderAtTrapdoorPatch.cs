using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>
    /// A ladder close to a trapdoor goes to the middle of one of its sides. The game takes the two closest points instead, which may be
    /// the corner of a floor or the wrong end of a side, and then nobody can climb through.
    /// </summary>
    [HarmonyPatch(typeof(Player), "FindClosestSnapPoints")]
    internal static class LadderAtTrapdoorPatch
    {
        private const float LargestSidewaysMove = 0.6f;
        private const float LargestHeightMove = 0.5f;

        /// <summary>Up to about 25 degrees between the ladder and the side.</summary>
        private const float SameDirection = 0.9f;

        private static readonly List<Transform> s_ladderPoints = new List<Transform>();

        private static void Postfix(Transform ghost, ref Transform a, ref Transform b, ref bool __result, int ___m_manualSnapPoint)
        {
            AdjustablePiece ladder = ghost.GetComponent<AdjustablePiece>();
            bool isUprightLadder = ladder != null && !ladder.IsScaffold && ghost.up.y > SameDirection;
            if (!isUprightLadder || ___m_manualSnapPoint >= 0)
            {
                return;
            }

            // One rail is enough, as the other one follows.
            s_ladderPoints.Clear();
            ghost.GetComponent<Piece>().GetSnapPoints(s_ladderPoints);
            s_ladderPoints.RemoveAll(point => point.localPosition.x > 0f);
            float closest = float.MaxValue;
            foreach (TrapdoorSide side in TrapdoorLid.Built.SelectMany(trapdoor => trapdoor.Sides).Where(side => side.IsAlong(ghost.right, SameDirection)))
            {
                foreach (Transform end in s_ladderPoints)
                {
                    Vector3 middleOfLadder = ghost.position + (ghost.up * end.localPosition.y);
                    Vector3 move = side.Middle - middleOfLadder;
                    bool isClose = new Vector2(move.x, move.z).magnitude < LargestSidewaysMove && Mathf.Abs(move.y) < LargestHeightMove;
                    if (isClose && move.magnitude < closest)
                    {
                        closest = move.magnitude;
                        a = end;
                        b = side.PointClosestTo(end.position + move);
                        __result = true;
                    }
                }
            }
        }
    }
}
