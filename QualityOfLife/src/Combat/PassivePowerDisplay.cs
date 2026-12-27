using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>A passive power cannot be used, and is shown as passive on the screen and in the list of active effects.</summary>
    internal static class PassivePowerDisplay
    {
        private static bool s_isListing;

        [HarmonyPatch(typeof(Player), nameof(Player.StartGuardianPower))]
        internal static class UsePatch
        {
            private static bool Prefix(Player __instance, ref bool __result)
            {
                if (!PassivePowers.IsChosenPassive(__instance))
                {
                    return true;
                }

                __instance.Message(MessageHud.MessageType.Center, "This power is passive and always works");
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(Hud), "UpdateGuardianPower")]
        internal static class IconPatch
        {
            private static void Postfix(Hud __instance, Player player)
            {
                if (PassivePowers.IsChosenPassive(player))
                {
                    __instance.m_gpIcon.color = Color.white;
                    __instance.m_gpCooldown.text = "Passive";
                }
            }
        }

        /// <summary>
        /// The list shows the passive power under the heading for the chosen power, and not once more at full strength. The field
        /// is changed and not the method that reads it, which is so short that the game has built it into this one.
        /// </summary>
        [HarmonyPatch(typeof(TextsDialog), "AddActiveEffects")]
        internal static class ListPatch
        {
            private static readonly AccessTools.FieldRef<Player, StatusEffect> s_chosenPower = AccessTools.FieldRefAccess<Player, StatusEffect>("m_guardianSE");

            private static void Prefix(out StatusEffect __state)
            {
                Player player = Player.m_localPlayer;
                __state = PassivePowers.IsChosenPassive(player) ? s_chosenPower(player) : null;
                if (__state != null)
                {
                    s_isListing = true;
                    s_chosenPower(player) = null;
                }
            }

            private static void Postfix(List<TextsDialog.TextInfo> ___m_texts, StatusEffect __state)
            {
                StatusEffect passive = __state == null ? null : PassivePowers.FindActive(Player.m_localPlayer.GetSEMan());
                if (passive != null && ___m_texts.Count > 0)
                {
                    string name = $"<color=orange>{Localization.instance.Localize(passive.m_name)}</color>";
                    string heading = $"<color=yellow>{Localization.instance.Localize("$inventory_selectedgp")}</color>";
                    ___m_texts[0].m_text = ___m_texts[0].m_text.Replace(name, $"{heading}\n{name}");
                }
            }

            private static void Finalizer(StatusEffect __state)
            {
                s_isListing = false;
                if (__state != null)
                {
                    s_chosenPower(Player.m_localPlayer) = __state;
                }
            }
        }

        [HarmonyPatch(typeof(SEMan), nameof(SEMan.GetHUDStatusEffects))]
        internal static class AddPassivePatch
        {
            private static void Postfix(SEMan __instance, List<StatusEffect> effects)
            {
                StatusEffect passive = s_isListing ? PassivePowers.FindActive(__instance) : null;
                if (passive != null)
                {
                    effects.Add(passive);
                }
            }
        }
    }
}
