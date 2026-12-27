using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>Larger smelters, and filling them by hand: with materials from chests, and completely while holding Shift.</summary>
    internal static class SmelterFilling
    {
        private static bool IsFillingAll => QualityOfLifePlugin.Options.FillStations.Value && Keys.IsShiftHeld;

        [HarmonyPatch(typeof(Smelter), "Awake")]
        internal static class SizePatch
        {
            private static void Prefix(Smelter __instance)
            {
                if (QualityOfLifePlugin.Options.LargerSmelters.Value && SmelterKind.IsSmelterOrKiln(__instance))
                {
                    float factor = QualityOfLifePlugin.Options.SmelterSize.Value;
                    __instance.m_maxOre = Mathf.RoundToInt(__instance.m_maxOre * factor);
                    __instance.m_maxFuel = Mathf.RoundToInt(__instance.m_maxFuel * factor);
                }
            }
        }

        [HarmonyPatch(typeof(Smelter), "FindCookableItem")]
        internal static class WoodChoicePatch
        {
            private static bool Prefix(Smelter __instance, Inventory inventory, ref ItemDrop.ItemData __result)
            {
                if (!QualityOfLifePlugin.Options.FillStations.Value || !SmelterKind.IsKiln(__instance))
                {
                    return true;
                }

                ItemDrop wood = SmelterKind.UsableOres(__instance).Find(ore => inventory.HaveItem(SmelterKind.NameOf(ore)));
                __result = wood == null ? null : inventory.GetItem(SmelterKind.NameOf(wood));
                return false;
            }
        }

        [HarmonyPatch(typeof(Smelter), "OnAddOre")]
        internal static class AddOrePatch
        {
            private static void Prefix(Smelter __instance, Humanoid user, ItemDrop.ItemData item, out ItemDrop.ItemData __state)
            {
                bool isFull = GameAccess.GetQueueSize(__instance) >= __instance.m_maxOre;
                if (item == null && !isFull && GameAccess.FindOre(__instance, user.GetInventory()) == null)
                {
                    ItemDrop inChests = SmelterKind.UsableOres(__instance).Find(ore => ChestStock.Count(SmelterKind.NameOf(ore)) > 0);
                    ChestMaterials.FetchOneIfMissing(user, inChests);
                }

                __state = item ?? GameAccess.FindOre(__instance, user.GetInventory());
                PrepareToFill(__instance);
            }

            private static void Postfix(Smelter __instance, Humanoid user, bool __result, ItemDrop.ItemData __state)
            {
                if (!__result || !IsFillingAll || !GameAccess.IsOwner(__instance))
                {
                    return;
                }

                int room = __instance.m_maxOre - GameAccess.GetQueueSize(__instance);
                int added = TakeFromUser(user, __state.m_shared.m_name, room);
                for (int i = 0; i < added; i++)
                {
                    GameAccess.QueueOre(__instance, __state.m_dropPrefab.name, __state.m_cheated);
                }
            }
        }

        [HarmonyPatch(typeof(Smelter), "OnAddFuel")]
        internal static class AddFuelPatch
        {
            private static void Prefix(Smelter __instance, Humanoid user, ItemDrop.ItemData item)
            {
                if (HotTubSwitch.IsSwitched(__instance))
                {
                    return;
                }

                if (item == null && GameAccess.GetFuel(__instance) <= __instance.m_maxFuel - 1)
                {
                    ChestMaterials.FetchOneIfMissing(user, __instance.m_fuelItem);
                }

                PrepareToFill(__instance);
            }

            private static void Postfix(Smelter __instance, Humanoid user, bool __result)
            {
                if (!__result || !IsFillingAll || !GameAccess.IsOwner(__instance) || HotTubSwitch.IsSwitched(__instance))
                {
                    return;
                }

                float fuel = GameAccess.GetFuel(__instance);
                int added = TakeFromUser(user, SmelterKind.NameOf(__instance.m_fuelItem), Mathf.FloorToInt(__instance.m_maxFuel - fuel));
                GameAccess.SetFuel(__instance, fuel + added);
            }
        }

        [HarmonyPatch]
        internal static class HintPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Smelter), "OnHoverAddOre");
                yield return AccessTools.Method(typeof(Smelter), "OnHoverAddFuel");
            }

            private static void Postfix(Smelter __instance, ref string __result)
            {
                if (QualityOfLifePlugin.Options.FillStations.Value && !HotTubSwitch.IsSwitched(__instance))
                {
                    __result += Localization.instance.Localize("\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Fill completely");
                }
            }
        }

        /// <summary>Many items are written straight to the saved data, because the game's way plays a sound for each.</summary>
        private static void PrepareToFill(Smelter smelter)
        {
            if (IsFillingAll)
            {
                smelter.GetComponentInParent<ZNetView>().ClaimOwnership();
            }
        }

        private static int TakeFromUser(Humanoid user, string name, int most)
        {
            int carried = Mathf.Clamp(user.GetInventory().CountItems(name), 0, Mathf.Max(0, most));
            if (carried > 0)
            {
                user.GetInventory().RemoveItem(name, carried);
            }

            int missing = most - carried;
            bool canUseChests = missing > 0 && QualityOfLifePlugin.Options.CraftFromChests.Value;
            return carried + (canUseChests ? ChestStock.Take(name, missing) : 0);
        }
    }
}
