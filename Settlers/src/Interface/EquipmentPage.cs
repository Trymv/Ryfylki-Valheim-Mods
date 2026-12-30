using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>
    /// The gear of a settler beside the inventory of the player, as the window of the armour stands in Ryfylki - Quality of Life+.
    /// A click with either button moves an item to the other side, and it can also be dragged to a place.
    /// </summary>
    internal sealed class EquipmentPage
    {
        private const float Step = ItemPainter.Size + 4f;
        private const float Edge = 6f;
        private const float PictureLeft = Edge + Step + 4f;
        private const float PictureWidth = 220f;
        private const float RightLeft = PictureLeft + PictureWidth + 2f;
        private const float InventoryLeft = RightLeft + Step + 34f;
        private const float Top = 40f;
        private const float GearHeight = Step * 6f;
        private const int CarriedInRow = 5;
        private const float DragDistance = 8f;

        private static readonly GearPlace[] s_leftPlaces = { GearPlace.Head, GearPlace.Chest, GearPlace.Legs, GearPlace.Cape };
        private static readonly GearPlace[] s_rightPlaces = { GearPlace.Weapon, GearPlace.Shield };

        private Portrait _portrait;
        private ItemSlot _pressed;
        private Vector2 _pressedAt;
        private bool _isDragging;

        public void Draw(Player player, ITown town, SettlerRecord settler)
        {
            Inventory own = player.GetInventory();
            int carriedRows = (settler.Carried.Count + CarriedInRow - 1) / CarriedInRow;
            float height = Top + Mathf.Max(GearHeight + 44f + Mathf.Max(1, carriedRows) * Step, own.GetHeight() * Step);
            float width = InventoryLeft + own.GetWidth() * Step + Edge;
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect page = GUILayoutUtility.GetRect(width, height + Edge, GUILayout.Width(width));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUI.BeginGroup(page);
            Controls.DrawShadowed(new Rect(Edge, 0f, 340f, 30f), "Equipment", WindowStyles.Heading);
            Controls.DrawShadowed(new Rect(InventoryLeft + Edge, 0f, 400f, 30f), "Your inventory", WindowStyles.Heading);
            Controls.DrawShadowed(new Rect(Edge, Top + GearHeight + 4f, 340f, 30f), settler.Carried.Count == 0 ? "Carries nothing" : "Carries", WindowStyles.Heading);
            DrawPicture(settler);
            List<ItemSlot> slots = MakeSlots(own, settler);
            slots.ForEach(slot => DrawSlot(slot));
            ReadMouse(player, town, settler.Id, slots);
            GUI.EndGroup();
        }

        /// <summary>Call this when the window closes or shows something else.</summary>
        public void Forget()
        {
            _pressed = null;
            _isDragging = false;
        }

        private static List<ItemSlot> MakeSlots(Inventory own, SettlerRecord settler)
        {
            List<ItemSlot> slots = new List<ItemSlot>();
            slots.AddRange(s_leftPlaces.Select((place, row) => MakeGearSlot(settler, place, 0f, row)));
            slots.AddRange(s_rightPlaces.Select((place, row) => MakeGearSlot(settler, place, RightLeft, row)));
            slots.AddRange(Enumerable.Range(0, ToolBox.Places).Select(index => new ItemSlot(SlotKind.Tool, At(RightLeft, 0, index + s_rightPlaces.Length + 1), ToolBox.ItemAt(settler, index)) { Title = $"Tool {index + 1}", Index = index }));
            slots.AddRange(settler.Carried.Select((goods, index) => MakeCarriedSlot(goods, index)).Where(slot => slot != null));
            for (int index = 0; index < own.GetWidth() * own.GetHeight(); index++)
            {
                int column = index % own.GetWidth();
                int row = index / own.GetWidth();
                slots.Add(new ItemSlot(SlotKind.Player, At(InventoryLeft, column, row), own.GetItemAt(column, row)) { Index = index });
            }

            return slots;
        }

        private static ItemSlot MakeGearSlot(SettlerRecord settler, GearPlace place, float left, int row)
        {
            string title = place == GearPlace.Weapon ? "Main hand" : place == GearPlace.Shield ? "Off hand" : place.ToString();
            return new ItemSlot(SlotKind.Gear, At(left, 0, row), GearBox.ItemAt(settler, place)) { Title = title, Gear = place };
        }

        private static ItemSlot MakeCarriedSlot(KeyValuePair<string, int> goods, int index)
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(goods.Key);
            if (prefab == null)
            {
                return null;
            }

            ItemDrop.ItemData item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            item.m_dropPrefab = prefab;
            item.m_stack = goods.Value;
            Rect place = At(0f, index % CarriedInRow, index / CarriedInRow);
            place.y += GearHeight + 38f;
            return new ItemSlot(SlotKind.Carried, place, item) { Index = index };
        }

        private static Rect At(float left, int column, int row) => new Rect(left + Edge + column * Step, Top + row * Step, ItemPainter.Size, ItemPainter.Size);

        private static bool IsUsable(ItemSlot slot) => slot.Kind != SlotKind.Player || GearBox.PlaceOf(slot.Item) != null || ToolBox.CanUse(slot.Item);

        private void DrawPicture(SettlerRecord settler)
        {
            Rect place = new Rect(PictureLeft, Top, PictureWidth, GearHeight - 4f);
            ItemPainter.Fill(place, new Color(0f, 0f, 0f, 0.6f));
            SettlerBody body = SettlerBody.Of(settler.Id);
            if (body == null)
            {
                GUI.Label(place, settler.IsAway ? "Away" : settler.IsAlive ? "Not here" : "Dead", WindowStyles.CellName);
                return;
            }

            _portrait = _portrait != null ? _portrait : Portrait.Make(PictureWidth / place.height);
            GUI.DrawTexture(place, _portrait.Show(body));
            GUI.Box(place, GUIContent.none, WindowStyles.Frame);
        }

        private void DrawSlot(ItemSlot slot)
        {
            bool isHovered = slot.Place.Contains(Event.current.mousePosition);
            bool isTarget = _isDragging && !_pressed.IsSame(slot) && slot.Kind != SlotKind.Player && slot.Accepts(_pressed.Item);
            ItemPainter.DrawPlace(slot.Place, slot.Item == null ? slot.Title : null, isHovered || isTarget);
            if (slot.Item == null)
            {
                return;
            }

            bool isBeingDragged = _isDragging && _pressed.IsSame(slot);
            ItemPainter.DrawItem(slot.Place, slot.Item, IsUsable(slot) && !isBeingDragged, slot.Item.m_equipped);
            if (isHovered && !_isDragging)
            {
                CityWindow.ShowTooltip($"<size=20>{slot.Item.m_shared.m_name}</size>\n{slot.Item.GetTooltip()}");
            }
        }

        private void ReadMouse(Player player, ITown town, long settlerId, List<ItemSlot> slots)
        {
            Event now = Event.current;
            ItemSlot hovered = slots.Find(slot => slot.Place.Contains(now.mousePosition));
            if (now.type == EventType.MouseDown && now.button == 1 && hovered?.Item != null)
            {
                Forget();
                CityWindow.AfterDrawing(() => GearTransfer.Click(player, town, settlerId, hovered));
                now.Use();
            }
            else if (now.type == EventType.MouseDown && now.button == 0 && hovered?.Item != null)
            {
                _pressed = hovered;
                _pressedAt = now.mousePosition;
                now.Use();
            }
            else if (_pressed != null && now.rawType == EventType.MouseUp && now.button == 0)
            {
                Release(player, town, settlerId, hovered);
                now.Use();
            }
            else if (_pressed != null)
            {
                _isDragging = _isDragging || Vector2.Distance(now.mousePosition, _pressedAt) > DragDistance;
                DrawDraggedItem(now.mousePosition);
            }
        }

        private void Release(Player player, ITown town, long settlerId, ItemSlot target)
        {
            ItemSlot source = _pressed;
            bool wasDragging = _isDragging;
            Forget();
            if (!wasDragging)
            {
                CityWindow.AfterDrawing(() => GearTransfer.Click(player, town, settlerId, source));
            }
            else if (target != null)
            {
                CityWindow.AfterDrawing(() => GearTransfer.Drop(player, town, settlerId, source, target));
            }
        }

        private void DrawDraggedItem(Vector2 mouse)
        {
            if (_isDragging)
            {
                ItemPainter.DrawIcon(new Rect(mouse.x - ItemPainter.Size * 0.5f, mouse.y - ItemPainter.Size * 0.5f, ItemPainter.Size, ItemPainter.Size), _pressed.Item, true);
            }
        }
    }
}
