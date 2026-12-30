using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>Shift while repairing with the hammer repairs all buildings around the player.</summary>
    [HarmonyPatch(typeof(Player), "Repair")]
    internal static class AreaRepair
    {
        private const int MostAtOnce = 500;
        private const int MostEffects = 10;

        /// <summary>Last, because Building Tools uses the same click for its own tools on the hammer.</summary>
        [HarmonyPriority(Priority.Last)]
        private static bool Prefix(Player __instance, ItemDrop.ItemData toolItem, bool __runOriginal)
        {
            if (!__runOriginal)
            {
                return false;
            }

            if (__instance != Player.m_localPlayer || !QualityOfLifePlugin.Options.AreaRepair.Value || !Keys.IsShiftHeld || !__instance.InPlaceMode())
            {
                return true;
            }

            int repaired = RepairAround(__instance);
            if (repaired > 0)
            {
                PayForOne(__instance, toolItem);
            }

            __instance.Message(MessageHud.MessageType.TopLeft, repaired > 0 ? $"Repaired {repaired} pieces" : "Nothing nearby needs repair");
            return false;
        }

        private static int RepairAround(Player player)
        {
            List<Piece> pieces = new List<Piece>();
            Piece.GetAllPiecesInRadius(player.transform.position, QualityOfLifePlugin.Options.AreaRepairRadius.Value, pieces);
            int repaired = 0;
            foreach (Piece piece in pieces.Where(piece => CanRepair(player, piece)))
            {
                WearNTear wear = piece.GetComponent<WearNTear>();
                if (repaired < MostAtOnce && wear != null && wear.Repair())
                {
                    repaired++;
                    ShowEffect(piece, repaired);
                }
            }

            return repaired;
        }

        private static void ShowEffect(Piece piece, int count)
        {
            if (count <= MostEffects)
            {
                piece.m_placeEffect.Create(piece.transform.position, piece.transform.rotation);
            }
        }

        private static bool CanRepair(Player player, Piece piece)
        {
            bool hasStation = piece.m_craftingStation == null || player.NoCostCheat() || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench)
                || CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name, player.transform.position) != null;
            return hasStation && PrivateArea.CheckAccess(piece.transform.position, 0f, false);
        }

        private static void PayForOne(Player player, ItemDrop.ItemData tool)
        {
            player.UseStamina(GameAccess.BuildStamina(player));
            player.GetZAnim().SetTrigger(tool.m_shared.m_attack.m_attackAnimation);
            if (tool.m_shared.m_useDurability)
            {
                tool.m_durability -= tool.m_shared.m_useDurabilityDrain * Game.m_durabilityRate;
            }
        }
    }
}
