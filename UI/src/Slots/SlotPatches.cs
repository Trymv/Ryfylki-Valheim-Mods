using System.Linq;
using HarmonyLib;

namespace RyfylkiUI.Slots
{
    /// <summary>Teaches the inventory of the game that the extra rows only take some items.</summary>
    internal static class SlotPatches
    {
        /// <summary>The number of rows is saved with the character and must stay the normal one.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.SetInventorySize))]
        internal static class RowsPatch
        {
            private const int MostRows = 9;

            private static bool Prefix(Player __instance, int rows)
            {
                if (__instance != Player.m_localPlayer || OldQualityOfLife.IsInstalled)
                {
                    return true;
                }

                int normalRows = UnityEngine.Mathf.Clamp(rows, 0, MostRows);
                __instance.AddUniqueKeyValue("invrows", normalRows.ToString());
                ExtraSlots.SetRows(__instance, normalRows);
                return false;
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
        internal static class SpawnPatch
        {
            private static void Postfix(Player __instance)
            {
                if (__instance == Player.m_localPlayer && !OldQualityOfLife.IsInstalled && !ExtraSlots.IsExtended(__instance.GetInventory()))
                {
                    ExtraSlots.SetRows(__instance, __instance.GetInventory().GetHeight());
                }
            }
        }

        [HarmonyPatch(typeof(Inventory), "FindEmptySlot")]
        internal static class EmptySlotPatch
        {
            private static bool Prefix(Inventory __instance, bool topFirst, ref Vector2i __result)
            {
                if (!ExtraSlots.IsExtended(__instance))
                {
                    return true;
                }

                __result = topFirst ? FindFromTop(__instance) : FindFromBottom(__instance);
                return false;
            }

            private static Vector2i FindFromBottom(Inventory inventory)
            {
                ExtraSlots.TryFindFreePlace(inventory, ExtraSlots.NormalRowsOf(inventory), out Vector2i place);
                return place;
            }

            private static Vector2i FindFromTop(Inventory inventory)
            {
                int width = inventory.GetWidth();
                foreach (int index in Enumerable.Range(0, width * ExtraSlots.NormalRowsOf(inventory)))
                {
                    if (inventory.GetItemAt(index % width, index / width) == null)
                    {
                        return new Vector2i(index % width, index / width);
                    }
                }

                return new Vector2i(-1, -1);
            }
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.GetEmptySlots))]
        internal static class EmptySlotCountPatch
        {
            private static void Postfix(Inventory __instance, ref int __result)
            {
                if (ExtraSlots.IsExtended(__instance))
                {
                    __result = ExtraSlots.CountFreeNormalPlaces(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.HaveEmptySlot))]
        internal static class HaveEmptySlotPatch
        {
            private static void Postfix(Inventory __instance, ref bool __result)
            {
                if (ExtraSlots.IsExtended(__instance))
                {
                    __result = ExtraSlots.CountFreeNormalPlaces(__instance) > 0;
                }
            }
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.CanAddItem), typeof(ItemDrop.ItemData), typeof(int))]
        internal static class CanAddPatch
        {
            private static void Postfix(Inventory __instance, ItemDrop.ItemData item, int stack, ref bool __result)
            {
                if (!ExtraSlots.IsExtended(__instance))
                {
                    return;
                }

                int amount = stack <= 0 ? item.m_stack : stack;
                int room = __instance.FindFreeStackSpace(item.m_shared.m_name, item.m_worldLevel) + (ExtraSlots.CountFreeNormalPlaces(__instance) * item.m_shared.m_maxStackSize);
                __result = room >= amount;
            }
        }

