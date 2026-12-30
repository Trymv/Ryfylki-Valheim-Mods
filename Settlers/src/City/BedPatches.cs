using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.City
{
    /// <summary>Knows which settler sleeps in a bed.</summary>
    internal static class BedOwners
    {
        /// <returns>The name, or null.</returns>
        public static string Find(Bed bed)
        {
            long bedId = ObjectId.Of(bed);
            return bedId == 0L ? null : Cities.All.SelectMany(table => table.Record.Settlers).FirstOrDefault(settler => settler.BedId == bedId)?.Name;
        }
    }

    [HarmonyPatch(typeof(Bed), nameof(Bed.GetHoverText))]
    internal static class BedNamePatch
    {
        private static void Postfix(Bed __instance, ref string __result)
        {
            string owner = BedOwners.Find(__instance);
            __result = owner == null ? __result : Localization.instance.Localize($"$piece_bed\nClaimed by {owner}");
        }
    }

    [HarmonyPatch(typeof(Bed), nameof(Bed.Interact))]
    internal static class BedOfSettlerPatch
    {
        private static bool Prefix(Bed __instance, Humanoid human, bool repeat, ref bool __result)
        {
            string owner = BedOwners.Find(__instance);
            if (owner == null)
            {
                return true;
            }

            __result = false;
            if (!repeat)
            {
                human.Message(MessageHud.MessageType.Center, $"This is the bed of {owner}");
            }

            return false;
        }
    }
}
