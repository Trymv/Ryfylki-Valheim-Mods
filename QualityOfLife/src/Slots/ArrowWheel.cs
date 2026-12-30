using System.Collections.Generic;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>Changes between the arrow slots with the key of the tool menu and the mouse wheel while a bow is drawn or held up to block.</summary>
    internal static class ArrowWheel
    {
        /// <summary>
        /// Stays true until the key is let go, also after the shot. Otherwise the tool menu would open as soon as the arrow flies.
        /// </summary>
        public static bool IsActive { get; private set; }

        public static void Update(Player player)
        {
            string ammoType = FindAmmoTypeToChoose(player);
            IsActive = ammoType != null;
            int step = IsActive ? ScrollWheel.ReadStep() : 0;
            if (step != 0)
            {
                Choose(player, ammoType, step);
            }
        }

        private static string FindAmmoTypeToChoose(Player player)
        {
            bool isWanted = QualityOfLifePlugin.Options.ArrowWheel.Value && MenuKey.IsHeld && Keys.CanPlay(player) && (IsActive || IsWeaponRaised(player));
            return isWanted ? ArrowChoice.AmmoTypeInHand(player) : null;
        }

        /// <summary>The key for blocking counts, not the block itself, because that stops while a crossbow is loaded.</summary>
        private static bool IsWeaponRaised(Player player) => player.IsDrawingBow() || GameAccess.IsBlockKeyUsed(player);

        private static void Choose(Player player, string ammoType, int step)
        {
            List<ExtraSlot> slots = ArrowChoice.SlotsWith(ammoType);
            if (slots.Count == 0)
            {
                return;
            }

            ItemDrop.ItemData current = ArrowChoice.FindCurrent(player, ammoType);
            int index = slots.FindIndex(slot => ExtraSlots.ItemIn(slot) == current);
            int next = index < 0 ? 0 : (index - step + slots.Count) % slots.Count;
            ItemDrop.ItemData arrow = ExtraSlots.ItemIn(slots[next]);
            if (player.EquipItem(arrow) && !QualityOfLifePlugin.Options.ArrowDisplay.Value)
            {
                player.Message(MessageHud.MessageType.Center, arrow.m_shared.m_name);
            }
        }
    }
}
