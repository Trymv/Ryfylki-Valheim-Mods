using System.Linq;
using HarmonyLib;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>Connects armour stands in the world with <see cref="StandLook"/> and <see cref="StandWindow"/>.</summary>
    internal static class StandPatches
    {
        private static bool IsOn => QualityOfLifePlugin.Options.StandWindow.Value;

        private static bool HasAccess(ArmorStand stand) => PrivateArea.CheckAccess(stand.transform.position, 0f, false);

        [HarmonyPatch(typeof(ArmorStand), "Awake")]
        internal static class SwitchPatch
        {
            private static void Postfix(ArmorStand __instance, ZNetView ___m_nview)
            {
                if (___m_nview.GetZDO() == null || StandLook.Of(__instance).Storage == null)
                {
                    return;
                }

                // The simple stand has one switch. The male and female stand have one for each part of the body, and one for the pose.
                foreach (Switch use in __instance.m_slots.Select(slot => slot.m_switch).Append(__instance.m_changePoseSwitch).Where(use => use != null).Distinct())
                {
                    OpenWindowWith(use, __instance);
                }
            }

            private static void OpenWindowWith(Switch use, ArmorStand stand)
            {
                Switch.Callback normalUse = use.m_onUse;
                Switch.TooltipCallback normalText = use.m_onHover;
                use.m_onUse = (caller, user, item) => IsOn ? Use(stand, user, item) : normalUse != null && normalUse(caller, user, item);
                use.m_onHover = () => IsOn ? TextOf(stand) : normalText?.Invoke() ?? string.Empty;
            }

            /// <summary>False for an item from the hotbar, so the number keys do what they do everywhere else.</summary>
            private static bool Use(ArmorStand stand, Humanoid user, ItemDrop.ItemData item)
            {
                if (item != null || user != Player.m_localPlayer)
                {
                    return false;
                }

                if (PrivateArea.CheckAccess(stand.transform.position))
                {
                    StandWindow.Open(stand);
                }

                return true;
            }

            private static string TextOf(ArmorStand stand)
            {
                string action = HasAccess(stand) ? "[<color=yellow><b>$KEY_Use</b></color>] Open" : "$piece_noaccess";
                return Localization.instance.Localize($"{stand.m_name}\n{action}");
            }
        }

        [HarmonyPatch(typeof(ArmorStand), "SetPose")]
        internal static class PosePatch
        {
            private static void Prefix(ArmorStand __instance) => StandLook.Of(__instance).BeforePose();

            private static void Postfix(ArmorStand __instance, int index) => StandLook.Of(__instance).AfterPose(index);
        }

        [HarmonyPatch(typeof(ArmorStand), "SetVisualItem")]
        internal static class LookPatch
        {
            /// <summary>The game shows clothes. The rest depends on each other, so it is shown together.</summary>
            private static bool Prefix(ArmorStand __instance, int index, int itemHash, int variant, out int __state)
            {
                __state = __instance.m_slots[index].m_visualHash;
                StandLook look = StandLook.Of(__instance);
                if (look.Storage == null || look.Storage.IsArmourIndex(index))
                {
                    return true;
                }

                Remember(__instance.m_slots[index], itemHash, variant);
                look.Refresh();
                return false;
            }

            /// <summary>The game looks at these when somebody takes an item while the window is switched off.</summary>
            private static void Remember(ArmorStand.ArmorStandSlot slot, int itemHash, int variant)
            {
                UnityEngine.GameObject prefab = itemHash == 0 ? null : ObjectDB.instance.GetItemPrefab(itemHash);
                slot.m_visualHash = itemHash;
                slot.m_visualVariant = variant;
                slot.m_currentItemName = prefab == null ? string.Empty : prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
            }

            /// <summary>The game forgets the wooden arms inside a chest piece that is taken off.</summary>
            private static void Postfix(ArmorStand __instance, int index, int itemHash, int __state)
            {
                StandLook look = StandLook.Of(__instance);
                if (look.Storage == null)
                {
                    return;
                }

                if (itemHash == 0)
                {
                    GameAccess.UpdateStandSupports(__instance);
                }

                if (index == look.Storage.IndexOf(PlaceKind.Cape) && __instance.m_slots[index].m_visualHash != __state)
                {
                    look.LetCapeFallSoon();
                }

                if (index == look.Storage.IndexOf(PlaceKind.Chest))
                {
                    look.Refresh();
                }
            }
        }

        [HarmonyPatch(typeof(ArmorStand), "UpdateSupports")]
        internal static class StiffArmsPatch
        {
            private static void Postfix(ArmorStand __instance) => StandLook.Of(__instance).HideStiffArms();
        }

        /// <summary>The round menu of a gamepad would offer to attach items too.</summary>
        [HarmonyPatch(typeof(ArmorStand), nameof(ArmorStand.TryGetItems))]
        internal static class RoundMenuPatch
        {
            private static void Postfix(ArmorStand __instance, ref bool __result) => __result &= !IsOn || StandLook.Of(__instance).Storage == null;
        }
    }
}
