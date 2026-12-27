using System.Collections.Generic;
using System.Linq;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>Shows the arrows beside the boss power while a bow or crossbow is in hand, with the ones in use marked.</summary>
    internal static class ArrowDisplay
    {
        private const float SmallestCell = 10f;
        private const float Gap = 8f;
        private const float DistanceFromPower = 20f;
        private static readonly Rect s_usualPlace = new Rect(221f, 941f, 48f, 48f);
        private static readonly Vector3[] s_corners = new Vector3[4];

        public static void Draw()
        {
            Player player = Player.m_localPlayer;
            bool isHidden = !QualityOfLifePlugin.Options.ArrowDisplay.Value || Hud.IsUserHidden() || Minimap.IsOpen() || InventoryGui.IsVisible() || player.IsDead();
            ItemDrop.ItemData weapon = isHidden ? null : player.GetCurrentWeapon();
            if (weapon == null || string.IsNullOrEmpty(weapon.m_shared.m_ammoType))
            {
                return;
            }

            ItemDrop.ItemData current = FindCurrent(player, weapon.m_shared.m_ammoType);
            Rect place = FindPlace();
            foreach (KeyValuePair<ItemDrop.ItemData, string> arrow in ArrowsToShow(current, weapon.m_shared.m_ammoType))
            {
                DrawArrow(place, arrow.Key, arrow.Value, arrow.Key == current);
                place.x += place.width + Gap;
            }

            if (current == null)
            {
                GuiTools.DrawText(new Rect(place.x, place.y, 220f, place.height), "No arrows", 18, GuiTools.Orange, TextAnchor.MiddleLeft);
            }
        }

        /// <summary>The game takes the first arrows in the inventory when none are chosen.</summary>
        private static ItemDrop.ItemData FindCurrent(Player player, string ammoType)
        {
            ItemDrop.ItemData chosen = player.GetAmmoItem();
            bool canUse = chosen != null && chosen.m_shared.m_ammoType == ammoType && player.GetInventory().ContainsItem(chosen);
            return canUse ? chosen : player.GetInventory().GetAmmoItem(ammoType);
        }

        /// <summary>Each with its key. Arrows from elsewhere in the inventory come first and have no key.</summary>
        private static List<KeyValuePair<ItemDrop.ItemData, string>> ArrowsToShow(ItemDrop.ItemData current, string ammoType)
        {
            List<KeyValuePair<ItemDrop.ItemData, string>> arrows = ExtraSlots.All.Where(slot => slot.IsOn && slot.IsForArrows)
                .Select(slot => new KeyValuePair<ItemDrop.ItemData, string>(ExtraSlots.ItemIn(slot), slot.Key.Value.ToString()))
                .Where(arrow => arrow.Key != null && arrow.Key.m_shared.m_ammoType == ammoType).ToList();
            if (current != null && !arrows.Exists(arrow => arrow.Key == current))
            {
                arrows.Insert(0, new KeyValuePair<ItemDrop.ItemData, string>(current, string.Empty));
            }

            return arrows;
        }

        private static void DrawArrow(Rect area, ItemDrop.ItemData arrow, string key, bool isCurrent)
        {
            GuiTools.Fill(area, isCurrent ? new Color(0.75f, 0.45f, 0.1f, 0.8f) : new Color(0f, 0f, 0f, 0.45f));
            GuiTools.DrawSprite(new Rect(area.x + 4f, area.y + 4f, area.width - 8f, area.height - 8f), arrow.GetIcon(), Color.white);
            GuiTools.DrawText(new Rect(area.x + 3f, area.y - 1f, area.width, 18f), key, 13, Color.white, TextAnchor.UpperLeft);
            GuiTools.DrawText(new Rect(area.x, area.yMax - 17f, area.width - 3f, 18f), arrow.m_stack.ToString(), 13, Color.white, TextAnchor.LowerRight);
        }

        /// <summary>The first cell: right of the boss power, and as large as its icon.</summary>
        private static Rect FindPlace()
        {
            RectTransform power = Hud.instance.m_gpIcon.rectTransform;
            power.GetWorldCorners(s_corners);
            float size = (s_corners[2].y - s_corners[0].y) / GuiTools.Scale;
            float right = s_corners[2].x / GuiTools.Scale;
            float top = (Screen.height - s_corners[2].y) / GuiTools.Scale;
            return size < SmallestCell ? s_usualPlace : new Rect(right + DistanceFromPower, top, size, size);
        }
    }
}
