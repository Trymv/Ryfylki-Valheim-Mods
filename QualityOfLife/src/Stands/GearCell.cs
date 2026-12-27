using System;
using RyfylkiQualityOfLife.Common;
using TMPro;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>One place for gear or an item in the window of an armour stand. It looks like a cell of the inventory.</summary>
    internal sealed class GearCell
    {
        private static readonly Color s_unusable = new Color(0.4f, 0.4f, 0.4f, 1f);
        private readonly InventoryElement _element;
        private readonly UIInputHandler _clicks;
        private readonly TMP_Text _label;
        private readonly string _name;
        private readonly Func<ItemDrop.ItemData> _readItem;
        private readonly Func<ItemDrop.ItemData, bool> _isMarked;
        private readonly Func<ItemDrop.ItemData, bool> _isUsable;

        /// <param name="parent">The board on which it stands.</param>
        /// <param name="corner">Its top left corner on the board.</param>
        /// <param name="name">Shown while it is empty.</param>
        /// <param name="readItem">Gives what is there now, or null.</param>
        /// <param name="isMarked">Whether the item gets the blue background of worn things.</param>
        /// <param name="isUsable">Other items are shown dark.</param>
        public GearCell(RectTransform parent, Vector2 corner, string name, Func<ItemDrop.ItemData> readItem, Func<ItemDrop.ItemData, bool> isMarked, Func<ItemDrop.ItemData, bool> isUsable)
        {
            _name = name;
            _isMarked = isMarked;
            _isUsable = isUsable;
            _readItem = readItem;
            GameObject cell = UnityEngine.Object.Instantiate(InventoryGui.instance.m_playerGrid.m_elementPrefab, parent);
            cell.name = "RyfylkiCell";
            _element = cell.GetComponent<InventoryElement>();
            _element.Initialize(0, 0);
            _element.transform.Find("binding").GetComponent<TMP_Text>().enabled = false;
            _element.m_selected.SetActive(false);
            _label = GamePanels.AddCellLabel(_element, "RyfylkiSlotName");
            RectTransform area = (RectTransform)cell.transform;
            GamePanels.Place(area, new Rect(corner.x, corner.y, area.rect.width, area.rect.height));
            RemoveDragging(cell);
            _clicks = cell.GetComponentInChildren<UIInputHandler>();
        }

        public void SetClicks(Action<GearCell> onLeft, Action<GearCell> onRight)
        {
            _clicks.m_onLeftDown = _ => onLeft(this);
            _clicks.m_onRightDown = _ => onRight(this);
        }

        public RectTransform Area => (RectTransform)_element.transform;

        public ItemDrop.ItemData Item { get; private set; }

        public void Refresh()
        {
            ItemDrop.ItemData previous = Item;
            Item = _readItem();
            bool hasItem = Item != null;
            _label.text = hasItem ? string.Empty : _name;
            _element.m_icon.enabled = hasItem;
            _element.m_equiped.enabled = hasItem && _isMarked(Item);
            _element.m_queued.enabled = false;
            _element.m_noteleport.enabled = false;
            _element.m_food.enabled = false;
            _element.m_amount.enabled = hasItem && Item.m_shared.m_maxStackSize > 1;
            _element.m_quality.enabled = hasItem && Item.m_shared.m_maxQuality > 1;
            bool isWorn = hasItem && Item.m_shared.m_useDurability && Item.m_durability < Item.GetMaxDurability();
            _element.m_durability.gameObject.SetActive(isWorn);
            if (!hasItem)
            {
                _element.m_tooltip.Set(string.Empty, string.Empty);
                return;
            }

            _element.m_icon.sprite = Item.GetIcon();
            _element.m_icon.color = _isUsable(Item) ? Color.white : s_unusable;
            _element.m_amount.text = $"{Item.m_stack}/{Item.m_shared.m_maxStackSize}";
            _element.m_quality.text = Item.m_quality.ToString();
            if (isWorn)
            {
                _element.m_durability.SetValue(Item.GetDurabilityPercentage());
                _element.m_durability.ResetColor();
            }

            if (Item != previous)
            {
                _element.m_tooltip.Set(Item.m_shared.m_name, Item.GetTooltip());
            }
        }

        private static void RemoveDragging(GameObject cell)
        {
            foreach (UIDragHandler dragging in cell.GetComponentsInChildren<UIDragHandler>(true))
            {
                UnityEngine.Object.Destroy(dragging);
            }
        }
    }
}
