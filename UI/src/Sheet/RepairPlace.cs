using RyfylkiUI.Display;
using UnityEngine;

namespace RyfylkiUI.Sheet
{
    /// <summary>
    /// The hammer for repairing hangs on the left side of the crafting window, on top of the attributes. It moves into the upper
    /// right corner of the crafting window while there is something beside the inventory.
    /// </summary>
    internal static class RepairPlace
    {
        private static readonly Vector2 s_fromUpperRightCorner = new Vector2(-58f, -50f);
        private static MovedPart s_hammer;

        public static void Update(InventoryGui window)
        {
            RectTransform hammer = (RectTransform)window.m_repairButton.transform;
            if (s_hammer == null || s_hammer.Area != hammer)
            {
                s_hammer = new MovedPart(hammer);
            }

            if (!EquipmentPanel.IsShown && !AttributePanel.IsShown)
            {
                s_hammer.PutBack();
                return;
            }

            hammer.anchorMin = Vector2.one;
            hammer.anchorMax = Vector2.one;
            s_hammer.MoveTo(s_fromUpperRightCorner);

            // The wooden plates behind its old place would stick out over the attributes.
            window.m_repairPanel.gameObject.SetActive(false);
            window.m_repairPanelSelection.gameObject.SetActive(false);
        }
    }
}
