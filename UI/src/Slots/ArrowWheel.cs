using System.Collections.Generic;
using RyfylkiUI.Common;
using UnityEngine;

namespace RyfylkiUI.Slots
{
    /// <summary>Changes between the arrow slots with a key and the mouse wheel while a bow is drawn or held up to block.</summary>
    internal static class ArrowWheel
    {
        private static bool s_isActive;
        private static int s_checkedFrame = -1;

        /// <summary>
        /// Stays true until the key is let go, also after the shot. Otherwise the tool menu of Quality of Life+ would open as soon
        /// as the arrow flies. Worked out when it is first asked for in a frame, because that mod may ask before this one runs.
        /// </summary>
        public static bool IsActive
        {
            get
            {
                if (s_checkedFrame != Time.frameCount)
                {
                    // First, because reading the key can lead back to this question.
                    s_checkedFrame = Time.frameCount;
                    s_isActive = Player.m_localPlayer != null && FindAmmoTypeToChoose(Player.m_localPlayer) != null;
                }

                return s_isActive;
            }
        }

        public static void Update(Player player)
        {
            int step = IsActive ? ScrollWheel.ReadStep() : 0;
            string ammoType = step == 0 ? null : ArrowChoice.AmmoTypeInHand(player);
            if (ammoType != null)
            {
                Choose(player, ammoType, step);
            }
        }

        private static string FindAmmoTypeToChoose(Player player)
        {
            bool isWanted = UiPlugin.Options.ArrowWheel.Value && !OldQualityOfLife.IsInstalled && (s_isActive || IsWeaponRaised(player)) && Keys.IsArrowKeyHeld && Keys.CanPlay(player);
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
            if (player.EquipItem(arrow) && !UiPlugin.Options.OwnDisplay.Value)
            {
                player.Message(MessageHud.MessageType.Center, arrow.m_shared.m_name);
            }
        }
    }
}
