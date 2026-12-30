using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Notices what the player builds and removes one piece at a time, so that undo works for it too.</summary>
    internal static class NormalBuilding
    {
        // The height and price of these pieces in Ryfylki - Buildables are chosen for each of them, and would be lost.
        private const string AdjustablePieceClass = "TowerPart";

        private static bool _isPlacing;
        private static bool _isRemoving;
        private static ReplacedPiece _removed;

        private static BuildRunner Runner => BuildingToolsPlugin.Instance.Runner;

        public static void OnPlaced(Player player, PlannedPiece placed, ZDOID id, bool isCheated)
        {
            // The tools use the same method of the game, but remember the whole job themselves.
            if (_isPlacing && !Runner.IsBuilding && HoePieces.IsHoldingHammer(player) && CanBuildAgain(ZNetScene.instance.FindInstance(id)))
            {
                Runner.RememberPlaced(player, placed, id, isCheated);
            }
        }

        private static void OnRemoving(Piece piece)
        {
            if (_isRemoving && _removed == null && piece != null && CanBuildAgain(piece.gameObject))
            {
                _removed = new ReplacedPiece(piece);
            }
        }

        private static bool CanBuildAgain(GameObject pieceObject)
        {
            ZNetView view = pieceObject == null ? null : pieceObject.GetComponent<ZNetView>();
            return view != null && view.IsValid()
                && PieceShapeCatalog.PrefabOf(pieceObject) != null
                && !HasChosenSize(pieceObject);
        }

        /// <summary>True for scaffoldings, ladders and platforms of Ryfylki - Buildables.</summary>
        public static bool HasChosenSize(GameObject pieceObject) => pieceObject.GetComponents<MonoBehaviour>().Any(IsAdjustable);

        private static bool IsAdjustable(MonoBehaviour component)
        {
            Type type = component == null ? null : component.GetType();
            while (type != null && type.Name != AdjustablePieceClass)
            {
                type = type.BaseType;
            }

            return type != null;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
        private static class PlacingPatch
        {
            private static void Prefix(Player __instance) => _isPlacing = __instance == Player.m_localPlayer;

            /// <summary>Also runs after an error.</summary>
            private static void Finalizer() => _isPlacing = false;
        }

        [HarmonyPatch(typeof(Player), "RemovePiece")]
        private static class RemovingPatch
        {
            private static void Prefix(Player __instance)
            {
                _removed = null;
                _isRemoving = __instance == Player.m_localPlayer && HoePieces.IsHoldingHammer(__instance);
            }

            private static void Postfix(Player __instance, bool __result)
            {
                if (__result && _removed != null)
                {
                    Runner.RememberRemoved(__instance, _removed);
                }
            }

            private static void Finalizer()
            {
                _isRemoving = false;
                _removed = null;
            }
        }

        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Remove))]
        private static class NoticeRemovedPiecePatch
        {
            private static void Prefix(WearNTear __instance) => OnRemoving(__instance.GetComponent<Piece>());
        }

        /// <summary>For the few pieces without health. The game gives the materials back right before it removes them.</summary>
        [HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
        private static class NoticeRemovedPieceWithoutHealthPatch
        {
            private static void Prefix(Piece __instance) => OnRemoving(__instance);
        }
    }
}
