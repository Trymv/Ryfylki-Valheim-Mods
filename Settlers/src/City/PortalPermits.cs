using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.Logic;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// Lets metals and other heavy things through portals after research. Portals are far away from the town, so this
    /// counts for the whole world.
    /// </summary>
    internal static class PortalPermits
    {
        public static WorldResearch Research { get; } = new WorldResearch("ryfylki_portals_", PortalTiers.Highest);

        /// <summary>From 0.</summary>
        public static int Rank => Research.Rank;

        /// <summary>The game asks each item whether it may go through, also for the sign on its picture.</summary>
        public static void Apply(Inventory inventory)
        {
            int allowed = Rank;
            foreach (ItemDrop.ItemData item in inventory.GetAllItems().Where(item => item.m_dropPrefab != null))
            {
                int needed = PortalTiers.RankFor(item.m_dropPrefab.name);
                if (needed > 0)
                {
                    item.m_shared.m_teleportable = needed <= allowed;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.IsTeleportable))]
    internal static class PortalItemsPatch
    {
        private static void Prefix(Inventory __instance) => PortalPermits.Apply(__instance);
    }

    [HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
    internal static class PortalSignPatch
    {
        private static void Prefix(Inventory ___m_inventory)
        {
            if (___m_inventory != null)
            {
                PortalPermits.Apply(___m_inventory);
            }
        }
    }
}
