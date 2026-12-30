using System;
using System.Collections.Generic;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>Shows how an item is made. Its ingredients can be clicked as well.</summary>
    internal sealed class RecipeView
    {
        private const float IconSize = 64f;
        private const float VariantPictureSize = 128f;

        private readonly ItemCatalog _catalog;
        private readonly Stack<CatalogItem> _earlierItems = new Stack<CatalogItem>();
        private CatalogItem _item;
        private CatalogItem _clickedItem;
        private List<ItemSource> _sources = new List<ItemSource>();
        private int _quality = 1;
        private Vector2 _scrollPosition;

        public RecipeView(ItemCatalog catalog)
        {
            _catalog = catalog;
        }

        public bool IsOpen => _item != null;

        public void Open(CatalogItem item)
        {
            _earlierItems.Clear();
            Show(item);
        }

        /// <param name="give">Gives the item with a quality. Null without cheats.</param>
        public void Draw(Rect area, Action<CatalogItem, int> give)
        {
            GUILayout.BeginArea(area);
            bool wantsBack = DrawButtons(give);
            DrawDescription();
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            if (_sources.Count == 0)
            {
                GUILayout.Label("This is not made or dropped by anything this list knows. It may be found in the world, or sold by a trader.", MenuStyle.Label);
            }

            foreach (ItemSource source in _sources)
            {
                DrawSource(source);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            ChangeItem(wantsBack);
        }

        /// <summary>After drawing, because the list may not change while it is drawn.</summary>
        private void ChangeItem(bool wantsBack)
        {
            if (_clickedItem != null)
            {
                _earlierItems.Push(_item);
                Show(_clickedItem);
                _clickedItem = null;
            }
            else if (wantsBack)
            {
                Show(_earlierItems.Count > 0 ? _earlierItems.Pop() : null);
            }
        }

        private void Show(CatalogItem item)
        {
            _item = item;
            _quality = 1;
            _scrollPosition = Vector2.zero;
            FindSources();
        }

        private void FindSources() => _sources = _item == null ? new List<ItemSource>() : ItemSourceFinder.Find(_item, _quality);

        private bool DrawButtons(Action<CatalogItem, int> give)
        {
            GUILayoutOption height = GUILayout.Height(MenuStyle.RowHeight);
            GUILayout.BeginHorizontal();
            bool wantsBack = GUILayout.Button("Back", MenuStyle.Button, height);
            if (GUILayout.Button(_catalog.IsFavourite(_item) ? "Remove favourite" : "Add favourite", MenuStyle.Button, height))
            {
                _catalog.ToggleFavourite(_item);
            }

            if (give != null && GUILayout.Button("Get it", MenuStyle.Button, height))
            {
                give(_item, _quality);
            }

            GUILayout.EndHorizontal();
            return wantsBack;
        }

        private void DrawDescription()
        {
            GUILayout.BeginHorizontal();
            float size = _item.Variant == null ? IconSize : VariantPictureSize;
            MenuStyle.DrawIcon(GUILayoutUtility.GetRect(size, size, GUILayout.Width(size)), _item.Icon);
            GUILayout.BeginVertical();
            GUILayout.Label(_item.Name, MenuStyle.Heading);
            GUILayout.Label(GameText.Translate(_item.Item.m_shared.m_description), MenuStyle.Hint);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (_item.HighestQuality > 1)
            {
                DrawQualities();
            }
        }

        private void DrawQualities()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Quality", MenuStyle.Label, GUILayout.Width(60f));
            for (int quality = 1; quality <= _item.HighestQuality; quality++)
            {
                if (GUILayout.Button(quality.ToString(), quality == _quality ? MenuStyle.ChosenButton : MenuStyle.Button, GUILayout.Width(36f), GUILayout.Height(28f)))
                {
                    _quality = quality;
                    FindSources();
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawSource(ItemSource source)
        {
            GUILayout.Space(MenuStyle.Gap);
            GUILayout.Label(source.Description, MenuStyle.Label);
            foreach (KeyValuePair<string, int> ingredient in source.Ingredients)
            {
                CatalogItem item = _catalog.Get(ingredient.Key);
                string text = $"          {ingredient.Value}  {(item == null ? ingredient.Key : item.Name)}";
                Rect row = GUILayoutUtility.GetRect(new GUIContent(text), MenuStyle.Button, GUILayout.Height(38f), GUILayout.ExpandWidth(true));
                if (GUI.Button(row, GUIContent.none, MenuStyle.Button) && item != null)
                {
                    _clickedItem = item;
                }

                GUI.Label(row, text, MenuStyle.Label);
                MenuStyle.DrawIcon(new Rect(row.x + 3f, row.y + 2f, 34f, 34f), item?.Icon);
            }
        }
    }
}
