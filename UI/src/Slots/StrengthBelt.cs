using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RyfylkiUI.Slots
{
    /// <summary>
    /// The strength belt has a place of its own, so it can be worn together with a Wisplight, a wishbone and similar. The
    /// game has one field for all of these. While the game puts the belt on or takes it off, that field is lent to the belt.
    /// </summary>
    internal static class StrengthBelt
    {
        private const string BeltName = "$item_beltstrength";

        private static ItemDrop.ItemData s_worn;
        private static Player s_wearer;
        private static StatusEffect s_effect;
        private static bool s_isFieldLent;

        public static bool IsOn => UiPlugin.Options.BeltSlot.Value && !OldQualityOfLife.IsInstalled;

        private static ItemDrop.ItemData Worn => s_wearer != null && s_wearer == Player.m_localPlayer ? s_worn : null;

        public static bool IsBelt(ItemDrop.ItemData item) => item != null && item.m_shared.m_name == BeltName;

        /// <summary>Follows the setting, and takes the belt off when it is no longer in the inventory.</summary>
        public static void Update(Player player)
        {
            if (player.InAttack() || player.InDodge() || player.IsSwimming())
            {
                return;
            }

            ItemDrop.ItemData utility = GameAccess.UtilityItem(player);
            if (Worn != null && (!IsOn || !player.GetInventory().ContainsItem(Worn)))
            {
                player.UnequipItem(Worn, false);
            }
            else if (IsOn && Worn == null && IsBelt(utility))
            {
                player.UnequipItem(utility, false);
                player.EquipItem(utility, false);
            }
        }

        private static void LendField(Player player, out ItemDrop.ItemData other)
        {
            other = GameAccess.UtilityItem(player);
            GameAccess.UtilityItem(player) = Worn;
            s_worn = null;
            s_wearer = player;
            s_isFieldLent = true;
        }

        private static void TakeFieldBack(Player player, ItemDrop.ItemData other)
        {
            s_worn = GameAccess.UtilityItem(player);
            GameAccess.UtilityItem(player) = other;
            s_isFieldLent = false;
            GameAccess.SetupEquipment(player);
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
        internal static class EquipPatch
        {
            internal struct Loan
            {
                public bool IsLent;
                public ItemDrop.ItemData Other;
            }

            private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out Loan __state)
            {
                __state = new Loan { IsLent = IsOn && !s_isFieldLent && IsBelt(item) && __instance == Player.m_localPlayer && GameAccess.UtilityItem(__instance) != item };
                if (__state.IsLent)
                {
                    LendField((Player)__instance, out __state.Other);
                }
            }

            private static void Finalizer(Humanoid __instance, Loan __state)
            {
                if (__state.IsLent)
                {
                    TakeFieldBack((Player)__instance, __state.Other);
                }
            }
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UnequipItem))]
        internal static class UnequipPatch
        {
            private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out EquipPatch.Loan __state)
            {
                __state = new EquipPatch.Loan { IsLent = item != null && !s_isFieldLent && __instance == Player.m_localPlayer && item == Worn };
                if (__state.IsLent)
                {
                    LendField((Player)__instance, out __state.Other);
                }
            }

            private static void Finalizer(Humanoid __instance, EquipPatch.Loan __state)
            {
                if (__state.IsLent)
                {
                    TakeFieldBack((Player)__instance, __state.Other);
                }
            }
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.IsItemEquiped))]
        internal static class IsEquippedPatch
        {
            private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result)
            {
                __result |= item != null && item == Worn && __instance == Player.m_localPlayer;
            }
        }

        /// <summary>Death takes the belt off like everything else.</summary>
        [HarmonyPatch]
        internal static class UnequipAllPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Humanoid), nameof(Humanoid.UnequipAllItems));
                yield return AccessTools.Method(typeof(Player), nameof(Player.UnequipDeathDropItems));
            }

            private static void Postfix(Humanoid __instance)
            {
                if (__instance == Player.m_localPlayer && Worn != null)
                {
                    __instance.UnequipItem(Worn, false);
                }
            }
        }

        [HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
        internal static class EffectPatch
        {
            /// <summary>The other item is missing from its field for a moment, which must not end its effect.</summary>
            private static bool Prefix(Humanoid __instance) => !s_isFieldLent || __instance != Player.m_localPlayer;

            private static void Postfix(Humanoid __instance, HashSet<StatusEffect> ___m_equipmentStatusEffects)
            {
                if (s_isFieldLent || __instance != Player.m_localPlayer)
                {
                    return;
                }

                SEMan effects = __instance.GetSEMan();
                StatusEffect wanted = Worn?.m_shared.m_equipStatusEffect;
                if (s_effect != null && s_effect != wanted && !___m_equipmentStatusEffects.Contains(s_effect))
                {
                    effects.RemoveStatusEffect(s_effect.NameHash());
                }

                if (wanted != null && !effects.HaveStatusEffect(wanted.NameHash()))
                {
                    effects.AddStatusEffect(wanted);
                }

                s_effect = wanted;
            }
        }

        /// <summary>The game can show one of the two on the body. The belt is shown when there is nothing else.</summary>
        [HarmonyPatch(typeof(Humanoid), "SetupVisEquipment")]
        internal static class LookPatch
        {
            private static void Postfix(Humanoid __instance, VisEquipment visEq)
            {
                if (__instance == Player.m_localPlayer && Worn != null && GameAccess.UtilityItem(__instance) == null)
                {
                    visEq.SetUtilityItem(Worn.m_dropPrefab.name.GetStableHashCode());
                }
            }
        }
    }
}
