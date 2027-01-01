using System;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The window of the commander table: the town with its settlers and its research, and two pages for one settler.</summary>
    internal static class CityWindow
    {
        private const float Width = 1180f;
        private const float Height = 944f;
        private const float SideMargin = 34f;
        private const float TopMargin = 20f;
        private const float LargestDistance = 8f;

        /// <summary>Choosing something in the world can lead the player away from the table.</summary>
        private const float ReopenDistance = 15f;
        private const float TooltipWidth = 380f;

        private static readonly CityPage s_cityPage = new CityPage();
        private static readonly ResearchPage s_researchPage = new ResearchPage();
        private static readonly SettlerPage s_settlerPage = new SettlerPage();
        private static readonly ShopPage s_shopPage = new ShopPage();
        private static readonly EquipmentPage s_equipmentPage = new EquipmentPage();

        private static bool s_isOpen;
        private static ITown s_town;
        private static long s_tableId;

        /// <summary>Where the player has to stay near: the table or a settler. Null for the book.</summary>
        private static Transform s_anchor;
        private static bool s_isFromBook;
        private static long s_settlerId;
        private static bool s_isShowingGear;
        private static bool s_wasShowingGear = true;
        private static bool s_isShowingResearch;
        private static bool s_isShowingShop;
        private static bool s_isAskingToMove;
        private static int s_closedFrame = -1;
        private static Vector2 s_scroll;
        private static Action s_waiting;
        private static string s_tooltip;

        public static bool IsOpen => s_isOpen;

        /// <summary>One frame longer than the window, so keys that close it do nothing else.</summary>
        public static bool IsBlockingInput => IsOpen || (s_closedFrame >= 0 && Time.frameCount <= s_closedFrame + 1);

        /// <summary>Comes back to what was shown last.</summary>
        public static void Open(CommanderTable table) => Open(table, table.transform, false);

        public static void OpenFromBook(CommanderTable table) => Open(table, null, true);

        /// <summary>For a player who stands beside the settler, with a thrall also far from the town.</summary>
        public static void OpenGear(ITown town, long settlerId)
        {
            Open(town, SettlerBody.Of(settlerId).transform, false);
            ShowSettler(settlerId, s_wasShowingGear || !(town is CommanderTable));
        }

        /// <summary>Beside the merchant, who is not always near the table.</summary>
        public static void OpenShop(CommanderTable table, Transform merchant)
        {
            Open(table, merchant, false);
            ShowSettler(0L, false);
            s_isShowingShop = true;
        }

        /// <summary>After something was chosen in the world.</summary>
        public static void Reopen()
        {
            bool isNear = s_isFromBook || (s_anchor != null && Vector3.Distance(Player.m_localPlayer.transform.position, s_anchor.position) < ReopenDistance);
            if (isNear && s_town != null && s_town.IsReady)
            {
                s_isOpen = true;
            }
        }

        public static void Close()
        {
            if (s_isOpen)
            {
                s_isOpen = false;
                s_closedFrame = Time.frameCount;
                s_waiting = null;
                s_equipmentPage.Forget();
                DropDown.Close();
                GUIUtility.keyboardControl = 0;
            }
        }

        /// <summary>A settler stands still while the player looks at their gear.</summary>
        public static bool IsLookingAt(SettlerBody body)
        {
            const float talkDistance = 5f;
            return s_isOpen
                && (s_isShowingGear || s_anchor == body.transform)
                && s_settlerId == body.SettlerId
                && Vector3.Distance(body.transform.position, Player.m_localPlayer.transform.position) < talkDistance;
        }

        public static void ShowSettler(long settlerId, bool isGear)
        {
            s_settlerId = settlerId;
            s_isAskingToMove = false;
            s_isShowingGear = isGear;
            s_scroll = Vector2.zero;
            s_equipmentPage.Forget();
            DropDown.Close();
            GUIUtility.keyboardControl = 0;
        }

        /// <summary>The next settler that is asked shows the same tab.</summary>
        private static void ShowTab(long settlerId, bool isGear)
        {
            s_wasShowingGear = isGear;
            ShowSettler(settlerId, isGear);
        }

        public static void ShowTown() => ShowTown(false);

        private static void ShowTown(bool isResearch)
        {
            s_isShowingResearch = isResearch;
            ShowSettler(0L, false);
        }

        /// <summary>For buttons that change what the window shows. Unity does not allow that while the window is being drawn.</summary>
        public static void AfterDrawing(Action action) => s_waiting += action;

        /// <summary>Only for this frame.</summary>
        public static void ShowTooltip(string text) => s_tooltip = DropDown.IsMouseOverList ? s_tooltip : Localization.instance.Localize(text);

        public static void Update(Player player)
        {
            if (!s_isOpen)
            {
                return;
            }

            Action waiting = s_waiting;
            s_waiting = null;
            waiting?.Invoke();
            bool isGone = s_town == null || !s_town.IsReady || (!s_isFromBook && IsAway(player));
            bool isEscape = !EscapeKey.IsUsed && ZInput.GetKeyDown(KeyCode.Escape, false);
            if (s_isOpen && isGone)
            {
                Close();
            }
            else if (s_isOpen && isEscape)
            {
                PressEscape();
            }
        }

        public static void Draw(Player player)
        {
            if (!s_isOpen || s_town == null || !s_town.IsReady)
            {
                return;
            }

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                // A text field that is being written in can keep the key from the game.
                Event.current.Use();
                AfterEscape();
                return;
            }

            WindowStyles.Prepare();
            GUISkin normalSkin = GUI.skin;
            GUI.skin = WindowStyles.Skin;
            Matrix4x4 normalMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(GuiTools.Scale, GuiTools.Scale, 1f));
            DropDown.ReadMouse();
            Rect place = new Rect((GuiTools.Width - Width) * 0.5f, (GuiTools.DesignHeight - Height) * 0.5f, Width, Height);
            GUI.Box(place, GUIContent.none, WindowStyles.Board);
            GUILayout.BeginArea(new Rect(place.x + SideMargin, place.y + TopMargin, place.width - SideMargin * 2f, place.height - TopMargin * 2f));
            SettlerRecord settler = s_town.Record.Find(s_settlerId);
            CommanderTable table = LoadedTable;
            DrawHead(settler);
            s_scroll = GUILayout.BeginScrollView(s_scroll);
            if (table == null)
            {
                DrawFarSettler(player, settler);
            }
            else if (s_isShowingShop)
            {
                s_shopPage.Draw(player, table);
            }
            else if (table.Record.IsLeaving)
            {
                MovePage.DrawProgress(table);
            }
            else if (settler == null && s_isAskingToMove)
            {
                MovePage.DrawQuestion(player, table);
            }
            else if (settler == null && s_isShowingResearch)
            {
                s_researchPage.Draw(player, table);
            }
            else if (settler == null)
            {
                s_cityPage.Draw(player, table);
            }
            else if (s_isShowingGear)
            {
                s_equipmentPage.Draw(player, table, settler);
            }
            else
            {
                s_settlerPage.Draw(table, settler);
            }

            GUILayout.EndScrollView();
            DrawFoot(player, settler);
            GUILayout.EndArea();
            DropDown.DrawList();
            DrawTooltip();
            GUI.matrix = normalMatrix;
            GUI.skin = normalSkin;
        }

        /// <summary>Null when the town is too far away, and only a thrall can be shown.</summary>
        private static CommanderTable LoadedTable => s_town as CommanderTable;

        private static void DrawFarSettler(Player player, SettlerRecord settler)
        {
            if (settler == null)
            {
                AfterDrawing(Close);
            }
            else if (!s_isShowingGear)
            {
                Controls.DrawPanel("Work", () => ThrallPanel.Draw(s_town, s_tableId, settler));
            }
            else if (ZNet.instance.IsServer())
            {
                s_equipmentPage.Draw(player, s_town, settler);
            }
            else
            {
                // What this computer knows about a town far away can be old, and items could be lost.
                Controls.DrawPanel("Equipment", () => Controls.DrawWideText("On a server, the equipment can only be changed near the town", WindowStyles.Orange));
            }
        }

        private static void Open(ITown town, Transform anchor, bool isFromBook)
        {
            Selections.Stop();
            Reveals.Stop();
            WindowArt.Load();
            (town as CommanderTable)?.Objects.Refresh(town.Record.Area);
            s_town = town;
            s_tableId = town is CommanderTable table ? ObjectId.GetOrMake(table) : anchor.GetComponent<SettlerBody>().TableId;
            s_anchor = anchor;
            s_isFromBook = isFromBook;
            s_isShowingShop = false;
            s_isAskingToMove = false;
            s_isOpen = true;
        }

        /// <summary>The same key press can come twice: from the game and from the window. The second one is ignored.</summary>
        private static void AfterEscape()
        {
            if (!EscapeKey.IsUsed)
            {
                PressEscape();
            }
        }

        /// <summary>First closes an open list, and then the window.</summary>
        private static void PressEscape()
        {
            EscapeKey.Use();
            if (DropDown.IsOpen)
            {
                DropDown.Close();
            }
            else
            {
                Close();
            }
        }

        private static bool IsAway(Player player) => s_anchor == null || Vector3.Distance(player.transform.position, s_anchor.position) > LargestDistance;

        private static void DrawHead(SettlerRecord settler)
        {
            const float titleHeight = 48f;
            Controls.DrawShadowed(GUILayoutUtility.GetRect(10f, titleHeight, GUILayout.ExpandWidth(true)), s_isShowingShop ? MerchantStand.Title : settler == null ? s_town.Record.Title : settler.Name, WindowStyles.Title);
            Texture2D braid = WindowArt.Braid.Picture;
            Rect line = GUILayoutUtility.GetRect(10f, 18f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(line, braid, ScaleMode.ScaleToFit);
            GUILayout.Space(8f);
            if (!s_isShowingShop)
            {
                DrawTabs(settler);
            }
        }

        private static void DrawTabs(SettlerRecord settler)
        {
            const float tabWidth = 200f;
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (settler == null)
            {
                Controls.DrawTab("General", tabWidth, !s_isShowingResearch, () => ShowTown(false));
                Controls.DrawTab("Research", tabWidth, s_isShowingResearch, () => ShowTown(true));
            }
            else
            {
                Controls.DrawTab("Work and home", tabWidth, !s_isShowingGear, () => ShowTab(settler.Id, false));
                Controls.DrawTab("Equipment", tabWidth, s_isShowingGear, () => ShowTab(settler.Id, true));
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
        }

        /// <summary>The buttons that stay in place while the page scrolls.</summary>
        private static void DrawFoot(Player player, SettlerRecord settler)
        {
            const float buttonWidth = 160f;
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            CommanderTable table = LoadedTable;
            if (table == null)
            {
                Controls.DrawText(string.Empty, buttonWidth, Color.white);
            }
            else if (s_isShowingShop)
            {
                s_shopPage.DrawSendAway(table);
            }
            else if (settler != null)
            {
                Controls.DrawButton("Town overview", buttonWidth, () => ShowSettler(0L, false));
            }
            else if (!s_isFromBook)
            {
                Controls.DrawButton($"Get a {CommanderBook.Title}", 230f, () => CityActions.GiveBook(player, table), "A book that opens this window anywhere near the town");
            }

            GUILayout.FlexibleSpace();
            if (table != null && settler != null && !s_isShowingGear)
            {
                s_settlerPage.DrawDismiss(table, settler);
                GUILayout.FlexibleSpace();
            }

            if (table != null && settler == null && !s_isShowingShop && !s_isShowingResearch && !s_isAskingToMove && !table.Record.IsLeaving)
            {
                Controls.DrawDangerButton("Move Town", buttonWidth, () => s_isAskingToMove = true);
                GUILayout.FlexibleSpace();
            }

            Controls.DrawButton("Close", buttonWidth, Close);
            GUILayout.EndHorizontal();
        }

        private static void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint || s_tooltip == null)
            {
                return;
            }

            GUIContent content = new GUIContent(s_tooltip);
            s_tooltip = null;
            float width = Mathf.Min(TooltipWidth, WindowStyles.Tooltip.CalcSize(content).x + 4f);
            float height = WindowStyles.Tooltip.CalcHeight(content, width);
            Vector2 mouse = Event.current.mousePosition;
            const float besideMouse = 18f;
            float left = mouse.x + besideMouse + width > GuiTools.Width ? mouse.x - besideMouse - width : mouse.x + besideMouse;
            float top = Mathf.Clamp(mouse.y + besideMouse, 0f, Mathf.Max(0f, GuiTools.DesignHeight - height));
            GUI.Label(new Rect(left, top, width, height), content, WindowStyles.Tooltip);
        }
    }
}
