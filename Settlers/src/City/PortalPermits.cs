using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.Logic;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// Lets metals and other heavy things through portals after research. Portals are far away from the town, so this is saved
    /// as keys of the world, which every computer knows.
    /// </summary>
    internal static class PortalPermits
    {
        /// <summary>Saved in worlds: never change this. The rank follows it.</summary>
        private const string Key = "ryfylki_portals_";

        /// <summary>From 0.</summary>
        public static int Rank => ZoneSystem.instance == null ? 0 : Enumerable.Range(1, PortalTiers.Highest).TakeWhile(rank => ZoneSystem.instance.GetGlobalKey(Key + rank)).Count();

        public static void Raise() => ZoneSystem.instance.SetGlobalKey(Key + (Rank + 1));

        /// <summary>For the whole world.</summary>
        public static void RemoveAll() => Enumerable.Range(1, PortalTiers.Highest).Select(rank => Key + rank).Where(ZoneSystem.instance.GetGlobalKey).ToList().ForEach(ZoneSystem.instance.RemoveGlobalKey);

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
