using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiQualityOfLife.Common;
using RyfylkiQualityOfLife.Slots;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>The gear of an armour stand on the left, that of the player on the right, and the inventory below.</summary>
    internal static class StandWindow
    {
        private const float Margin = 14f;
        private const float TitleHeight = 28f;
        private const float RowGap = 8f;
        private const float WidthInCells = 4.4f;
        private const int ArmourRows = 4;
        private const float BoardGap = 10f;
        private const float FootHeight = 66f;
        private const float ButtonHeight = 36f;
        private const float MostDistance = 5f;
        private const float SecondsBetweenRefreshes = 0.25f;
        private const float MenuButtonWidth = 130f;
        private const int PoseColumns = 2;
        private const float MostOfScreen = 0.97f;

        private static readonly List<GearCell> s_cells = new List<GearCell>();
        private static readonly PopupMenu s_menu = new PopupMenu();
        private static ArmorStand s_stand;
        private static RectTransform s_window;
        private static RectTransform s_standPicture;
        private static RectTransform s_playerPicture;
        private static Portrait s_standCamera;
        private static Portrait s_playerCamera;
        private static Button s_poseButton;
        private static Button s_carryButton;
        private static float s_cellSpace;
        private static float s_nextRefresh;
        private static int s_openedFrame;
        private static int s_closedFrame = -10;

        /// <summary>Also just after closing, or the key that closes it would do something else too.</summary>
        public static bool IsBlockingInput => s_window != null || Time.frameCount <= s_closedFrame + 1;

        private static float BoardWidth => (Margin * 2f) + (WidthInCells * s_cellSpace);

        private static float HandRowTop => Margin + TitleHeight + (ArmourRows * s_cellSpace) + RowGap;

        private static float WindowWidth => Mathf.Max((BoardWidth * 2f) + BoardGap, (Margin * 2f) + (Player.m_localPlayer.GetInventory().GetWidth() * s_cellSpace));

        /// <summary>Beside the hands.</summary>
        private static Rect UpperButtonArea
        {
            get
            {
                float left = Margin + (2f * s_cellSpace) + RowGap;
                return new Rect(left, HandRowTop, BoardWidth - Margin - left, (s_cellSpace - RowGap) * 0.5f);
            }
        }

        /// <summary>The free place below the trinket.</summary>
        private static Rect RemoveAllArea
        {
            get
            {
                float height = (s_cellSpace - RowGap) * 0.5f;
                float top = Margin + TitleHeight + (3f * s_cellSpace) + ((s_cellSpace - RowGap - height) * 0.5f);
                return new Rect(BoardWidth - Margin - s_cellSpace, top, s_cellSpace, height);
            }
        }

        private static float InventoryHeight => (Margin * 2f) + TitleHeight + (ExtraSlots.NormalRowsOf(Player.m_localPlayer.GetInventory()) * s_cellSpace);

        private static float BoardHeight => HandRowTop + s_cellSpace + Margin;

        public static void Open(ArmorStand stand)
        {
            Close();
            s_stand = stand;
            s_openedFrame = Time.frameCount;
            s_cellSpace = InventoryGui.instance.m_playerGrid.m_elementSpace;
            MakeWindow();
            Refresh();
        }

        public static void Update(Player player)
        {
            if (s_window == null)
            {
                return;
            }

            if (player == null || s_stand == null || player.IsDead() || player.IsTeleporting() || IsTooFarAway(player) || !QualityOfLifePlugin.Options.StandWindow.Value)
            {
                Close();
                return;
            }

            if (Time.frameCount > s_openedFrame && IsCloseKeyPressed())
            {
                CloseWithKey();
                return;
            }

            ShowPictures(player);
            if (Time.unscaledTime >= s_nextRefresh)
            {
                Refresh();
            }
        }

        private static bool IsTooFarAway(Player player) => Vector3.Distance(player.transform.position, s_stand.transform.position) > MostDistance;

        private static bool IsCloseKeyPressed()
        {
            return ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("Use") || ZInput.GetButtonDown("Inventory") || ZInput.GetButtonDown("JoyButtonB");
        }

        /// <summary>The first press closes an open list, the next one the window.</summary>
        private static void CloseWithKey()
        {
            if (s_menu.IsOpen)
            {
                s_menu.Close();
            }
            else
            {
                Close();
            }
        }

        private static void Close()
        {
            // Also without a window: it disappears by itself when the player leaves the world.
            s_cells.Clear();
            if (s_window == null)
            {
                return;
            }

            UITooltip.HideTooltip();
            s_menu.Close();
            UnityEngine.Object.Destroy(s_window.gameObject);
            s_window = null;
            s_stand = null;
            s_closedFrame = Time.frameCount;
        }

        private static void MakeWindow()
        {
            Canvas game = InventoryGui.instance.GetComponentInParent<Canvas>().rootCanvas;
            s_window = new GameObject("RyfylkiStandWindow", typeof(RectTransform)).GetComponent<RectTransform>();
            s_window.SetParent(game.transform, false);
            Canvas canvas = s_window.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = game.sortingOrder + 1;
            canvas.additionalShaderChannels = game.additionalShaderChannels;
            s_window.gameObject.AddComponent<GraphicRaycaster>();
            s_window.anchorMin = new Vector2(0.5f, 0.5f);
            s_window.anchorMax = new Vector2(0.5f, 0.5f);
            s_window.pivot = new Vector2(0.5f, 0.5f);
            s_window.anchoredPosition = Vector2.zero;
            s_window.sizeDelta = new Vector2(WindowWidth, BoardHeight + InventoryHeight + FootHeight + (BoardGap * 2f));

            // An inventory with many rows would be higher than the screen.
            s_window.localScale = Vector3.one * Mathf.Min(1f, ((RectTransform)game.transform).rect.height * MostOfScreen / s_window.sizeDelta.y);
            float side = (WindowWidth - (BoardWidth * 2f) - BoardGap) * 0.5f;

            RectTransform standBoard = MakeGearBoard("Armour stand", side, ReadStand, TakeFromStand, OpenStandMenu, out s_standPicture);
            RectTransform playerBoard = MakeGearBoard("Your gear", side + BoardWidth + BoardGap, place => place.WornBy(Player.m_localPlayer), (_, place) => Swap(place), OpenPlayerMenu, out s_playerPicture);
            MakePoseButtons(standBoard);
            MakeButton(standBoard, "Remove All", RemoveAllArea, () => Do(player => StandTransfer.RemoveAll(s_stand, player)));
            MakeButton(playerBoard, "Swap All", UpperButtonArea, () => Do(player => StandTransfer.SwapAll(s_stand, player)));
            MakeInventory();
            MakeFoot();
        }

        /// <summary>The places for worn armour, potions and arrows are not shown.</summary>
        private static void MakeInventory()
        {
            Inventory inventory = Player.m_localPlayer.GetInventory();
            RectTransform board = GamePanels.MakeArea(s_window, "RyfylkiInventory", new Rect(0f, BoardHeight + BoardGap, WindowWidth, InventoryHeight));
            GamePanels.AddBoard(board, InventoryGui.instance.m_player);
            GamePanels.AddTitle(board, "Inventory", new Rect(0f, Margin * 0.5f, WindowWidth, TitleHeight));
            float left = (WindowWidth - (inventory.GetWidth() * s_cellSpace)) * 0.5f;
            int count = inventory.GetWidth() * ExtraSlots.NormalRowsOf(inventory);
            for (int i = 0; i < count; i++)
            {
                int column = i % inventory.GetWidth();
                int row = i / inventory.GetWidth();
                Vector2 corner = new Vector2(left + (column * s_cellSpace), Margin + TitleHeight + (row * s_cellSpace));
                GearCell itemCell = new GearCell(board, corner, string.Empty, () => inventory.GetItemAt(column, row), item => item.m_equipped, item => StandPlace.For(item) != null);
                itemCell.SetClicks(cell => PutOnStand(cell.Item), OpenItemMenu);
                s_cells.Add(itemCell);
            }
        }

        private static ItemDrop.ItemData ReadStand(StandPlace place) => StandTransfer.ItemOn(s_stand, place);

        private static RectTransform MakeGearBoard(string title, float left, Func<StandPlace, ItemDrop.ItemData> readItem, Action<GearCell, StandPlace> onLeft, Action<GearCell, StandPlace> onRight, out RectTransform picture)
        {
            RectTransform board = GamePanels.MakeArea(s_window, "RyfylkiGearBoard", new Rect(left, 0f, BoardWidth, BoardHeight));
            GamePanels.AddBoard(board, InventoryGui.instance.m_player);
            GamePanels.AddTitle(board, title, new Rect(0f, Margin * 0.5f, BoardWidth, TitleHeight));
            picture = GamePanels.MakeArea(board, "RyfylkiPortrait", new Rect(Margin + s_cellSpace, Margin + TitleHeight, BoardWidth - (2f * (Margin + s_cellSpace)), (ArmourRows * s_cellSpace) - RowGap));
            foreach (StandPlace place in StandPlace.All.Where(IsShown))
            {
                GearCell gearCell = new GearCell(board, PlaceOf(place.Kind), place.Name, () => readItem(place), _ => true, _ => true);
                gearCell.SetClicks(cell => onLeft(cell, place), cell => onRight(cell, place));
                s_cells.Add(gearCell);
            }

            return board;
        }

        /// <summary>Without its own setting the strength belt is a normal utility item, but one on the stand must still be reachable.</summary>
        private static bool IsShown(StandPlace place) => place.Kind != PlaceKind.Belt || StrengthBelt.IsOn || ReadStand(place) != null;

        /// <summary>As in the gear window beside the inventory, with the hands below.</summary>
        private static Vector2 PlaceOf(PlaceKind kind)
        {
            float right = BoardWidth - Margin - s_cellSpace;
            float top = Margin + TitleHeight;
            switch (kind)
            {
                case PlaceKind.Head:
                    return new Vector2(Margin, top);
                case PlaceKind.Chest:
                    return new Vector2(Margin, top + s_cellSpace);
                case PlaceKind.Legs:
                    return new Vector2(Margin, top + (2f * s_cellSpace));
                case PlaceKind.Belt:
                    return new Vector2(Margin, top + (3f * s_cellSpace));
                case PlaceKind.Cape:
                    return new Vector2(right, top);
                case PlaceKind.Utility:
                    return new Vector2(right, top + s_cellSpace);
                case PlaceKind.Trinket:
                    return new Vector2(right, top + (2f * s_cellSpace));
                case PlaceKind.MainHand:
                    return new Vector2(Margin, HandRowTop);
                default:
                    return new Vector2(Margin + s_cellSpace, HandRowTop);
            }
        }

        private static void MakePoseButtons(RectTransform board)
        {
            Rect upper = UpperButtonArea;
            s_poseButton = MakeButton(board, "Pose", upper, OpenPoseMenu);
            s_carryButton = MakeButton(board, "Weapons", new Rect(upper.x, upper.yMax + 4f, upper.width, upper.height), SwitchCarrying);
        }

        private static void MakeFoot()
        {
            RectTransform foot = GamePanels.MakeArea(s_window, "RyfylkiFoot", new Rect(0f, BoardHeight + InventoryHeight + (BoardGap * 2f), WindowWidth, FootHeight));
            GamePanels.AddBoard(foot, InventoryGui.instance.m_player);
            float width = 170f;
            float top = (FootHeight - ButtonHeight) * 0.5f;
            float middle = foot.sizeDelta.x * 0.5f;
            MakeButton(foot, "Close", new Rect(middle - (width * 0.5f), top, width, ButtonHeight), Close);
        }

        private static Button MakeButton(RectTransform parent, string text, Rect place, UnityEngine.Events.UnityAction onClick)
        {
            Button button = GamePanels.CopyButton(InventoryGui.instance.m_takeAllButton, parent, text, onClick);
            button.gameObject.SetActive(true);
            GamePanels.Place((RectTransform)button.transform, place);
            return button;
        }

        private static void Swap(StandPlace place) => Do(player => StandTransfer.Swap(s_stand, player, place));

        private static void TakeFromStand(GearCell cell, StandPlace place)
        {
            if (cell.Item != null)
            {
                Do(player => StandTransfer.RemoveFromStand(s_stand, player, place));
            }
        }

        private static void PutOnStand(ItemDrop.ItemData item)
        {
            if (item != null && StandPlace.For(item) != null)
            {
                Do(player => StandTransfer.PutOnStand(s_stand, player, item));
            }
        }

        private static void OpenStandMenu(GearCell cell, StandPlace place)
        {
            OpenGearMenu(cell, place, player => StandTransfer.RemoveFromStand(s_stand, player, place));
        }

        private static void OpenPlayerMenu(GearCell cell, StandPlace place)
        {
            OpenGearMenu(cell, place, player => StandTransfer.RemoveFromPlayer(player, place));
        }

        private static void OpenItemMenu(GearCell cell)
        {
            ItemDrop.ItemData item = cell.Item;
            if (item != null && StandPlace.For(item) != null)
            {
                OpenMenuAt(cell, new List<KeyValuePair<string, Action>>
                {
                    new KeyValuePair<string, Action>("Put on stand", () => PutOnStand(item))
                });
            }
        }

        private static void OpenGearMenu(GearCell cell, StandPlace place, Action<Player> remove)
        {
            List<KeyValuePair<string, Action>> lines = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>("Swap", () => Swap(place))
            };
            if (cell.Item != null)
            {
                lines.Add(new KeyValuePair<string, Action>("Remove", () => Do(remove)));
            }

            OpenMenuAt(cell, lines);
        }

        private static void OpenMenuAt(GearCell cell, IReadOnlyList<KeyValuePair<string, Action>> lines)
        {
            UITooltip.HideTooltip();
            s_menu.Open(s_window, CornerOf(cell.Area) + new Vector2(s_cellSpace * 0.6f, s_cellSpace * 0.4f), lines, 1, MenuButtonWidth);
        }

        private static void OpenPoseMenu()
        {
            List<KeyValuePair<string, Action>> lines = StandPose.All.Where(pose => !pose.NeedsBody || StandLook.Of(s_stand).HasBody).Select(pose => new KeyValuePair<string, Action>(pose.Name, () => Do(_ => StandLook.Of(s_stand).ChoosePose(pose.Number)))).ToList();
            s_menu.Open(s_window, CornerOf((RectTransform)s_poseButton.transform), lines, PoseColumns, MenuButtonWidth);
        }

        private static void SwitchCarrying()
        {
            StandLook look = StandLook.Of(s_stand);
            Do(_ => look.ChooseOnBack(!look.IsOnBack));
        }

        /// <summary>From the top left corner of the window, downwards.</summary>
        private static Vector2 CornerOf(RectTransform area)
        {
            Vector3 corner = s_window.InverseTransformPoint(area.TransformPoint(new Vector3(area.rect.xMin, area.rect.yMax, 0f)));
            return new Vector2(corner.x - s_window.rect.xMin, s_window.rect.yMax - corner.y);
        }

        /// <summary>The stand may be destroyed or closed off by a ward while the window is open.</summary>
        private static void Do(Action<Player> action)
        {
            Player player = Player.m_localPlayer;
            if (player == null || s_stand == null || !GameAccess.ViewOfStand(s_stand).IsValid() || !PrivateArea.CheckAccess(s_stand.transform.position))
            {
                return;
            }

            GameAccess.ViewOfStand(s_stand).ClaimOwnership();
            action(player);
            Refresh();
        }

        private static void Refresh()
        {
            s_nextRefresh = Time.unscaledTime + SecondsBetweenRefreshes;
            s_cells.ForEach(cell => cell.Refresh());
            StandLook look = StandLook.Of(s_stand);
            SetText(s_poseButton, "Pose: " + StandPose.NameOf(look.Pose));
            s_carryButton.interactable = look.CanChooseCarrying;
            SetText(s_carryButton, look.IsOnBack ? "Weapons: on the back" : "Weapons: in the hands");
        }

        private static void SetText(Button button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;

        private static void ShowPictures(Player player)
        {
            s_standCamera = s_standCamera != null ? s_standCamera : Portrait.Make();
            s_playerCamera = s_playerCamera != null ? s_playerCamera : Portrait.Make();
            s_standCamera.ShowIn(s_standPicture, s_stand.transform, s_stand.gameObject);
            s_playerCamera.ShowIn(s_playerPicture, player.transform, player.GetVisual());
        }
    }
}
