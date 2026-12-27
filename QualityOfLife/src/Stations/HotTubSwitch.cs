using HarmonyLib;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>The hot tub is turned on and off, and needs no wood. It is on while it has fuel.</summary>
    internal static class HotTubSwitch
    {
        /// <summary>The game builds the hot tub as a smelter that only takes fuel.</summary>
        public static bool IsSwitched(Smelter smelter) => QualityOfLifePlugin.Options.HotTubSwitch.Value && smelter.m_maxOre == 0 && smelter.m_maxFuel > 0;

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
                    user.Message(MessageHud.MessageType.Center, "It needs no fuel");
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
                    bool isOn = IsTurnedOn(__instance);
                    __result = Localization.instance.Localize($"{__instance.m_name} ({(isOn ? "On" : "Off")})\n[<color=yellow><b>$KEY_Use</b></color>] Turn {(isOn ? "off" : "on")}");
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
