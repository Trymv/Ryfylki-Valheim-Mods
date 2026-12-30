using HarmonyLib;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>Ovens are turned on and off, and need no wood. Like the hot tub they are on while they have fuel.</summary>
    internal static class OvenSwitch
    {
        /// <summary>Other cooking stations hang over a fire and have no fuel of their own.</summary>
        public static bool IsSwitched(CookingStation station) => QualityOfLifePlugin.Options.FuelSwitches.Value && station.m_useFuel;

        private static bool IsTurnedOn(CookingStation oven) => GameAccess.SavedData(oven)?.GetFloat(ZDOVars.s_fuel) > 0f;

        [HarmonyPatch(typeof(CookingStation), "OnAddFuelSwitch")]
        internal static class UsePatch
        {
            private static bool Prefix(CookingStation __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
            {
                if (!IsSwitched(__instance))
                {
                    return true;
                }

                __result = item == null;
                if (item != null)
                {
                    user.Message(MessageHud.MessageType.Center, SwitchText.NeedsNoFuel);
                    return false;
                }

                bool wasOn = IsTurnedOn(__instance);
                __instance.GetComponentInParent<ZNetView>().ClaimOwnership();
                GameAccess.SavedData(__instance).Set(ZDOVars.s_fuel, wasOn ? 0f : __instance.m_maxFuel);
                return false;
            }
        }

        [HarmonyPatch(typeof(CookingStation), "OnHoverFuelSwitch")]
        internal static class HoverPatch
        {
            private static void Postfix(CookingStation __instance, ref string __result)
            {
                if (IsSwitched(__instance))
                {
                    __result = SwitchText.For(__instance.m_name, IsTurnedOn(__instance));
                }
            }
        }

        /// <summary>Its fuel came for free, so taking the oven down must not give wood.</summary>
        [HarmonyPatch(typeof(CookingStation), "OnDestroyed")]
        internal static class NoFreeWoodPatch
        {
            private static void Prefix(CookingStation __instance)
            {
                if (IsSwitched(__instance) && GameAccess.IsOwner(__instance))
                {
                    GameAccess.SavedData(__instance).Set(ZDOVars.s_fuel, 0f);
                }
            }
        }

        /// <summary>The game only calls this for an oven that is on.</summary>
        [HarmonyPatch(typeof(CookingStation), "UpdateFuel")]
        internal static class KeepFuelPatch
        {
            private static bool Prefix(CookingStation __instance) => !IsSwitched(__instance);
        }
    }
}
