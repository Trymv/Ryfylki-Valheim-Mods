using System.Collections.Generic;
using System.Linq;
using RyfylkiUI.Common;
using RyfylkiUI.Slots;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Sheet
{
    /// <summary>
    /// A window beside the inventory with the places for armour, jewellery, potions and arrows around a picture of the player. The
    /// places are cells of the game's own grid that are moved here, so clicking and dragging works as in the inventory.
    /// </summary>
    internal static class EquipmentPanel
    {
        private const string LabelName = "RyfylkiSlotName";
        private const float Margin = 16f;
        private const float TitleTop = 12f;
        private const float CellsTop = 58f;
        private const float CellSize = 64f;
        private const float RowStep = 70f;
        private const float SmallStep = 66f;
        private const float GapBeforeArrows = 8f;
        private const float RowGap = 10f;
        private const int LineCount = 6;
        private const int SlotsOfOneKind = 3;
        private const float WeightIconSize = 26f;

        /// <summary>The lines from the top for the places in the first hidden row: head, chest, legs, cloak, utility, trinket and belt.</summary>
        private static readonly int[] s_armourLines = { 0, 2, 4, 1, 5, 5, 3 };
        private const int TrinketColumn = 5;
        private const int JewelleryRow = 2;

        private static readonly Vector2 s_topLeft = new Vector2(0f, 1f);
        private static readonly Vector2 s_outOfSight = new Vector2(-20000f, 0f);

        private static RectTransform s_panel;
        private static RectTransform s_portrait;
        private static Portrait s_portraitCamera;
        private static TMP_Text s_weight;
        private static TMP_Text s_armour;

        public static RectTransform Panel => s_panel;

        public static bool IsShown => s_panel != null && s_panel.gameObject.activeSelf;

        public static float Width => (2f * Margin) + (5f * SmallStep) + GapBeforeArrows + CellSize;

        public static float Height => LowerRowTop + CellSize + Margin;

        private static float LowerRowTop => CellsTop + (LineCount * RowStep) + RowGap - (RowStep - CellSize);

        public static void Show(InventoryGrid grid)
        {
            Inventory inventory = grid.GetInventory();
            if (!ExtraSlots.IsExtended(inventory))
            {
                Hide();
                return;
            }

            if (s_panel == null)
            {
                Make(InventoryGui.instance);
            }

            int normalRows = ExtraSlots.NormalRowsOf(inventory);
            foreach (InventoryElement element in GameAccess.ElementsOf(grid).Where(element => element.Position.y >= normalRows))
            {
                ShowCell(element, ExtraSlots.SlotToShowAt(element.Position.x, element.Position.y));
            }

            // The game makes room for all rows, but the last ones are not in the grid any more.
            grid.m_gridRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, normalRows * grid.m_elementSpace);
            ShowPortrait();
            ShowNumbers(InventoryGui.instance);
        }

        /// <summary>By now the game has made new cells without the hidden rows, so nothing it still uses is in here.</summary>
        private static void Hide()
        {
            if (s_panel != null)
            {
                Object.Destroy(s_panel.gameObject);
                s_panel = null;
            }
        }

        private static void Make(InventoryGui window)
        {
            s_panel = GamePanels.MakeArea(window.m_player, "RyfylkiEquipment", new Rect(0f, 0f, Width, Height));
            PanelLook.AddBoard(s_panel, window, "Equipment", TitleTop);
            float left = Margin + CellSize + RowGap;
            float width = Width - (2f * left);
            Rect pictureArea = new Rect(left, CellsTop, width, ((LineCount - 1) * RowStep) - (RowStep - CellSize));
            RectTransform frame = GamePanels.MakeArea(s_panel, "RyfylkiPictureFrame", pictureArea);
            PanelLook.AddSunkenPlace(frame);
            s_portrait = UiParts.MakeArea(frame, "RyfylkiPortrait");
            UiParts.Fill(s_portrait, 4f);
            MakeNumbers(window, new Rect(left, CellsTop + ((LineCount - 1) * RowStep), width, CellSize));
        }

        /// <summary>The weight, and the armour above it when the list with attributes does not show it.</summary>
        private static void MakeNumbers(InventoryGui window, Rect place)
        {
            RectTransform area = GamePanels.MakeArea(s_panel, "RyfylkiNumbers", place);
            PanelLook.AddSunkenPlace(area);
            s_armour = MakeNumber(area, window, "ac_bkg_large", 0.75f);
            s_weight = MakeNumber(area, window, "weight_icon_32", 0.5f);
        }

        private static TMP_Text MakeNumber(RectTransform area, InventoryGui window, string iconName, float height)
        {
            TextMeshProUGUI text = UiParts.MakeText(area, "RyfylkiNumber", 20f, UiParts.Parchment, TextAlignmentOptions.Center);
            text.font = window.m_recipeName.font;
            RectTransform place = text.rectTransform;
            place.anchorMin = new Vector2(0f, height);
            place.anchorMax = new Vector2(1f, height);
            place.offsetMin = new Vector2(WeightIconSize + 10f, -14f);
            place.offsetMax = new Vector2(-WeightIconSize - 10f, 14f);
            Image icon = UiParts.MakeImage(text.transform, "RyfylkiIcon", GameSprites.Find(iconName), Color.white);
            icon.enabled = icon.sprite != null;
            icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(-WeightIconSize * 0.5f, 0f);
            icon.rectTransform.sizeDelta = Vector2.one * WeightIconSize;
            return text;
        }

        private static void ShowNumbers(InventoryGui window)
        {
            bool isArmourHere = !UiPlugin.Options.Attributes.Value;
            s_weight.text = window.m_weight.text;
            s_armour.text = window.m_armor.text;
            s_armour.gameObject.SetActive(isArmourHere);
            float height = isArmourHere ? 0.27f : 0.5f;
            RectTransform place = s_weight.rectTransform;
            place.anchorMin = new Vector2(0f, height);
            place.anchorMax = new Vector2(1f, height);
        }

        private static void ShowPortrait()
        {
            bool isWanted = UiPlugin.Options.PlayerPicture.Value;
            s_portrait.gameObject.SetActive(isWanted);
            if (!isWanted)
            {
                return;
            }

            if (s_portraitCamera == null)
            {
                s_portraitCamera = Portrait.Make();
            }

            s_portraitCamera.ShowIn(s_portrait, Player.m_localPlayer.transform, Player.m_localPlayer.GetVisual());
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

            Vector2 topLeft = PlaceOf(slot);
            cell.anchoredPosition = new Vector2(topLeft.x + (cell.pivot.x * cell.rect.width), -topLeft.y - ((1f - cell.pivot.y) * cell.rect.height));
            ShowLabel(element, slot);
        }

        private static Vector2 PlaceOf(ExtraSlot slot)
        {
            float right = Width - Margin - CellSize;
            if (slot.Place.y == JewelleryRow)
            {
                return new Vector2(right, CellsTop + (slot.Place.x * RowStep));
            }

            if (slot.IsArmour)
            {
                return new Vector2(slot.Place.x == TrinketColumn ? right : Margin, CellsTop + (s_armourLines[slot.Place.x] * RowStep));
            }

            float gap = slot.Place.x < SlotsOfOneKind ? 0f : GapBeforeArrows;
            return new Vector2(Margin + (slot.Place.x * SmallStep) + gap, LowerRowTop);
        }

        private static void ShowLabel(InventoryElement element, ExtraSlot slot)
        {
            Transform known = element.transform.Find(LabelName);
            TMP_Text label = known == null ? GamePanels.AddCellLabel(element, LabelName) : known.GetComponent<TMP_Text>();
            string key = slot.Key == null ? string.Empty : slot.Key.Value.ToString();
            label.text = element.m_used ? key : slot.Label;
            label.alignment = element.m_used ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;
            label.color = element.m_used ? Color.white : new Color(UiParts.Parchment.r, UiParts.Parchment.g, UiParts.Parchment.b, 0.6f);
        }
    }
}
