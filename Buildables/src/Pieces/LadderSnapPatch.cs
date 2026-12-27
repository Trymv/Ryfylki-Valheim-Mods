using System.Collections.Generic;
using HarmonyLib;
using RyfylkiBuildables.Building;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>A trapdoor has points that put a ladder in the middle of a side. Floors and walls would only snap wrongly to them.</summary>
    [HarmonyPatch(typeof(Piece), nameof(Piece.GetSnapPoints), typeof(List<Transform>))]
    internal static class LadderSnapPatch
    {
        private static void Postfix(Piece __instance, List<Transform> points)
        {
            if (__instance.GetComponent<TrapdoorLid>() == null)
            {
                return;
            }

            AdjustablePiece held = HeldPiece.Find(Player.m_localPlayer);
            bool isHoldingLadder = held != null && !held.IsScaffold;
            if (!isHoldingLadder)
            {
                points.RemoveAll(point => point.name == TrapdoorModel.LadderSnapPoint);
            }
        }
    }
}
