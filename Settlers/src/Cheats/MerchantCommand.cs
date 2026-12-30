using Jotunn.Entities;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Trade;

namespace RyfylkiSettlers.Cheats
{
    /// <summary>Lets the travelling merchant come at once, also at night.</summary>
    internal sealed class MerchantCommand : ConsoleCommand
    {
        public override string Name => "ryfylki_merchant";

        public override string Help => "- lets the travelling merchant come to the town you are in";

        public override bool IsCheat => true;

        public override void Run(string[] args) => Console.instance.Print(Call());

        /// <returns>What happened, for the player.</returns>
        private static string Call()
        {
            const float margin = 10f;
            CommanderTable table = Player.m_localPlayer == null ? null : Cities.At(Player.m_localPlayer.transform.position, margin);
            if (table == null || !table.IsReady)
            {
                return "Go to a town first";
            }

            if (!table.IsOwner)
            {
                return "Another player's computer looks after this town, so only they can do this";
            }

            if (!SettlersPlugin.Options.DoesMerchantCome.Value)
            {
                return "The merchant is turned off in the settings (F7)";
            }

            if (table.Record.Merchant.IsHere)
            {
                return "The merchant is already here. Use Send away in the shop first";
            }

            MerchantSchedule.CallNow(table);
            return "The merchant looks for a way to the town, and comes in about 20 seconds";
        }
    }
}