        /// <summary>Loading a character places items where they were saved, without this check.</summary>
        [HarmonyPatch(typeof(Inventory), "AddItem", typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int), typeof(bool))]
        internal static class AddToPlacePatch
        {
            private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, int x, int y, bool skipValidPositionCheck, ref bool __result)
            {
                if (skipValidPositionCheck || ExtraSlots.CanHold(__instance, item, new Vector2i(x, y)))
                {
                    return true;
                }

                __result = false;
                return false;
            }
        }

        /// <summary>
        /// The game removes an item from its old place before it knows that the new place takes it, which would destroy
        /// it. So both sides of the exchange are checked first.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
        internal static class DropOnSlotPatch
        {
            private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, Vector2i pos, ref bool __result)
            {
                Inventory target = __instance.GetInventory();
                ItemDrop.ItemData other = target.GetItemAt(pos.x, pos.y);
                bool isExchange = other != null && other != item;
                if (ExtraSlots.CanHold(target, item, pos) && (!isExchange || ExtraSlots.CanHold(fromInventory, other, item.m_gridPos)))
                {
                    return true;
                }

                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "This place does not take that item");
                __result = false;
                return false;
            }

            private static void Postfix(InventoryGrid __instance, Vector2i pos, bool __result)
            {
                Inventory target = __instance.GetInventory();
                if (!__result || !ExtraSlots.IsExtraRow(target, pos.y) || !(ExtraSlots.SlotAt(pos.x, pos.y)?.IsArmour ?? false))
                {
                    return;
                }

                ItemDrop.ItemData armour = target.GetItemAt(pos.x, pos.y);
                if (armour != null && !armour.m_equipped)
                {
                    Player.m_localPlayer.EquipItem(armour);
                }
            }
        }

        /// <summary>
        /// Dragging armour out of its slot takes it off, where the game would put it on again. Armour that takes its place is worn.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
        internal static class DragArmourOutPatch
        {
            private static void Prefix(InventoryGui __instance, out ExtraSlot __state)
            {
                ItemDrop.ItemData dragged = GameAccess.DraggedItem(__instance);
                ExtraSlot slot = dragged != null && ExtraSlots.IsInExtraSlot(dragged) ? ExtraSlots.SlotAt(dragged.m_gridPos.x, dragged.m_gridPos.y) : null;
                __state = slot != null && slot.IsArmour ? slot : null;
            }

            private static void Postfix(InventoryGrid grid, Vector2i pos, ExtraSlot __state)
            {
                if (__state == null || !ExtraSlots.IsExtended(grid.GetInventory()) || ExtraSlots.IsExtraRow(grid.GetInventory(), pos.y))
                {
                    return;
                }

                ItemDrop.ItemData moved = grid.GetInventory().GetItemAt(pos.x, pos.y);
                if (moved != null && moved.m_equipped)
                {
                    Player.m_localPlayer.UnequipItem(moved);
                }

                ItemDrop.ItemData replacement = ExtraSlots.ItemIn(__state);
                if (replacement != null && !replacement.m_equipped)
                {
                    Player.m_localPlayer.EquipItem(replacement);
                }
            }
        }

        /// <summary>Items from the extra slots keep their rows in the grave, and must be seen when it is opened by hand.</summary>
        [HarmonyPatch(typeof(Container), "Awake")]
        internal static class GraveRowsPatch
        {
            private static void Prefix(Container __instance)
            {
                if (__instance.GetComponent<TombStone>() != null)
                {
                    __instance.m_height = UnityEngine.Mathf.Max(__instance.m_height, ExtraSlots.AllRows);
                }
            }
        }

        /// <summary>Items that go back to their slots need no normal place, so the gravestone can be emptied at once more often.</summary>
        [HarmonyPatch(typeof(TombStone), "EasyFitInInventory")]
        internal static class GraveFitPatch
        {
            private static void Postfix(TombStone __instance, Player player, ref bool __result)
            {
                Inventory inventory = player.GetInventory();
                Inventory grave = __instance.GetComponent<Container>().GetInventory();
                if (__result || !ExtraSlots.IsExtended(inventory) || inventory.GetTotalWeight() + grave.GetTotalWeight() > player.GetMaxCarryWeight())
                {
                    return;
                }

                int needed = grave.GetAllItems().Count(item => !ExtraSlots.IsExtraRow(inventory, item.m_gridPos.y) || !ExtraSlots.CanHold(inventory, item, item.m_gridPos)
                    || inventory.GetItemAt(item.m_gridPos.x, item.m_gridPos.y) != null);
                __result = needed <= ExtraSlots.CountFreeNormalPlaces(inventory);
            }
        }
    }
}
