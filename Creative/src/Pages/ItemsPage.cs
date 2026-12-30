using System;
using System.Collections.Generic;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>All items: click to get them, or to see how they are made.</summary>
    internal sealed class ItemsPage : MenuPage
    {
        private const float FieldWidth = 62f;
        private const float LabelWidth = 74f;
        private const int LeftButton = 0;
        private const int RightButton = 1;
        private const int MiddleButton = 2;

        private static readonly Color s_variantColor = new Color(1f, 0.63f, 0.2f);
        private static readonly ItemGroup[] s_groups = (ItemGroup[])Enum.GetValues(typeof(ItemGroup));

        private readonly ItemCatalog _catalog;
        private readonly RecipeView _recipe;
        private readonly ScrollGrid _grid = new ScrollGrid(60f, 62f);
        private readonly NumberField _amount = new NumberField(1, 1);
        private readonly NumberField _quality = new NumberField(1, 1);
        private readonly ConfirmButton _removeButton = new ConfirmButton("Remove all items on the ground nearby", "Click again. The items are lost");
        private string _search = string.Empty;
        private ItemGroup _group = ItemGroup.All;
        private string _shownList;
        private List<CatalogItem> _items = new List<CatalogItem>();
        private string _hint = string.Empty;

        public ItemsPage(CreativePlugin plugin) : base(plugin)
        {
            _catalog = new ItemCatalog(plugin.Options);
            _recipe = new RecipeView(_catalog);
        }

        public override string Name => "Items";

        public override bool NeedsCheats => false;

        public override void Draw(Rect area)
        {
            if (_recipe.IsOpen)
            {
                _recipe.Draw(area, Plugin.Cheats.IsOn ? Give : (Action<CatalogItem, int>)null);
                return;
            }

            DrawFields(new Rect(area.x, area.y, area.width, MenuStyle.RowHeight));
            float top = area.y + MenuStyle.RowHeight + MenuStyle.Gap;
            top = DrawGroups(new Rect(area.x, top, area.width, 28f)) + MenuStyle.Gap;
            float bottom = area.yMax - (Plugin.Cheats.IsOn ? MenuStyle.RowHeight + MenuStyle.Gap : 0f);
            FindItems();
            _hint = string.Empty;
            _grid.Draw(Rect.MinMaxRect(area.x, top, area.xMax, bottom - 46f), _items.Count, DrawItem);
            GUI.Label(new Rect(area.x, bottom - 44f, area.width, 44f), _hint.Length > 0 ? _hint : DescribeButtons(), MenuStyle.Hint);
            if (Plugin.Cheats.IsOn)
            {
                DrawRemoveButton(new Rect(area.x, bottom, area.width, MenuStyle.RowHeight + MenuStyle.Gap));
            }
        }

        private void DrawRemoveButton(Rect area)
        {
            GUILayout.BeginArea(area);
            if (_removeButton.Draw())
            {
                GroundCleaner.RemoveNearby(Player.m_localPlayer, Plugin.Options.RemoveRadius.Value);
            }

            GUILayout.EndArea();
        }

        private void DrawFields(Rect row)
        {
            float numbersWidth = Plugin.Cheats.IsOn ? 2f * (FieldWidth + LabelWidth + MenuStyle.Gap) : 0f;
            GUI.Label(new Rect(row.x, row.y, LabelWidth, row.height), "Search", MenuStyle.Label);
            _search = GUI.TextField(new Rect(row.x + LabelWidth, row.y, row.width - LabelWidth - numbersWidth, row.height), _search, 40, MenuStyle.Field);
            if (numbersWidth > 0f)
            {
                float left = row.xMax - numbersWidth + MenuStyle.Gap;
                DrawNumber(new Rect(left, row.y, LabelWidth, row.height), "Amount", _amount);
                DrawNumber(new Rect(left + LabelWidth + FieldWidth + MenuStyle.Gap, row.y, LabelWidth, row.height), "Quality", _quality);
            }
        }

        private static void DrawNumber(Rect labelArea, string label, NumberField field)
        {
            GUI.Label(labelArea, label, MenuStyle.Label);
            field.Draw(new Rect(labelArea.xMax, labelArea.y, FieldWidth, labelArea.height));
        }

        /// <returns>The bottom of the last row.</returns>
        private float DrawGroups(Rect firstRow)
        {
            const int ColumnCount = 5;
            float width = firstRow.width / ColumnCount;
            for (int i = 0; i < s_groups.Length; i++)
            {
                Rect button = new Rect(firstRow.x + ((i % ColumnCount) * width), firstRow.y + ((i / ColumnCount) * (firstRow.height + 3f)), width - 3f, firstRow.height);
                if (GUI.Button(button, s_groups[i].ToString(), s_groups[i] == _group ? MenuStyle.ChosenButton : MenuStyle.Button))
                {
                    _group = s_groups[i];
                }
            }

            int rowCount = Mathf.CeilToInt(s_groups.Length / (float)ColumnCount);
            return firstRow.y + (rowCount * (firstRow.height + 3f));
        }

        /// <summary>Looks for items only when something changed, and not between the two halves of drawing one frame.</summary>
        private void FindItems()
        {
            string wantedList = $"{_group}|{_search}|{Plugin.Options.FavouriteItems.Value}|{(_group == ItemGroup.Recent ? Plugin.Options.RecentItems.Value : string.Empty)}|{ObjectDB.instance.GetInstanceID()}";
            if (Event.current.type != EventType.Layout || wantedList == _shownList)
            {
                return;
            }

            if (_shownList == null || !_shownList.StartsWith($"{_group}|{_search}|", StringComparison.Ordinal))
            {
                _grid.ScrollToTop();
            }

            _shownList = wantedList;
            _items = _catalog.Find(_group, _search);
        }

        private string DescribeButtons()
        {
            return Plugin.Cheats.IsOn
                ? "Click: get the item.   Right-click: how it is made.   Middle-click: favourite."
                : "Click an item to see how it is made.   Middle-click: favourite.";
        }

        private void DrawItem(int index, Rect cell, bool isUnderMouse)
        {
            CatalogItem item = _items[index];
            MenuStyle.Fill(cell, isUnderMouse ? new Color(1f, 0.8f, 0.5f, 0.25f) : new Color(0f, 0f, 0f, 0.35f));
            MenuStyle.DrawIcon(new Rect(cell.x + 5f, cell.y + 5f, cell.width - 10f, cell.height - 10f), item.Icon);
            if (item.Variant != null)
            {
                MenuStyle.Fill(new Rect(cell.x, cell.yMax - 3f, cell.width, 3f), s_variantColor);
            }

            if (!isUnderMouse)
            {
                return;
            }

            _hint = item.Name + (_catalog.IsFavourite(item) ? "   (favourite)" : string.Empty)
                + (item.HighestQuality > 1 ? $"   Quality 1 to {item.HighestQuality}" : string.Empty);
            if (Event.current.type == EventType.MouseDown)
            {
                Click(item, Event.current.button);
                Event.current.Use();
            }
        }

        private void Click(CatalogItem item, int button)
        {
            if (button == MiddleButton)
            {
                _catalog.ToggleFavourite(item);
            }
            else if (button == LeftButton && Plugin.Cheats.IsOn)
            {
                Give(item, _quality.Read(item.HighestQuality));
            }
            else if (button == LeftButton || button == RightButton)
            {
                _recipe.Open(item);
            }
        }

        private void Give(CatalogItem item, int quality)
        {
            ItemGiver.Give(Player.m_localPlayer, item, _amount.Read(Plugin.Options.MaximumItems.Value), quality);
            _catalog.RememberUse(item);
        }
    }
}
