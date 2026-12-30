using HarmonyLib;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>
    /// Fires and torches are turned on and off, and need no fuel. A fire is off when it has no fuel, so it can still be lit
    /// with wood when this setting or the mod is gone. The few fires that the game itself can turn off keep the game's way.
    /// </summary>
    internal static class FireSwitch
    {
        private const int StateOn = 1;

        public static bool IsSwitched(Fireplace fire)
        {
            return QualityOfLifePlugin.Options.FuelSwitches.Value && !fire.m_infiniteFuel && (fire.m_canRefill || fire.m_canTurnOff);
        }

        private static bool IsTurnedOn(Fireplace fire, ZDO data)
        {
            return data.GetFloat(ZDOVars.s_fuel) > 0f && (!fire.m_canTurnOff || data.GetInt(ZDOVars.s_state, StateOn) == StateOn);
        }

        private static void Switch(Fireplace fire)
        {
            ZNetView view = fire.GetComponentInParent<ZNetView>();
            view.ClaimOwnership();
            ZDO data = view.GetZDO();
            bool turnsOn = !IsTurnedOn(fire, data);
            data.Set(ZDOVars.s_fuel, turnsOn || fire.m_canTurnOff ? fire.m_maxFuel : 0f);
            if (fire.m_canTurnOff)
            {
                view.InvokeRPC("RPC_ToggleOn");
                return;
            }

            if (turnsOn)
            {
                fire.m_fuelAddedEffects.Create(fire.transform.position, fire.transform.rotation);
            }

            GameAccess.ShowFireState(fire);
        }

        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Interact))]
        internal static class UsePatch
        {
            private static bool Prefix(Fireplace __instance, bool hold, ref bool __result)
            {
                if (!IsSwitched(__instance) || GameAccess.SavedData(__instance) == null)
                {
                    return true;
                }

                __result = !hold;
                if (!hold)
                {
                    Switch(__instance);
                }

                return false;
            }
        }

        /// <summary>Wood from the hotbar would light a fire that is turned off. Fireworks can still be thrown in.</summary>
        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.UseItem))]
        internal static class UseItemPatch
        {
            private static bool Prefix(Fireplace __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
            {
                bool isFuel = __instance.m_fuelItem != null && item.m_shared.m_name == __instance.m_fuelItem.m_itemData.m_shared.m_name;
                if (!isFuel || !IsSwitched(__instance))
                {
                    return true;
                }

                user.Message(MessageHud.MessageType.Center, SwitchText.NeedsNoFuel);
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(Fireplace __instance, ref string __result)
            {
                ZDO data = GameAccess.SavedData(__instance);
                if (data != null && IsSwitched(__instance))
                {
                    __result = SwitchText.For(__instance.m_name, IsTurnedOn(__instance, data));
                }
            }
        }

        [HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
        internal static class KeepFuelPatch
        {
            private static void Prefix(Fireplace __instance)
            {
                if (!IsSwitched(__instance) || !GameAccess.IsOwner(__instance))
                {
                    return;
                }

                ZDO data = GameAccess.SavedData(__instance);
                if (data.GetFloat(ZDOVars.s_fuel) > 0f || __instance.m_canTurnOff)
                {
                    // Without time passed, a fire you come back to after many days does not burn out at once.
                    data.Set(ZDOVars.s_lastTime, ZNet.instance.GetTime().Ticks);
                    data.Set(ZDOVars.s_fuel, __instance.m_maxFuel);
                }
            }
        }
    }
}
