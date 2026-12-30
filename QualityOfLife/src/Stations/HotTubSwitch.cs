using HarmonyLib;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>The hot tub is turned on and off, and needs no wood. It is on while it has fuel.</summary>
    internal static class HotTubSwitch
    {
        /// <summary>The game builds the hot tub as a smelter that only takes fuel.</summary>
        public static bool IsSwitched(Smelter smelter) => IsOn && smelter.m_maxOre == 0 && smelter.m_maxFuel > 0;

        private static bool IsOn => QualityOfLifePlugin.Options.HotTubSwitch.Value || QualityOfLifePlugin.Options.FuelSwitches.Value;

        private static bool IsTurnedOn(Smelter tub) => GameAccess.GetFuel(tub) > 0f;

        [HarmonyPatch(typeof(Smelter), "OnAddFuel")]
        internal static class UsePatch
        {
            private static bool Prefix(Smelter __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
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

                __instance.GetComponentInParent<ZNetView>().ClaimOwnership();
                GameAccess.SetFuel(__instance, IsTurnedOn(__instance) ? 0f : __instance.m_maxFuel);
                return false;
            }
        }

        [HarmonyPatch(typeof(Smelter), "OnHoverAddFuel")]
        internal static class HoverPatch
        {
            private static void Postfix(Smelter __instance, ref string __result)
            {
                if (IsSwitched(__instance))
                {
                    __result = SwitchText.For(__instance.m_name, IsTurnedOn(__instance));
                }
            }
        }

        /// <summary>Its fuel came for free, so taking the tub down must not give wood.</summary>
        [HarmonyPatch(typeof(Smelter), "OnDestroyed")]
        internal static class NoFreeWoodPatch
        {
            private static void Prefix(Smelter __instance)
            {
                if (IsSwitched(__instance) && GameAccess.IsOwner(__instance))
                {
                    GameAccess.SetFuel(__instance, 0f);
                }
            }
        }

        [HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
        internal static class KeepFuelPatch
        {
            private static void Prefix(Smelter __instance, out bool __state)
            {
                __state = IsSwitched(__instance) && GameAccess.IsOwner(__instance) && IsTurnedOn(__instance);
            }

            private static void Postfix(Smelter __instance, bool __state)
            {
                if (__state && GameAccess.GetFuel(__instance) < __instance.m_maxFuel - 1)
                {
                    GameAccess.SetFuel(__instance, __instance.m_maxFuel);
                }
            }
        }
    }
}
