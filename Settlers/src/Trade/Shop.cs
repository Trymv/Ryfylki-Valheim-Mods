using System.Collections.Generic;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>Buys from the merchant and sells to them, within what can be traded in one visit.</summary>
    internal static class Shop
    {
        public const string Coins = "Coins";

        public static int LeftToBuy(MerchantVisit visit, Ware ware) => ware.Most - AmountOf(visit.Bought, ware);

        public static int CoinsLeft(MerchantVisit visit) => Mathf.Max(0, MerchantGoods.CoinsAt(MerchantSchedule.GoodsLevel) - visit.CoinsPaid);

        /// <summary>Limited by the wishes and the coins of the merchant.</summary>
        public static int LeftToSell(MerchantVisit visit, Ware ware) => Mathf.Min(ware.Most - AmountOf(visit.Sold, ware), CoinsLeft(visit) / ware.Payment);

        public static void Buy(Player player, CommanderTable table, Ware ware, int wanted)
        {
            MerchantVisit visit = table.Record.Merchant;
            int amount = Mathf.Min(wanted, Mathf.Min(LeftToBuy(visit, ware), CityActions.CountItem(player, Coins) / ware.Price));
            if (!visit.IsHere || amount <= 0)
            {
                return;
            }

            GameObject prefab = ObjectDB.instance.GetItemPrefab(ware.Item);
            if (!player.GetInventory().CanAddItem(prefab, amount))
            {
                player.Message(MessageHud.MessageType.Center, "$inventory_full");
                return;
            }

            CityActions.TakeItem(player, Coins, amount * ware.Price);
            Add(player, prefab, amount);
            Count(visit.Bought, ware, amount);
            visit.CoinsPaid -= amount * ware.Price;
            table.Save();
        }

        public static void Sell(Player player, CommanderTable table, Ware ware, int wanted)
        {
            MerchantVisit visit = table.Record.Merchant;
            int amount = Mathf.Min(wanted, Mathf.Min(LeftToSell(visit, ware), CityActions.CountItem(player, ware.Item)));
            if (!visit.IsHere || amount <= 0)
            {
                return;
            }

            CityActions.TakeItem(player, ware.Item, amount);
            Add(player, ObjectDB.instance.GetItemPrefab(Coins), amount * ware.Payment);
            Count(visit.Sold, ware, amount);
            visit.CoinsPaid += amount * ware.Payment;
            table.Save();
        }

        /// <summary>In stacks. What has no room falls on the ground, so nothing that was paid for is lost.</summary>
        private static void Add(Player player, GameObject prefab, int amount)
        {
            int largest = prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize;
            for (int left = amount; left > 0; left -= largest)
            {
                int stack = Mathf.Min(left, largest);
                if (!player.GetInventory().CanAddItem(prefab, stack) || !player.GetInventory().AddItem(prefab, stack))
                {
                    ItemDrop.ItemData item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
                    item.m_dropPrefab = prefab;
                    ItemDrop.DropItem(item, stack, player.transform.position + Vector3.up + player.transform.forward, Quaternion.identity);
                }
            }
        }

        private static int AmountOf(Dictionary<string, int> amounts, Ware ware) => amounts.TryGetValue(ware.Item, out int amount) ? amount : 0;

        private static void Count(Dictionary<string, int> amounts, Ware ware, int amount) => amounts[ware.Item] = AmountOf(amounts, ware) + amount;
    }
}
