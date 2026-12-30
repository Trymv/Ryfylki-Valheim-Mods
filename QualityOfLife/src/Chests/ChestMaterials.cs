using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RyfylkiQualityOfLife.Stations;
using RyfylkiQualityOfLife.World;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>Crafting and building with materials from nearby chests.</summary>
    internal static class ChestMaterials
    {
        private static int s_scopes;
        private static bool s_isShowingChoice;

        private static bool IsOn => QualityOfLifePlugin.Options.CraftFromChests.Value;

        private static bool IsCounting(Inventory inventory) => s_scopes > 0 && Player.m_localPlayer != null && inventory == Player.m_localPlayer.GetInventory();

        /// <summary>Puts one item in the player's inventory when they have none, so the game can go on as normal.</summary>
        public static void FetchOneIfMissing(Humanoid user, ItemDrop wanted)
        {
            if (!IsOn || wanted == null || user != Player.m_localPlayer)
            {
                return;
            }

            string name = wanted.m_itemData.m_shared.m_name;
            if (!user.GetInventory().HaveItem(name))
            {
                ChestStock.MoveToPlayer(Player.m_localPlayer, name, 1);
            }
        }

        /// <summary>While one of these runs, counting the player's items includes the chests.</summary>
        [HarmonyPatch]
        internal static class CountingPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Player), nameof(Player.HaveRequirements), new[] { typeof(Piece), typeof(Player.RequirementMode) });
                yield return AccessTools.Method(typeof(InventoryGui), nameof(InventoryGui.SetupRequirement));
            }

            private static void Prefix(out bool __state)
            {
                __state = IsOn && !s_isShowingChoice;
                s_scopes += __state ? 1 : 0;
            }

            private static void Finalizer(bool __state) => s_scopes -= __state ? 1 : 0;
        }

        /// <summary>Recipes with a choice of one ingredient need the item itself, which only the inventory can give.</summary>
        [HarmonyPatch(typeof(Player), "HaveRequirementItems")]
        internal static class RecipePatch
        {
            private static void Prefix(Recipe piece, out bool __state)
            {
                __state = IsOn && !piece.m_requireOnlyOneIngredient;
                s_scopes += __state ? 1 : 0;
            }

            private static void Finalizer(bool __state) => s_scopes -= __state ? 1 : 0;
        }

        /// <summary>The ingredients shown for such a recipe must not look available either.</summary>
        [HarmonyPatch(typeof(InventoryGui), "SetupRequirementList")]
        internal static class ShowChoicePatch
        {
            private static void Prefix(InventoryGui __instance) => s_isShowingChoice = GameAccess.SelectedRecipe(__instance)?.m_requireOnlyOneIngredient ?? false;

            private static void Finalizer() => s_isShowingChoice = false;
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.CountItems))]
        internal static class CountPatch
        {
            private static void Postfix(Inventory __instance, string name, int quality, ref int __result)
            {
                if (IsCounting(__instance))
                {
                    __result += ChestStock.Count(name, quality);
                }
            }
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.HaveItem), typeof(string), typeof(bool))]
        internal static class HaveItemPatch
        {
            private static void Postfix(Inventory __instance, string name, ref bool __result)
            {
                if (!__result && IsCounting(__instance))
                {
                    __result = ChestStock.Count(name) > 0;
                }
            }
        }

        /// <summary>Takes what the player lacks from the chests. The game then takes the rest from the inventory.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
        internal static class PayPatch
        {
            private static void Prefix(Player __instance, Piece.Requirement[] requirements, int qualityLevel, int itemQuality, int multiplier)
            {
                if (!IsOn || __instance != Player.m_localPlayer || __instance.NoCostCheat())
                {
                    return;
                }

                foreach (Piece.Requirement requirement in requirements)
                {
                    if (requirement.m_resItem != null && IsUsedAtStation(__instance.GetCurrentCraftingStation(), requirement))
                    {
                        TakeMissing(__instance, requirement.m_resItem.m_itemData.m_shared.m_name, requirement.GetAmount(qualityLevel) * multiplier, itemQuality);
                    }
                }
            }

            private static bool IsUsedAtStation(CraftingStation station, Piece.Requirement requirement)
            {
                return station == null ? !requirement.m_upgraderResource : station.m_upgrader == requirement.m_upgraderResource;
            }

            private static void TakeMissing(Player player, string name, int amount, int quality)
            {
                int missing = amount - player.GetInventory().CountItems(name, quality);
                if (missing > 0)
                {
                    ChestStock.Take(name, missing, quality);
                }
            }
        }

        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Interact))]
        internal static class FireFuelPatch
        {
            private static void Prefix(Fireplace __instance, Humanoid user, bool hold)
            {
                float fuel = GameAccess.SavedData(__instance)?.GetFloat(ZDOVars.s_fuel) ?? float.MaxValue;
                if (!hold && !FireSwitch.IsSwitched(__instance) && __instance.m_canRefill && !__instance.m_infiniteFuel && Mathf.CeilToInt(fuel) < __instance.m_maxFuel)
                {
                    FetchOneIfMissing(user, __instance.m_fuelItem);
                }
            }
        }

        [HarmonyPatch(typeof(CookingStation), "OnAddFuelSwitch")]
        internal static class OvenFuelPatch
        {
            private static void Prefix(CookingStation __instance, Humanoid user, ItemDrop.ItemData item)
            {
                float fuel = GameAccess.SavedData(__instance)?.GetFloat(ZDOVars.s_fuel) ?? float.MaxValue;
                if (item == null && !OvenSwitch.IsSwitched(__instance) && fuel <= __instance.m_maxFuel - 1)
                {
                    FetchOneIfMissing(user, __instance.m_fuelItem);
                }
            }
        }
    }
}
