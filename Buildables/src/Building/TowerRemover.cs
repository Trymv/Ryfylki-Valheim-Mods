using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Building
{
    /// <summary>Takes down a whole tower and gives the materials back.</summary>
    internal static class TowerRemover
    {
        /// <summary>The game gives back a third for pieces that no player built.</summary>
        private const int ShareOfFoundPieces = 3;

        public static void Remove(Player player, List<TowerPart> parts)
        {
            // The answer of the first one counts for all when it is about the workbench, so the message comes only once.
            if (parts.Count == 0 || !GameAccess.CheckCanRemovePiece(player, parts[0].GetComponent<Piece>()))
            {
                return;
            }

            List<TowerPart> removable = parts.Where(CanRemove).ToList();
            Dictionary<ItemDrop, int> materials = new Dictionary<ItemDrop, int>();
            Dictionary<ItemDrop, int> cheatedMaterials = new Dictionary<ItemDrop, int>();
            foreach (TowerPart part in removable)
            {
                bool isCheated = part.View.GetZDO().GetInt(ZDOVars.s_cheated) == 2;
                CollectMaterials(part.GetComponent<Piece>(), isCheated ? cheatedMaterials : materials);
                part.View.ClaimOwnership();
                part.GetComponent<WearNTear>().Remove(true);
            }

            int dropped = GiveBack(player, materials, false) + GiveBack(player, cheatedMaterials, true);
            int kept = parts.Count - removable.Count;
            string onGround = dropped > 0 ? $", {dropped} materials are on the ground" : string.Empty;
            string protectedOnes = kept > 0 ? $", {kept} are protected" : string.Empty;
            player.Message(MessageHud.MessageType.Center, $"Removed {Count(removable)}{onGround}{protectedOnes}");
        }

        /// <summary>For example "3 scaffoldings, 2 platforms".</summary>
        public static string Count(List<TowerPart> parts)
        {
            int platforms = parts.Count(part => part is HangingPlatform);
            int scaffolds = parts.Count - platforms;
            if (platforms == 0)
            {
                return $"{scaffolds} scaffoldings";
            }

            return scaffolds == 0 ? $"{platforms} platforms" : $"{scaffolds} scaffoldings, {platforms} platforms";
        }

        private static bool CanRemove(TowerPart part)
        {
            Piece piece = part.GetComponent<Piece>();
            Vector3 position = part.transform.position;
            return piece.m_canBeRemoved && piece.CanBeRemoved() && !Location.IsInsideNoBuildLocation(position) && PrivateArea.CheckAccess(position);
        }

        private static void CollectMaterials(Piece piece, Dictionary<ItemDrop, int> materials)
        {
            if (ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey()))
            {
                return;
            }

            foreach (Piece.Requirement requirement in piece.m_resources.Where(requirement => requirement.m_resItem != null && requirement.m_recover && requirement.m_amount > 0))
            {
                int amount = piece.IsPlacedByPlayer() ? requirement.m_amount : Mathf.Max(1, requirement.m_amount / ShareOfFoundPieces);
                materials.TryGetValue(requirement.m_resItem, out int before);
                materials[requirement.m_resItem] = before + amount;
            }
        }

        /// <returns>How many items did not fit in the inventory.</returns>
        private static int GiveBack(Player player, Dictionary<ItemDrop, int> materials, bool isCheated)
        {
            int dropped = 0;
            foreach (KeyValuePair<ItemDrop, int> material in materials)
            {
                dropped += GiveBack(player, material.Key, material.Value, isCheated);
            }

            return dropped;
        }

        private static int GiveBack(Player player, ItemDrop material, int amount, bool isCheated)
        {
            int left = amount;
            int dropped = 0;
            while (left > 0)
            {
                ItemDrop.ItemData stack = material.m_itemData.Clone();
                stack.m_dropPrefab = material.gameObject;
                stack.m_cheated = isCheated;
                int size = Mathf.Min(left, stack.m_shared.m_maxStackSize);
                int carried = Mathf.Min(size, FindRoomInWeight(player, stack));
                int notAdded = size - AddToInventory(player, stack, carried);
                if (notAdded > 0)
                {
                    ItemDrop.DropItem(stack, notAdded, player.transform.position + player.transform.forward + Vector3.up, Quaternion.identity);
                }

                dropped += notAdded;
                left -= size;
            }

            return dropped;
        }

        private static int FindRoomInWeight(Player player, ItemDrop.ItemData item)
        {
            float room = player.GetMaxCarryWeight() - player.GetInventory().GetTotalWeight();
            float weight = item.m_shared.m_weight;
            return weight <= 0f ? int.MaxValue : Mathf.Max(0, Mathf.FloorToInt(room / weight));
        }

        /// <returns>How many were added. The game leaves the number that did not fit in the stack.</returns>
        private static int AddToInventory(Player player, ItemDrop.ItemData stack, int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            ItemDrop.ItemData added = stack.Clone();
            added.m_stack = amount;
            return player.GetInventory().AddItem(added) ? amount : amount - added.m_stack;
        }
    }
}
