using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// What the player pays and gets back in one go. Every piece costs the same as when it is built by hand.
    /// </summary>
    internal sealed class MaterialBalance
    {
        private const int ShareLeftInRuins = 3;

        private readonly Dictionary<string, int> _amounts = new Dictionary<string, int>();
        private readonly Dictionary<string, ItemDrop> _items = new Dictionary<string, ItemDrop>();

        private IEnumerable<KeyValuePair<string, int>> Costs => _amounts.Where(entry => entry.Value > 0);

        private IEnumerable<KeyValuePair<string, int>> Returns => _amounts.Where(entry => entry.Value < 0);

        public static bool IsFree(Player player, Piece piece)
        {
            return player.NoCostCheat() || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
        }

        public void AddItem(ItemDrop item, int amount) => Add(item, amount);

        /// <summary>A negative number of pieces gives materials back.</summary>
        public void AddPieces(Piece piece, int pieceCount)
        {
            foreach (Piece.Requirement requirement in RequirementsOf(piece))
            {
                Add(requirement.m_resItem, requirement.m_amount * pieceCount);
            }
        }

        /// <summary>Gives back what the game itself would drop when the piece is removed with the hammer.</summary>
        public void AddRemoval(ReplacedPiece replaced)
        {
            foreach (Piece.Requirement requirement in RequirementsOf(replaced.Placement.Piece).Where(item => item.m_recover))
            {
                int amount = replaced.IsPlacedByPlayer
                    ? requirement.m_amount
                    : Mathf.Max(1, requirement.m_amount / ShareLeftInRuins);
                Add(requirement.m_resItem, -amount);
            }
        }

        public void Add(MaterialBalance other, int factor = 1)
        {
            foreach (KeyValuePair<string, int> entry in other._amounts)
            {
                Add(other._items[entry.Key], entry.Value * factor);
            }
        }

        public bool CanAfford(Player player)
        {
            return Costs.All(cost => player.GetInventory().CountItems(cost.Key) >= cost.Value);
        }

        /// <summary>What does not fit in the inventory lands in front of the player.</summary>
        public void Settle(Player player, bool isCheated)
        {
            foreach (KeyValuePair<string, int> cost in Costs)
            {
                player.GetInventory().RemoveItem(cost.Key, cost.Value);
            }

            foreach (KeyValuePair<string, int> returned in Returns)
            {
                Give(player, _items[returned.Key], -returned.Value, isCheated);
            }
        }

        public string Describe(Player player)
        {
            string costs = string.Join(", ", Costs.Select(cost =>
                $"{cost.Value} {NameOf(cost.Key)} (have {player.GetInventory().CountItems(cost.Key)})"));
            string returns = string.Join(", ", Returns.Select(returned => $"{-returned.Value} {NameOf(returned.Key)}"));
            string costText = costs.Length == 0 ? "free" : costs;
            return returns.Length == 0 ? costText : $"{costText}, gives back {returns}";
        }

        private static string NameOf(string itemName) => Localization.instance.Localize(itemName);

        private static IEnumerable<Piece.Requirement> RequirementsOf(Piece piece)
        {
            return piece.m_resources.Where(requirement => requirement.m_resItem != null && requirement.m_amount > 0);
        }

        private void Add(ItemDrop item, int amount)
        {
            string itemName = item.m_itemData.m_shared.m_name;
            _items[itemName] = item;
            _amounts.TryGetValue(itemName, out int before);
            _amounts[itemName] = before + amount;
        }

        private static void Give(Player player, ItemDrop itemPrefab, int amount, bool isCheated)
        {
            int remaining = amount;
            while (remaining > 0)
            {
                ItemDrop.ItemData item = itemPrefab.m_itemData.Clone();
                item.m_dropPrefab = itemPrefab.gameObject;
                item.m_stack = Mathf.Min(remaining, item.m_shared.m_maxStackSize);
                item.m_worldLevel = (byte)Game.m_worldLevel;
                item.m_cheated = isCheated;
                remaining -= item.m_stack;
                GiveOrDrop(player, item);
            }
        }

        private static void GiveOrDrop(Player player, ItemDrop.ItemData item)
        {
            // When only a part fits, the game lowers the stack to what is left.
            if (!player.GetInventory().AddItem(item))
            {
                Transform position = player.transform;
                ItemDrop.DropItem(item, item.m_stack, position.position + position.forward + Vector3.up, Quaternion.identity);
            }
        }
    }
}
