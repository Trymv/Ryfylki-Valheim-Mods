using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The goods of the travelling merchant.</summary>
    internal sealed class ShopPage
    {
        private const float NameWidth = 260f;
        private const float NumberWidth = 150f;
        private const float ButtonWidth = 76f;
        private const int Several = 10;

        public void Draw(Player player, CommanderTable table)
        {
            MerchantVisit visit = table.Record.Merchant;
            if (!visit.IsHere)
            {
                CityWindow.AfterDrawing(CityWindow.Close);
                return;
            }

            int level = MerchantSchedule.GoodsLevel;
            Controls.DrawPanel(
                "For sale",
                () => MerchantGoods.Offers(visit.Seed, level).ForEach(ware => DrawOffer(player, table, ware)),
                () => Controls.DrawText($"You have {CityActions.CountItem(player, Shop.Coins)} coins", WindowStyles.Orange));
            Controls.DrawPanel(
                "The merchant wants",
                () => MerchantGoods.Wishes(visit.Seed, level).ForEach(ware => DrawWish(player, table, ware)),
                () => Controls.DrawText($"Has {Shop.CoinsLeft(visit)} coins left for you", WindowStyles.Orange));
        }

        /// <summary>At the bottom of the window.</summary>
        public void DrawSendAway(CommanderTable table)
        {
            MerchantVisit visit = table.Record.Merchant;
            Controls.DrawDangerButton("Send away", 160f, () =>
            {
                MerchantSchedule.SendAway(table);
                CityWindow.Close();
            });
            Controls.DrawText($"Stays for {MerchantSchedule.DescribeTimeLeft(visit)}", WindowStyles.Beige);
        }

        private static void DrawOffer(Player player, CommanderTable table, Ware ware)
        {
            int left = Shop.LeftToBuy(table.Record.Merchant, ware);
            int canPay = CityActions.CountItem(player, Shop.Coins) / ware.Price;
            DrawRow(ware, ware.Price, canPay > 0 ? Color.white : WindowStyles.Red, $"{left} left", CityActions.CountItem(player, ware.Item), Math.Min(left, canPay), "Buy", amount => Shop.Buy(player, table, ware, amount));
        }

        private static void DrawWish(Player player, CommanderTable table, Ware ware)
        {
            int left = Math.Max(0, Shop.LeftToSell(table.Record.Merchant, ware));
            int owned = CityActions.CountItem(player, ware.Item);
            DrawRow(ware, ware.Payment, Color.white, $"takes {left} more", owned, Math.Min(left, owned), "Sell", amount => Shop.Sell(player, table, ware, amount));
        }

        /// <param name="most">How many can be traded now.</param>
        private static void DrawRow(Ware ware, int price, Color priceColor, string stock, int owned, int most, string verb, Action<int> trade)
        {
            ItemDrop.ItemData item = ObjectDB.instance.GetItemPrefab(ware.Item).GetComponent<ItemDrop>().m_itemData;
            GUILayout.BeginHorizontal(WindowStyles.Row);
            Rect icon = GUILayoutUtility.GetRect(Controls.LineHeight, Controls.LineHeight, WindowStyles.Text, GUILayout.Width(Controls.LineHeight), GUILayout.Height(Controls.LineHeight));
            GuiTools.DrawSpriteUnscaled(icon, item.GetIcon(), Color.white);
            GUILayout.Space(8f);
            Controls.DrawText(Localization.instance.Localize(item.m_shared.m_name), NameWidth, ware.IsRare ? WindowStyles.Orange : Color.white);
            Controls.DrawText($"{price} coins each", NumberWidth, priceColor);
            Controls.DrawText(stock, NumberWidth, WindowStyles.Beige);
            Controls.DrawWideText($"You have {owned}", WindowStyles.Grey);
            foreach (int amount in new[] { 1, Several })
            {
                GUI.enabled = most > 0;
                Controls.DrawButton($"{verb} {amount}", ButtonWidth + 14f, () => trade(amount));
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
    }
}
