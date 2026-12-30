using System;
using System.Collections.Generic;
using Ryfylki.Shared;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Slots;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>What Ryfylki - UI can put on its own buttons and in its own search field.</summary>
    internal static class OfferedFeatures
    {
        /// <summary>Func(bool): the key of the tool menu is held. Other mods cannot read it themselves while a menu here hides it.</summary>
        private const string IsMenuKeyHeld = "quality.isMenuKeyHeld";

        private static readonly Dictionary<string, Func<bool>> s_switches = new Dictionary<string, Func<bool>>
        {
            [ModLinks.Sort] = () => QualityOfLifePlugin.Options.SortButtons.Value,
            [ModLinks.Store] = () => QualityOfLifePlugin.Options.QuickStack.Value,
            [ModLinks.Restock] = () => QualityOfLifePlugin.Options.Restock.Value,
            [ModLinks.Trash] = () => QualityOfLifePlugin.Options.TrashCan.Value,
            [ModLinks.SearchChests] = () => QualityOfLifePlugin.Options.ChestSearch.Value
        };

        public static void Offer()
        {
            ModLinks.Offer(ModLinks.IsFeatureOn, new Func<string, bool>(IsOn));
            ModLinks.Offer(ModLinks.Sort, ActionFor(ModLinks.Sort, ItemSorter.SortPlayer));
            ModLinks.Offer(ModLinks.Store, ActionFor(ModLinks.Store, ChestMover.PutAway));
            ModLinks.Offer(ModLinks.Restock, ActionFor(ModLinks.Restock, ChestMover.Restock));
            ModLinks.Offer(ModLinks.Trash, ActionFor(ModLinks.Trash, _ => TrashCan.Use()));
            ModLinks.Offer(ModLinks.SearchChests, new Action<string>(ChestSearch.SearchFor));
            ModLinks.Offer(IsMenuKeyHeld, new Func<bool>(() => MenuKey.IsHeld));
        }

        public static void Withdraw()
        {
            ModLinks.Withdraw(ModLinks.IsFeatureOn, ModLinks.Sort, ModLinks.Store, ModLinks.Restock, ModLinks.Trash, ModLinks.SearchChests, IsMenuKeyHeld);
        }

        private static bool IsOn(string feature) => s_switches.TryGetValue(feature, out Func<bool> isOn) && isOn();

        private static Action ActionFor(string feature, Action<Player> action)
        {
            return () =>
            {
                if (Player.m_localPlayer != null && IsOn(feature))
                {
                    action(Player.m_localPlayer);
                }
            };
        }
    }
}
