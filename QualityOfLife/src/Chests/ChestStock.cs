using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>What the chests near the player hold. The game asks for this hundreds of times in a row, so the answer is kept for a moment.</summary>
    internal static class ChestStock
    {
        private const int AnyQuality = -1;
        private const float SecondsToKeep = 0.4f;

        private static readonly Dictionary<(string Name, int Quality), int> s_counts = new Dictionary<(string Name, int Quality), int>();
        private static float s_countedAt = float.MinValue;

        public static int Count(string name, int quality = AnyQuality)
        {
            if (Time.time - s_countedAt > SecondsToKeep || Time.time < s_countedAt)
            {
                CountAll();
            }

            return name != null && s_counts.TryGetValue((name, quality < 0 ? AnyQuality : quality), out int count) ? count : 0;
        }

        /// <summary>The inventory first, then chests when crafting from chests is on. Returns how many were taken.</summary>
        public static int TakeFromUserAndChests(Humanoid user, string name, int most)
        {
            int carried = Mathf.Clamp(user.GetInventory().CountItems(name), 0, Mathf.Max(0, most));
            if (carried > 0)
            {
                user.GetInventory().RemoveItem(name, carried);
            }

            int missing = most - carried;
            bool canUseChests = missing > 0 && QualityOfLifePlugin.Options.CraftFromChests.Value;
            return carried + (canUseChests ? Take(name, missing) : 0);
        }

        /// <summary>Removes items from the chests and returns how many there were to remove.</summary>
        public static int Take(string name, int amount, int quality = AnyQuality) => TakeFrom(NearbyChests.AroundPlayer(), name, amount, quality);

        public static int TakeFrom(List<Container> chests, string name, int amount, int quality = AnyQuality)
        {
            int missing = amount;
            foreach (Container chest in chests.Where(chest => chest.GetInventory().ContainsItemByName(name)))
            {
                int taken = Mathf.Min(missing, chest.GetInventory().CountItems(name, quality));
                if (taken > 0)
                {
                    NearbyChests.PrepareToChange(chest);
                    chest.GetInventory().RemoveItem(name, taken, quality);
                    missing -= taken;
                }
            }

            Forget();
            return amount - missing;
        }

        /// <summary>Moves items to the player with their quality and other data. Returns how many were moved.</summary>
        public static int MoveToPlayer(Player player, string name, int amount)
        {
            int missing = amount;
            foreach (Container chest in NearbyChests.AroundPlayer())
            {
                foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems().Where(item => item.m_shared.m_name == name).ToList())
                {
                    missing -= MovePart(player, chest, item, missing);
                }
            }

            Forget();
            return amount - missing;
        }

        public static void Forget() => s_countedAt = float.MinValue;

        private static int MovePart(Player player, Container chest, ItemDrop.ItemData item, int most)
        {
            ItemDrop.ItemData part = item.Clone();
            part.m_stack = Mathf.Min(most, item.m_stack);
            int amount = part.m_stack;
            if (amount <= 0 || !player.GetInventory().CanAddItem(part, 1))
            {
                return 0;
            }

            NearbyChests.PrepareToChange(chest);
            if (!player.GetInventory().AddItem(part))
            {
                // Some may have fitted into other stacks. What is left of the part never left the chest.
                amount -= part.m_stack;
            }

            if (amount > 0)
            {
                chest.GetInventory().RemoveItem(item, amount);
            }

            return amount;
        }

        private static void CountAll()
        {
            s_counts.Clear();
            s_countedAt = Time.time;
            IEnumerable<ItemDrop.ItemData> items = NearbyChests.AroundPlayer().SelectMany(chest => chest.GetInventory().GetAllItems());
            foreach (ItemDrop.ItemData item in items.Where(item => item.m_worldLevel >= Game.m_worldLevel))
            {
                Add(item.m_shared.m_name, AnyQuality, item.m_stack);
                Add(item.m_shared.m_name, item.m_quality, item.m_stack);
            }
        }

        private static void Add(string name, int quality, int amount)
        {
            s_counts.TryGetValue((name, quality), out int count);
            s_counts[(name, quality)] = count + amount;
        }
    }
}
