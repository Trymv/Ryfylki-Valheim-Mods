using System.Collections.Generic;
using System.Linq;
using RyfylkiQualityOfLife.Slots;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>Puts items away in chests that already hold them, and fills up what the player carries.</summary>
    internal static class ChestMover
    {
        private const int HotbarRow = 0;

        public static void PutAway(Player player)
        {
            if (!QualityOfLifePlugin.Options.QuickStack.Value)
            {
                return;
            }

            List<Container> chests = NearbyChests.AroundPlayer().Where(chest => !NearbyChests.IsDistantVehicle(chest, player.transform.position)).ToList();
            List<ItemDrop.ItemData> items = player.GetInventory().GetAllItems().Where(item => CanPutAway(player, item)).ToList();
            int moved = items.Sum(item => MoveToChests(player, item, chests));
            GameAccess.NotifyChanged(player.GetInventory());
            ChestStock.Forget();
            player.Message(MessageHud.MessageType.Center, moved > 0 ? $"Put away {moved} items" : "Nothing to put away");
        }

        public static void Restock(Player player)
        {
            if (!QualityOfLifePlugin.Options.Restock.Value)
            {
                return;
            }

            Dictionary<string, int> wanted = new Dictionary<string, int>();
            foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems())
            {
                int amount = WantedAmount(item);
                if (amount > 0)
                {
                    wanted[item.m_shared.m_name] = amount;
                }
            }

            int moved = wanted.Sum(want => ChestStock.MoveToPlayer(player, want.Key, Mathf.Max(0, want.Value - player.GetInventory().CountItems(want.Key))));
            player.Message(MessageHud.MessageType.Center, moved > 0 ? $"Took {moved} items from chests" : "Nothing to restock");
        }

        private static bool CanPutAway(Player player, ItemDrop.ItemData item)
        {
            return item.m_gridPos.y != HotbarRow && !item.m_equipped && !item.m_shared.m_questItem && !ExtraSlots.IsInExtraSlot(item) && !ItemMarks.IsNeverPutAway(player, item);
        }

        private static int MoveToChests(Player player, ItemDrop.ItemData item, List<Container> chests)
        {
            int before = item.m_stack;
            foreach (Container chest in chests.Where(chest => chest.GetInventory().ContainsItemByName(item.m_shared.m_name)))
            {
                if (TryMove(player, item, chest))
                {
                    return before;
                }
            }

            return before - item.m_stack;
        }

        /// <summary>True when all of it was moved. Otherwise the stack of the item is what did not fit.</summary>
        private static bool TryMove(Player player, ItemDrop.ItemData item, Container chest)
        {
            NearbyChests.PrepareToChange(chest);
            if (!chest.GetInventory().AddItem(item))
            {
                return false;
            }

            player.RemoveEquipAction(item);
            player.GetInventory().RemoveItem(item);
            return true;
        }

        private static int WantedAmount(ItemDrop.ItemData item)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            if (ItemKinds.IsArrow(item))
            {
                return options.RestockArrows.Value;
            }

            if (ItemKinds.IsPotion(item))
            {
                return options.RestockPotions.Value;
            }

            return ItemKinds.IsFood(item) ? options.RestockFood.Value : 0;
        }
    }
}
