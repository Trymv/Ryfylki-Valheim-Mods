using System.Collections.Generic;
using System.Linq;
using Ryfylki.Shared;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>The menu that covers the crafting panel of the inventory.</summary>
    internal sealed class CreativeMenu
    {
        private const float DesignHeight = 1080f;
        private const float TabHeight = 32f;

        private readonly CreativePlugin _plugin;
        private readonly InventoryButton _button;
        private readonly MenuPage[] _pages;
        private MenuPage _page;
        private bool _isOpen;
        private bool _isBehindGameWindow;
        private bool _wasChosenLast;
        private bool _wasInventoryVisible;

        public CreativeMenu(CreativePlugin plugin)
        {
            _plugin = plugin;
            _button = new InventoryButton(SwitchBetweenMenuAndCrafting);
            _pages = new MenuPage[] { new CheatsPage(plugin), new ItemsPage(plugin), new MonstersPage(plugin), new WorldPage(plugin), new PlayerPage(plugin), new WhiteListPage(plugin) };
            _page = _pages[0];
        }

        /// <summary>True while a text field has the keyboard.</summary>
        public bool IsTyping { get; private set; }

        public void Update()
        {
            bool canBeOpen = Player.m_localPlayer != null && InventoryGui.instance != null && InventoryGui.IsVisible();
            bool hasJustOpened = canBeOpen && !_wasInventoryVisible;
            _wasInventoryVisible = canBeOpen;
            if (hasJustOpened)
            {
                // The search field in the settings window may still have the keyboard, which would keep the inventory from closing.
                GUIUtility.keyboardControl = 0;
            }

            _isOpen = hasJustOpened ? ShouldOpenWithInventory() : _isOpen && canBeOpen;
            _isBehindGameWindow = _isOpen && IsGameWindowOpen(InventoryGui.instance);
            IsTyping = IsTyping && _isOpen && !_isBehindGameWindow;
            if (canBeOpen)
            {
                _button.Update(_isOpen);
            }
        }

        public void Draw()
        {
            if (!_isOpen || _isBehindGameWindow || Player.m_localPlayer == null)
            {
                return;
            }

            MenuStyle.Prepare();
            ReleaseKeyboardWhenNeeded();
            TextFieldKeys.LeaveFieldOnEnter();
            Matrix4x4 normalMatrix = GUI.matrix;
            float scale = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Rect panel = _button.FindContentArea(scale, out float titleTop);
            GUI.Label(Rect.MinMaxRect(panel.x, titleTop, panel.xMax, titleTop + 44f), "Creative", MenuStyle.Title);
            DrawTabs(new Rect(panel.x, panel.y, panel.width, TabHeight));
            DrawPage(Rect.MinMaxRect(panel.x, panel.y + TabHeight + MenuStyle.Gap, panel.xMax, panel.yMax));
            GUI.matrix = normalMatrix;
            IsTyping = GUIUtility.keyboardControl != 0;
        }

        /// <summary>A player who uses a workbench wants to craft, so the menu stays closed there until the button is clicked.</summary>
        private bool ShouldOpenWithInventory() => _wasChosenLast && Player.m_localPlayer.GetCurrentCraftingStation() == null;

        private void SwitchBetweenMenuAndCrafting()
        {
            _isOpen = !_isOpen;
            _wasChosenLast = _isOpen;
        }

        /// <summary>The menu is drawn on top of everything in the game, so it must be hidden while a window covers the inventory.</summary>
        private static bool IsGameWindowOpen(InventoryGui inventory)
        {
            return inventory.IsTextPanelOpen || inventory.IsSkillsPanelOpen || inventory.IsTrophisPanelOpen || inventory.IsAchievementsPanelOpen
                || inventory.m_splitDialog.IsActive || inventory.m_variantDialog.gameObject.activeInHierarchy;
        }

        /// <summary>A click outside a text field, or Escape, gives the keys back to the game.</summary>
        private static void ReleaseKeyboardWhenNeeded()
        {
            Event current = Event.current;
            if (current.type == EventType.MouseDown || (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape))
            {
                GUIUtility.keyboardControl = 0;
            }
        }

        private void DrawTabs(Rect row)
        {
            List<MenuPage> visiblePages = _pages.Where(page => page.IsVisible).ToList();
            float width = row.width / visiblePages.Count;
            for (int i = 0; i < visiblePages.Count; i++)
            {
                Rect tab = new Rect(row.x + (i * width), row.y, width - 3f, row.height);
                if (GUI.Button(tab, visiblePages[i].Name, visiblePages[i] == _page ? MenuStyle.ChosenButton : MenuStyle.Button))
                {
                    _page = visiblePages[i];
                    GUIUtility.keyboardControl = 0;
                }
            }

            _page = _page.IsVisible ? _page : _pages[0];
        }

        private void DrawPage(Rect area)
        {
            if (_page.NeedsCheats && !_plugin.Cheats.IsOn)
            {
                GUI.Label(area, "Turn on cheats in the first tab to use this.", MenuStyle.Label);
                return;
            }

            _page.Draw(area);
        }
    }
}
