using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>The chests, carts and boats near a place that the player is allowed to use.</summary>
    internal static class NearbyChests
    {
        private const int MostChests = 150;
        private static readonly HashSet<Container> s_loaded = new HashSet<Container>();

        public static List<Container> AroundPlayer() => Around(Player.m_localPlayer.transform.position);

        /// <summary>The closest come first.</summary>
        public static List<Container> Around(Vector3 point)
        {
            if (Player.m_localPlayer == null)
            {
                return new List<Container>();
            }

            s_loaded.RemoveWhere(container => container == null);
            float range = QualityOfLifePlugin.Options.ChestRange.Value;
            List<Container> chests = s_loaded.Where(container => DistanceTo(container, point) <= range && CanUse(container))
                .OrderBy(container => DistanceTo(container, point)).Take(MostChests).ToList();
            chests.ForEach(ReadNewContent);
            return chests;
        }

        /// <summary>Only the owner of a chest may save its content, so this must come before every change.</summary>
        public static void PrepareToChange(Container container)
        {
            ZNetView view = GameAccess.ViewOf(container);
            if (!view.IsOwner())
            {
                view.ClaimOwnership();
            }
        }

        public static float DistanceTo(Container container, Vector3 point) => Vector3.Distance(container.transform.position, point);

        /// <summary>Carts and boats come and go, so nothing should end up in one by accident.</summary>
        public static bool IsDistantVehicle(Container container, Vector3 point)
        {
            bool isVehicle = container.GetComponentInParent<Vagon>() != null || container.GetComponentInParent<Ship>() != null;
            return isVehicle && DistanceTo(container, point) > QualityOfLifePlugin.Options.VehicleDistance.Value;
        }

        /// <summary>The game looks for changes by other players once in a second. Older content must not be changed and saved.</summary>
        private static void ReadNewContent(Container container)
        {
            if (container != GameAccess.OpenChest(InventoryGui.instance))
            {
                GameAccess.LoadChest(container);
            }
            else if (!container.IsOwner())
            {
                SharedChest.ReadContent(InventoryGui.instance, container);
            }
        }

        private static bool CanUse(Container container)
        {
            ZNetView view = GameAccess.ViewOf(container);
            return view != null && view.IsValid() && container.GetInventory() != null && IsBuiltByPlayer(container) && !IsOpenElsewhere(container) && IsAllowed(container);
        }

        private static bool IsBuiltByPlayer(Container container)
        {
            Piece piece = container.GetComponentInParent<Piece>();
            return piece != null && piece.IsPlacedByPlayer() && container.GetComponent<TombStone>() == null;
        }

        /// <summary>Open on the PC of another player, who then decides about the content.</summary>
        public static bool IsOpenElsewhere(Container container)
        {
            ZNetView view = GameAccess.ViewOf(container);
            return !view.IsOwner() && view.GetZDO().GetInt(ZDOVars.s_inUse) == 1;
        }

        private static bool IsAllowed(Container container)
        {
            if (container.m_checkGuardStone && !PrivateArea.CheckAccess(container.transform.position, 0f, false))
            {
                return false;
            }

            return container.m_privacy == Container.PrivacySetting.Public || GameAccess.HasChestAccess(container, Player.m_localPlayer.GetPlayerID());
        }

        [HarmonyPatch(typeof(Container), "Awake")]
        internal static class RegisterPatch
        {
            private static void Postfix(Container __instance) => s_loaded.Add(__instance);
        }
    }
}
