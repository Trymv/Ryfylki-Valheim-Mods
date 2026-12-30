using RyfylkiSettlers.Common;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Draws places for items that look like those of the inventory. Only for use inside the window, which scales itself.</summary>
    internal static class ItemPainter
    {
        public const float Size = 58f;

        /// <summary>The colours of the gear panel of Ryfylki - Quality of Life+.</summary>
        private static readonly Color s_empty = new Color(0f, 0f, 0f, 0.42f);
        private static readonly Color s_used = new Color(0.36f, 0.61f, 0.84f);
        private static readonly Color s_hovered = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color s_unusable = new Color(0.4f, 0.4f, 0.4f, 1f);

        public static void DrawPlace(Rect place, string emptyText, bool isHighlighted)
        {
            Fill(place, s_empty);
            if (isHighlighted)
            {
                Fill(place, s_hovered);
            }

            if (emptyText != null)
            {
                GUI.Label(place, emptyText, WindowStyles.CellName);
            }
        }

        public static void DrawItem(Rect place, ItemDrop.ItemData item, bool isUsable, bool isWorn)
        {
            if (isWorn)
            {
                Fill(place, s_used);
            }

            DrawIcon(place, item, isUsable);
            if (item.m_shared.m_maxQuality > 1)
            {
                Controls.DrawShadowed(new Rect(place.x, place.y, place.width - 4f, 20f), item.m_quality.ToString(), WindowStyles.CellQuality);
            }

            if (item.m_shared.m_maxStackSize > 1)
            {
                Controls.DrawShadowed(new Rect(place.x, place.yMax - 19f, place.width, 18f), item.m_stack.ToString(), WindowStyles.CellAmount);
            }

            if (item.m_shared.m_useDurability && item.m_durability < item.GetMaxDurability())
            {
                Rect bar = new Rect(place.x + 5f, place.yMax - 7f, place.width - 10f, 4f);
                Fill(bar, Color.black);
                Fill(new Rect(bar.x, bar.y, bar.width * item.GetDurabilityPercentage(), bar.height), new Color(0.4f, 0.75f, 0.3f));
            }
        }

        public static void DrawIcon(Rect place, ItemDrop.ItemData item, bool isUsable)
        {
            const float edge = 5f;
            Rect inside = new Rect(place.x + edge, place.y + edge, place.width - edge * 2f, place.height - edge * 2f);
            GuiTools.DrawSpriteUnscaled(inside, item.GetIcon(), isUsable ? Color.white : s_unusable);
        }

        public static void Fill(Rect area, Color color) => GUI.DrawTexture(area, WindowArt.Plain(color));
    }
}
