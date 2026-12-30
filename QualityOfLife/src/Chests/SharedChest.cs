using System;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>
    /// Several players in one chest. Everybody sees the content, but only the owner of the chest in the network may change it.
    /// The others ask for the turn when they click, and the click is done when they have it. The game sends ownership and content
    /// together, so whoever gets the turn also has the newest content, and items are neither lost nor doubled.
    /// </summary>
    internal static class SharedChest
    {
        private const string AskToLook = "RyfylkiAskToLook";
        private const string AnswerLook = "RyfylkiAnswerLook";
        private const string AskTurn = "RyfylkiAskTurn";
        private const string InUseMessage = "$msg_inuse";
        private const float SecondsForAnswer = 1.5f;
        private const float SecondsForTurn = 4f;
        private const float SecondsBetweenQuestions = 0.4f;

        /// <summary>The open chest, once this player has seen its content.</summary>
        private static Container s_opened;
        private static Container s_askedChest;
        private static float s_answerDeadline;
        private static Action s_waitingClick;
        private static float s_turnDeadline;
        private static Container s_turnChest;
        private static float s_nextQuestion;

        private static bool IsOn => QualityOfLifePlugin.Options.SharedChests.Value;

        private static Container OpenChest => GameAccess.OpenChest(InventoryGui.instance);

        /// <summary>
        /// True when the chest cannot be changed yet. The click is then done later, or dropped when the turn does not come.
        /// Only one click waits, so a player with a slow connection does not start a whole row of moves.
        /// </summary>
        public static bool MustWait(Action click)
        {
            Container chest = OpenChest;
            if (!IsOn || chest == null || HasTurn(chest))
            {
                return false;
            }

            if (s_waitingClick == null)
            {
                s_waitingClick = click;
                s_turnDeadline = Time.time + SecondsForTurn;
                s_nextQuestion = 0f;
            }

            return true;
        }

        public static bool IsContentOfOpenChest(Inventory inventory)
        {
            Container chest = OpenChest;
            return chest != null && inventory != null && chest.GetInventory() == inventory;
        }

        /// <summary>The same item after the content was read again, which makes new objects of all items. Null when it is gone.</summary>
        public static ItemDrop.ItemData FindAgain(Inventory inventory, ItemDrop.ItemData item)
        {
            if (item == null || inventory.ContainsItem(item))
            {
                return item;
            }

            ItemDrop.ItemData found = inventory.GetItemAt(item.m_gridPos.x, item.m_gridPos.y);
            return IsSameKind(found, item) ? found : null;
        }

        public static bool IsSameKind(ItemDrop.ItemData first, ItemDrop.ItemData second)
        {
            if (first == null || second == null)
            {
                return first == second;
            }

            return first.m_shared.m_name == second.m_shared.m_name && first.m_quality == second.m_quality;
        }

        /// <summary>The owner may be a player without this mod, who never answers.</summary>
        public static void Update()
        {
            if (s_askedChest != null && Time.time > s_answerDeadline)
            {
                s_askedChest = null;
                ShowInUse();
            }

            ReturnUnusedTurn();
        }

        /// <summary>A turn that comes after the window was closed would leave the chest marked as open.</summary>
        private static void ReturnUnusedTurn()
        {
            if (s_turnChest == null || s_turnChest == OpenChest)
            {
                return;
            }

            if (s_turnChest.IsOwner())
            {
                GameAccess.ShowChestUse(s_turnChest);
                s_turnChest = null;
            }
            else if (Time.time > s_turnDeadline)
            {
                s_turnChest = null;
            }
        }

        private static bool HasTurn(Container chest) => chest.IsOwner() && GameAccess.IsChestInUse(chest);

        private static void ShowInUse() => Player.m_localPlayer?.Message(MessageHud.MessageType.Center, InUseMessage);

        /// <summary>A cart that is pulled must stay with the player who pulls it, and a gravestone is emptied by one player.</summary>
        private static bool CanBeShared(Container chest)
        {
            return IsOn && (chest.m_wagon == null || !chest.m_wagon.IsAttached()) && chest.GetComponent<TombStone>() == null;
        }

        private static void OnAskedToLook(Container chest, long sender, long playerId)
        {
            if (chest.IsOwner())
            {
                GameAccess.ViewOf(chest).InvokeRPC(sender, AnswerLook, CanBeShared(chest) && GameAccess.HasChestAccess(chest, playerId));
            }
        }

        private static void OnAnswered(Container chest, bool isAllowed)
        {
            if (chest != s_askedChest || Player.m_localPlayer == null)
            {
                return;
            }

            s_askedChest = null;
            if (!isAllowed)
            {
                ShowInUse();
                return;
            }

            InventoryGui.instance.Show(chest);
            if (OpenChest == chest)
            {
                s_opened = chest;
                InventoryGui.instance.ContainerGrid.ResetView();
            }
        }

        private static void OnAskedForTurn(Container chest, long sender, long playerId)
        {
            if (!chest.IsOwner() || !CanBeShared(chest) || !GameAccess.HasChestAccess(chest, playerId))
            {
                return;
            }

            if (chest == OpenChest)
            {
                // A click of this player that just got its turn goes first, or two players could pass the turn on forever.
                TakeTurn(InventoryGui.instance, chest);
                s_opened = chest;
            }

            ZDO data = GameAccess.ViewOf(chest).GetZDO();
            GameAccess.IsChestInUse(chest) = false;
            ZDOMan.instance.ForceSendZDO(sender, data.m_uid);
            data.SetOwner(sender);
        }

        private static void TakeTurn(InventoryGui window, Container chest)
        {
            if (!GameAccess.IsChestInUse(chest))
            {
                ReadContent(window, chest);
                if (chest == s_opened)
                {
                    // Without the game's own way, which plays the sound of an opened chest every time.
                    GameAccess.IsChestInUse(chest) = true;
                    GameAccess.ShowChestUse(chest);
                }
            }

            if (chest == s_opened)
            {
                Action click = s_waitingClick;
                s_waitingClick = null;
                click?.Invoke();
            }
        }

        /// <summary>Reads what others changed, and keeps hold of the item that is dragged or being split.</summary>
        public static void ReadContent(InventoryGui window, Container chest)
        {
            if (!GameAccess.LoadChest(chest))
            {
                return;
            }

            Inventory content = chest.GetInventory();
            if (GameAccess.DraggedFrom(window) == content)
            {
                ItemDrop.ItemData dragged = FindAgain(content, GameAccess.DraggedItem(window));
                if (dragged == null)
                {
                    GameAccess.StopDragging(window);
                }
                else
                {
                    GameAccess.DraggedItem(window) = dragged;
                    GameAccess.DraggedAmount(window) = Mathf.Min(GameAccess.DraggedAmount(window), dragged.m_stack);
                }
            }

            if (GameAccess.SplitFrom(window) == content && GameAccess.SplitItem(window) != null)
            {
                KeepSplitItem(window, content);
            }
        }

        private static void KeepSplitItem(InventoryGui window, Inventory content)
        {
            ItemDrop.ItemData split = FindAgain(content, GameAccess.SplitItem(window));
            if (split == null || split.m_stack != GameAccess.SplitItem(window).m_stack)
            {
                // The numbers in the dialog no longer fit.
                GameAccess.HideSplitDialog(window);
                split = null;
            }

            GameAccess.SplitItem(window) = split;
        }

        private static void AskForTurn(Container chest)
        {
            if (s_waitingClick == null)
            {
                return;
            }

            if (Time.time > s_turnDeadline)
            {
                s_waitingClick = null;
                ShowInUse();
            }
            else if (Time.time >= s_nextQuestion)
            {
                // Asked again, because the turn may have gone to a third player while the question was on its way.
                s_nextQuestion = Time.time + SecondsBetweenQuestions;
                s_turnChest = chest;
                GameAccess.ViewOf(chest).InvokeRPC(AskTurn, Player.m_localPlayer.GetPlayerID());
            }
        }

        private static void ShowContent(InventoryGui window, Container chest, Player player)
        {
            GameAccess.IsWaitingForStack(window) = false;
            window.m_container.gameObject.SetActive(true);
            window.ContainerGrid.UpdateInventory(chest.GetInventory(), null, GameAccess.DraggedItem(window));
            window.m_containerName.text = Localization.instance.Localize(chest.GetInventory().GetName());
            if (Vector3.Distance(chest.transform.position, player.transform.position) > window.m_autoCloseDistance)
            {
                GameAccess.CloseChest(window);
            }
        }

        [HarmonyPatch(typeof(Container), "Awake")]
        internal static class RegisterPatch
        {
            private static void Postfix(Container __instance)
            {
                ZNetView view = GameAccess.ViewOf(__instance);
                if (view == null || view.GetZDO() == null)
                {
                    return;
                }

                view.Register<long>(AskToLook, (sender, playerId) => OnAskedToLook(__instance, sender, playerId));
                view.Register<bool>(AnswerLook, (_, isAllowed) => OnAnswered(__instance, isAllowed));
                view.Register<long>(AskTurn, (sender, playerId) => OnAskedForTurn(__instance, sender, playerId));
            }
        }

        /// <summary>When the game says no because somebody else is in the chest, ask that player whether both can use it.</summary>
        [HarmonyPatch(typeof(Container), "RPC_OpenResponse")]
        internal static class RefusedPatch
        {
            private static bool Prefix(Container __instance, long uid, bool granted)
            {
                if (granted || Player.m_localPlayer == null || !CanBeShared(__instance))
                {
                    return true;
                }

                s_askedChest = __instance;
                s_answerDeadline = Time.time + SecondsForAnswer;
                GameAccess.ViewOf(__instance).InvokeRPC(uid, AskToLook, Player.m_localPlayer.GetPlayerID());
                return false;
            }
        }

        /// <summary>The game hides a chest that belongs to somebody else.</summary>
        [HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
        internal static class ShowPatch
        {
            private static bool Prefix(InventoryGui __instance, Player player)
            {
                Container chest = GameAccess.OpenChest(__instance);
                if (chest == null || chest != s_opened)
                {
                    s_opened = null;
                    s_waitingClick = null;
                }

                if (!IsOn || chest == null || !InventoryGui.IsVisible())
                {
                    return true;
                }

                if (chest.IsOwner())
                {
                    TakeTurn(__instance, chest);
                    s_opened = chest;
                    return true;
                }

                if (chest != s_opened)
                {
                    // Just opened in the normal way, and the content is still on its way.
                    return true;
                }

                GameAccess.IsChestInUse(chest) = false;
                ReadContent(__instance, chest);
                AskForTurn(chest);
                ShowContent(__instance, chest, player);
                return false;
            }
        }
    }
}
