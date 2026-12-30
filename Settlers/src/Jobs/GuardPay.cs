using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Takes the coins of one day at a time from the shared chest.</summary>
    internal sealed class GuardPay
    {
        private const string CoinPrefab = "Coins";
        private const float SecondsBetweenTries = 5f;

        private float _nextTry;

        public bool IsPaid(CommanderTable table, SettlerRecord settler)
        {
            int coins = SettlersPlugin.Options.GuardPay.Value;
            double now = ZNet.instance.GetTimeSeconds();
            if (coins == 0 || now < settler.PaidUntil)
            {
                return true;
            }

            if (Time.time < _nextTry)
            {
                return false;
            }

            _nextTry = Time.time + SecondsBetweenTries;
            Container chest = table.Objects.FindChest(table.Record.FoodChestId);
            if (!ChestAccess.TryUse(chest) || !ChestAccess.TryTake(chest, CoinPrefab, coins))
            {
                return false;
            }

            settler.PaidUntil = now + EnvMan.instance.m_dayLengthSec;
            table.Save();
            return true;
        }

        /// <summary>The pay for a time when nobody was near, as far as the coins last.</summary>
        public static void PayUntil(CommanderTable table, SettlerRecord settler, double start, double end)
        {
            int coins = SettlersPlugin.Options.GuardPay.Value;
            double paidUntil = System.Math.Max(settler.PaidUntil, start);
            Container chest = table.Objects.FindChest(table.Record.FoodChestId);
            bool canPay = coins > 0 && ChestAccess.TryUse(chest);
            while (canPay && paidUntil < end)
            {
                canPay = ChestAccess.TryTake(chest, CoinPrefab, coins);
                paidUntil += canPay ? EnvMan.instance.m_dayLengthSec : 0d;
            }

            settler.PaidUntil = System.Math.Max(settler.PaidUntil, paidUntil);
        }
    }
}
