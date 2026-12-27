using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>
    /// A window beside the inventory with the places for armour, potions and arrows around a picture of the player. The
    /// places are cells of the game's own grid that are moved here, so clicking and dragging works as in the inventory.
    /// </summary>
    internal static class GearPanel
    {
        private const string PanelName = "RyfylkiGear";
        private const string LabelName = "RyfylkiSlotName";
        private const float Margin = 14f;
        private const float TitleHeight = 28f;
        private const float RowGap = 8f;
        private const float WidthInCells = 4.4f;
        private const float LabelMargin = 4f;
        private const int SlotsPerRow = 3;
        private const float EdgeOfBoard = 8f;
        private const float GapToInventory = 6f;
        private const float DarkestBoard = 0.3f;
        private const string BoardName = "panel";
        private static readonly Color s_plainBoard = new Color(0.2f, 0.14f, 0.1f, 1f);
        private static readonly Vector2 s_topLeft = new Vector2(0f, 1f);
        private static readonly Vector3[] s_corners = new Vector3[4];
        private static readonly Vector2 s_outOfSight = new Vector2(-20000f, 0f);

        private static readonly Dictionary<RectTransform, Vector2> s_movedTabs = new Dictionary<RectTransform, Vector2>();
        private static RectTransform s_panel;
        private static RectTransform s_portrait;
        private static RectTransform s_inventoryBoard;
        private static float s_cellSpace;
        private static int s_armourRows = SlotsPerRow;

        public static RectTransform Panel => s_panel;

        private static float Width => (Margin * 2f) + (WidthInCells * s_cellSpace);

        private static float PotionRowTop => Margin + TitleHeight + (s_armourRows * s_cellSpace) + RowGap;

        private static float Height => PotionRowTop + (ExtraSlots.RowCount * s_cellSpace) + Margin;

        /// <summary>The free corner to the right of the potions and arrows, from the top left of the window.</summary>
        public static Rect ButtonArea
        {
            get
            {
                float left = Margin + (3f * s_cellSpace) + 4f;
                return new Rect(left, PotionRowTop, Width - Margin - left, ExtraSlots.RowCount * s_cellSpace);
            }
        }

        public static void Show(InventoryGrid grid, List<InventoryElement> elements)
        {
            bool isWanted = ExtraSlots.IsExtended(grid.GetInventory());
            if (!isWanted)
            {
                Hide();
                return;
            }

            // The strength belt stands below the legs, in a row of its own.
            int armourRows = ExtraSlots.All.Any(slot => (slot.IsOn || ExtraSlots.ItemIn(slot) != null) && slot.IsArmour && slot.Place.x >= 2 * SlotsPerRow) ? SlotsPerRow + 1 : SlotsPerRow;
            bool isHeightChanged = armourRows != s_armourRows;
            s_armourRows = armourRows;
            s_cellSpace = grid.m_elementSpace;
            if (s_panel == null)
            {
                Make(InventoryGui.instance);
            }

            if (isHeightChanged)
            {
                // The cells belong to the grid of the game, so the window itself has to stay.
                s_panel.sizeDelta = new Vector2(Width, Height);
                Object.DestroyImmediate(s_portrait.gameObject);
                s_portrait = MakePortraitArea();
            }

            s_panel.gameObject.SetActive(true);
            Align(InventoryGui.instance.m_player);
            int normalRows = ExtraSlots.NormalRowsOf(grid.GetInventory());
            foreach (InventoryElement element in elements.Where(element => element.Position.y >= normalRows))
            {
                ShowCell(element, ExtraSlots.SlotToShowAt(element.Position.x, element.Position.y));
            }

            // The game makes room for all rows, but the last ones are not in the grid any more.
            grid.m_gridRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, normalRows * s_cellSpace);
            PlayerPortrait.ShowIn(s_portrait);
        }

        private static void Hide()
        {
            if (s_panel != null)
            {
                Object.Destroy(s_panel.gameObject);
                s_panel = null;
                foreach (KeyValuePair<RectTransform, Vector2> tab in s_movedTabs.Where(tab => tab.Key != null))
                {
                    tab.Key.anchoredPosition = tab.Value;
                }

                s_movedTabs.Clear();
            }
        }

        private static void Make(InventoryGui window)
        {
            s_movedTabs.Clear();
            s_panel = new GameObject(PanelName, typeof(RectTransform)).GetComponent<RectTransform>();
            s_panel.SetParent(window.m_player, false);
            s_panel.anchorMin = Vector2.one;
            s_panel.anchorMax = Vector2.one;
            s_panel.pivot = s_topLeft;
            s_panel.anchoredPosition = Vector2.zero;
            s_panel.sizeDelta = new Vector2(Width, Height);
            MakeBackground(window.m_player);
            MakeTitle(window);
            s_portrait = MakePortraitArea();
            MoveTabs(window);
        }

        /// <summary>
        /// The board of the inventory is a little larger than the inventory itself. The window has the same top edge as that
        /// board and stands a little to the right of it, and the boards with armour and weight follow.
        /// </summary>
        private static void Align(RectTransform inventory)
        {
            Vector2 corner = Vector2.zero;
            if (s_inventoryBoard != null && s_inventoryBoard.lossyScale.x > 0f && inventory.lossyScale.x > 0f)
            {
                s_inventoryBoard.GetWorldCorners(s_corners);
                corner = (Vector2)inventory.InverseTransformPoint(s_corners[2]) - inventory.rect.max;
            }

            Vector2 place = corner + new Vector2(GapToInventory, 0f);
            s_panel.anchoredPosition = place;
            foreach (KeyValuePair<RectTransform, Vector2> tab in s_movedTabs.Where(tab => tab.Key != null))
            {
                tab.Key.anchoredPosition = tab.Value + new Vector2(place.x + Width, 0f);
            }
        }

        /// <summary>A copy of the wooden board behind the inventory, on a plain one that is there in any case.</summary>
        private static void MakeBackground(RectTransform inventory)
        {
            Image original = FindBoard(inventory);
            s_inventoryBoard = original == null ? null : original.rectTransform;
            Image plain = MakeBoard("RyfylkiPlainBoard", original == null ? 0f : EdgeOfBoard);
            plain.color = s_plainBoard;
            if (original == null)
            {
                QualityOfLifePlugin.Log.LogWarning("Found no board behind the inventory to copy, so the gear window is plain.");
                return;
            }

            Image board = MakeBoard("RyfylkiBoard", 0f);
            board.color = original.color;
            board.sprite = original.sprite;
            board.type = original.type;
            board.material = original.material;
            board.pixelsPerUnitMultiplier = original.pixelsPerUnitMultiplier;
            QualityOfLifePlugin.Log.LogInfo($"The gear window uses the board {original.name} with the picture {original.sprite.name}.");
        }

        /// <summary>The game also has a large, dark shadow there, which is almost invisible and must not be taken for the board.</summary>
        private static Image FindBoard(RectTransform inventory)
        {
            return inventory.GetComponentsInChildren<Image>(true)
                .Where(image => !image.transform.IsChildOf(s_panel) && image.enabled && image.sprite != null && image.color.a > 0.9f && image.color.maxColorComponent > DarkestBoard)
                .Where(image => IsAsWideAs(image.rectTransform, inventory))
                .OrderByDescending(image => image.sprite.name.IndexOf(BoardName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                .ThenBy(image => Mathf.Abs(image.rectTransform.rect.height - inventory.rect.height)).FirstOrDefault();
        }

        private static bool IsAsWideAs(RectTransform area, RectTransform inventory)
        {
            float part = area.rect.width / Mathf.Max(1f, inventory.rect.width);
            return part > 0.8f && part < 1.3f;
        }

        private static Image MakeBoard(string name, float inset)
        {
            RectTransform area = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(s_panel, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(inset, inset);
            area.offsetMax = new Vector2(-inset, -inset);
            return area.gameObject.AddComponent<Image>();
        }

        private static void MakeTitle(InventoryGui window)
        {
            TMP_Text title = Object.Instantiate(window.m_playerName, s_panel);
            title.name = "RyfylkiGearTitle";
            title.text = "Gear";
            title.enableAutoSizing = false;
            title.fontSize = 22f;
            title.alignment = TextAlignmentOptions.Center;
            title.raycastTarget = false;
            Place(title.rectTransform, new Rect(0f, Margin * 0.5f, Width, TitleHeight));
        }

        private static RectTransform MakePortraitArea()
        {
            return MakeArea("RyfylkiPortrait", new Rect(Margin + s_cellSpace, Margin + TitleHeight, Width - (2f * (Margin + s_cellSpace)), (s_armourRows * s_cellSpace) - RowGap));
        }

        private static RectTransform MakeArea(string name, Rect place)
        {
            RectTransform area = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(s_panel, false);
            Place(area, place);
            return area;
        }

        private static void Place(RectTransform area, Rect place)
        {
            area.anchorMin = s_topLeft;
            area.anchorMax = s_topLeft;
            area.pivot = s_topLeft;
            area.localScale = Vector3.one;
            area.anchoredPosition = new Vector2(place.x, -place.y);
            area.sizeDelta = place.size;
        }

        /// <summary>The small boards with armour and weight stick out where the new window is, so they move to its other side.</summary>
        private static void MoveTabs(InventoryGui window)
        {
            foreach (RectTransform tab in new[] { TabOf(window, window.m_armor), TabOf(window, window.m_weight) }.Where(tab => tab != null && tab.rect.width < window.m_player.rect.width * 0.5f).Distinct())
            {
                s_movedTabs[tab] = tab.anchoredPosition;
            }
        }

        private static RectTransform TabOf(InventoryGui window, TMP_Text text)
        {
            Transform part = text.transform;
            while (part != null && part.parent != window.m_player)
            {
                part = part.parent;
            }

            return part as RectTransform;
        }

        private static void ShowCell(InventoryElement element, ExtraSlot slot)
        {
            RectTransform cell = (RectTransform)element.transform;
            if (cell.parent != s_panel)
            {
                cell.SetParent(s_panel, false);
                cell.anchorMin = s_topLeft;
                cell.anchorMax = s_topLeft;
            }

            element.gameObject.SetActive(slot != null);
            if (slot == null)
            {
                // The game also finds hidden cells below the mouse.
                cell.anchoredPosition = s_outOfSight;
                return;
            }

            Vector2 topLeft = PlaceOf(slot, cell.rect.width);
            cell.anchoredPosition = new Vector2(topLeft.x + (cell.pivot.x * cell.rect.width), -topLeft.y - ((1f - cell.pivot.y) * cell.rect.height));
            ShowLabel(element, slot);
        }

        /// <summary>Armour stands in a column on each side of the picture, with potions and arrows in two rows below.</summary>
        private static Vector2 PlaceOf(ExtraSlot slot, float cellWidth)
        {
            if (!slot.IsArmour)
            {
                int row = slot.Place.x / SlotsPerRow;
                return new Vector2(Margin + (slot.Place.x % SlotsPerRow * s_cellSpace), PotionRowTop + (row * s_cellSpace));
            }

            bool isBelowLegs = slot.Place.x >= 2 * SlotsPerRow;
            bool isLeft = isBelowLegs || slot.Place.x < SlotsPerRow;
            int line = isBelowLegs ? SlotsPerRow : slot.Place.x % SlotsPerRow;
            return new Vector2(isLeft ? Margin : Width - Margin - cellWidth, Margin + TitleHeight + (line * s_cellSpace));
        }

        private static void ShowLabel(InventoryElement element, ExtraSlot slot)
        {
            Transform known = element.transform.Find(LabelName);
            TMP_Text label = known == null ? MakeLabel(element) : known.GetComponent<TMP_Text>();
            string key = slot.Key == null ? string.Empty : slot.Key.Value.ToString();
            label.text = element.m_used ? key : slot.Label;
            label.alignment = element.m_used ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;
        }

        private static TMP_Text MakeLabel(InventoryElement element)
        {
            TMP_Text label = Object.Instantiate(element.transform.Find("binding").GetComponent<TMP_Text>(), element.transform);
            label.name = LabelName;
            label.enabled = true;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 7f;
            label.fontSizeMax = 14f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate;
            RectTransform area = label.rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(LabelMargin, LabelMargin);
            area.offsetMax = new Vector2(-LabelMargin, -LabelMargin);
            return label;
        }
    }
}
