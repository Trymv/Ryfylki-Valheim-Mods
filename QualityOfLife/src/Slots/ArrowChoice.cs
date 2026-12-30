using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>The arrows and bolts that fit the weapon in hand.</summary>
    internal static class ArrowChoice
    {
        /// <summary>Null when the weapon does not shoot anything from the inventory.</summary>
        public static string AmmoTypeInHand(Player player)
        {
            string ammoType = player.GetCurrentWeapon()?.m_shared.m_ammoType;
            return string.IsNullOrEmpty(ammoType) ? null : ammoType;
        }

        /// <summary>The game takes the first arrows in the inventory when none are chosen.</summary>
        public static ItemDrop.ItemData FindCurrent(Player player, string ammoType)
        {
            ItemDrop.ItemData chosen = player.GetAmmoItem();
            bool canUse = chosen != null && chosen.m_shared.m_ammoType == ammoType && player.GetInventory().ContainsItem(chosen);
            return canUse ? chosen : player.GetInventory().GetAmmoItem(ammoType);
        }

        /// <summary>From left to right, without empty slots and those with arrows for another weapon.</summary>
        public static List<ExtraSlot> SlotsWith(string ammoType)
        {
            return ExtraSlots.All.Where(slot => slot.IsOn && slot.IsForArrows && ExtraSlots.ItemIn(slot)?.m_shared.m_ammoType == ammoType).ToList();
        }
    }
}
