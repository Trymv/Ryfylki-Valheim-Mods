using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>Ctrl + E turns a ballista off and on. While it is off it keeps its missiles, but does not aim or fire.</summary>
    internal static class BallistaSwitch
    {
        private static readonly int s_offKey = "RyfylkiBallistaOff".GetStableHashCode();
        private static bool s_isPretendingEmpty;

        private static bool IsOn => QualityOfLifePlugin.Options.BallistaSwitch.Value;

        /// <summary>Whether the use key now means on and off instead of loading.</summary>
        public static bool IsAsked(Turret ballista) => Keys.IsCtrlHeld && CanSwitch(ballista);

        private static bool CanSwitch(Turret ballista) => IsOn && BallistaFilling.NeedsAmmo(ballista) && GameAccess.SavedData(ballista) != null;

        private static bool IsTurnedOff(Turret ballista) => CanSwitch(ballista) && GameAccess.SavedData(ballista).GetBool(s_offKey);

        private static void Switch(Turret ballista, Humanoid user)
        {
            if (!PrivateArea.CheckAccess(ballista.transform.position))
            {
                user.Message(MessageHud.MessageType.Center, "$msg_privatezone");
                return;
            }

            bool turnsOff = !IsTurnedOff(ballista);
            ballista.GetComponentInParent<ZNetView>().ClaimOwnership();
            GameAccess.SavedData(ballista).Set(s_offKey, turnsOff);
            user.Message(MessageHud.MessageType.Center, $"{ballista.m_name}: {(turnsOff ? "off" : "on")}");
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.Interact))]
        internal static class UsePatch
        {
            private static bool Prefix(Turret __instance, Humanoid character, bool hold, ref bool __result)
            {
                if (character != Player.m_localPlayer || !IsAsked(__instance))
                {
                    return true;
                }

                __result = !hold;
                if (!hold)
                {
                    Switch(__instance, character);
                }

                return false;
            }
        }

        [HarmonyPatch(typeof(Turret), "UpdateAttack")]
        internal static class HoldFirePatch
        {
            private static bool Prefix(Turret __instance) => !IsTurnedOff(__instance);
        }

        /// <summary>A ballista without missiles forgets its target and lowers its bow, which is also right for one that is off.</summary>
        [HarmonyPatch]
        internal static class RestPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Turret), "UpdateTarget");
                yield return AccessTools.Method(typeof(Turret), "UpdateTurretRotation");
            }

            private static void Prefix(Turret __instance) => s_isPretendingEmpty = IsTurnedOff(__instance);

            private static void Finalizer() => s_isPretendingEmpty = false;
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.HasAmmo))]
        internal static class PretendEmptyPatch
        {
            private static void Postfix(ref bool __result) => __result &= !s_isPretendingEmpty;
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(Turret __instance, ref string __result)
            {
                if (string.IsNullOrEmpty(__result) || !CanSwitch(__instance) || !PrivateArea.CheckAccess(__instance.transform.position, 0f, false))
                {
                    return;
                }

                bool isOff = IsTurnedOff(__instance);
                string state = isOff ? "\n<color=orange>Turned off</color>" : string.Empty;
                __result += Localization.instance.Localize($"\n[<color=yellow><b>Ctrl + $KEY_Use</b></color>] Turn {(isOff ? "on" : "off")}{state}");
            }
        }

        /// <summary>Ctrl is also the key for crouching.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
        internal static class NoCrouchPatch
        {
            private static void Prefix(Player __instance, ref bool crouch) => crouch = crouch && !IsLookingAtBallista(__instance);

            private static bool IsLookingAtBallista(Player player)
            {
                GameObject seen = player == Player.m_localPlayer ? player.GetHoverObject() : null;
                Turret ballista = seen == null ? null : seen.GetComponentInParent<Turret>();
                return ballista != null && IsAsked(ballista);
            }
        }
    }
}
