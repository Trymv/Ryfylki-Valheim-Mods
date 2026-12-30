using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiBuildables.Common;
using RyfylkiBuildables.Geometry;
using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Building
{
    /// <summary>The choices while Alt is held with a scaffolding in hand. The wheel chooses, and a click does it.</summary>
    internal static class ScaffoldMenu
    {
        private const float SecondsBetweenSearches = 0.4f;
        private const float SecondsBetweenHighlights = 0.15f;
        private const float BoxWidth = 330f;
        private const float BoxHeight = 46f;
        private const float Gap = 6f;
        private const float Left = 40f;
        private const float Top = 400f;

        private static readonly string[] s_names = { "Build on top of the tower", "Remove connected scaffoldings", "Fill down to the ground" };
        private static Choice s_choice;
        private static AdjustablePiece s_current;
        private static List<TowerPart> s_connected = new List<TowerPart>();
        private static List<StackedPart> s_plan = new List<StackedPart>();
        private static string s_reasonForNoPlan = string.Empty;
        private static float s_nextSearch;
        private static float s_nextHighlight;

        private enum Choice
        {
            BuildOnTop,
            Remove,
            FillDown
        }

        public static bool IsOpen { get; private set; }

        private static bool IsOwnClick => IsOpen && s_choice != Choice.BuildOnTop;

        public static void Update(Player player)
        {
            bool wasOpen = IsOpen;
            AdjustablePiece held = HeldPiece.Find(player);
            IsOpen = held != null && held.IsScaffold && !BuildingTools.IsRotating && MenuKey.IsHeld && HeldPiece.CanUseKeys(player);
            if (!IsOpen)
            {
                Close(wasOpen);
                return;
            }

            int step = ScrollWheel.ReadStep();
            if (step != 0)
            {
                s_choice = (Choice)(((int)s_choice - step + s_names.Length) % s_names.Length);
            }

            if (step != 0 || !wasOpen || Time.time >= s_nextSearch)
            {
                Search(player);
            }

            HighlightTower();
        }

        /// <summary>After the game has moved the held piece in this frame.</summary>
        public static void LateUpdate(Player player)
        {
            AdjustablePiece held = IsOpen && s_choice == Choice.FillDown ? HeldPiece.Find(player) : null;
            if (held == null)
            {
                DownwardFill.HidePreview();
                return;
            }

            s_plan = DownwardFill.Plan(held);
            s_reasonForNoPlan = DownwardFill.ReasonForNoPlan(held.transform);
            DownwardFill.ShowPreview(held, s_plan);
        }

        public static void Stop()
        {
            Close(IsOpen);
            IsOpen = false;
        }

        public static void Draw()
        {
            if (!IsOpen)
            {
                return;
            }

            for (int i = 0; i < s_names.Length; i++)
            {
                bool isChosen = i == (int)s_choice;
                Rect area = new Rect(Left, Top + (i * (BoxHeight + Gap)), BoxWidth, BoxHeight);
                GuiTools.Fill(area, isChosen ? new Color(0.75f, 0.45f, 0.1f, 0.85f) : new Color(0f, 0f, 0f, 0.6f));
                GuiTools.DrawText(area, s_names[i], 19, Color.white);
            }

            float below = Top + (s_names.Length * (BoxHeight + Gap));
            GuiTools.DrawText(new Rect(Left, below, BoxWidth, 26f), Describe(), 17, GuiTools.Orange, TextAnchor.MiddleLeft);
            string key = BuildablesPlugin.Options.MenuKey.Value.ToString();
            GuiTools.DrawText(new Rect(Left, below + 26f, BoxWidth, 26f), $"{key} + scroll: choose     {key} + click: do it", 15, Color.white, TextAnchor.MiddleLeft);
        }

        private static void Close(bool wasOpen)
        {
            if (wasOpen)
            {
                DownwardFill.HidePreview();
                s_current = null;
                s_connected.Clear();
                s_plan.Clear();
            }
        }

        private static void Search(Player player)
        {
            s_nextSearch = Time.time + SecondsBetweenSearches;
            s_current = ScaffoldTower.FindCurrent<AdjustablePiece>(player);
            TowerPart start = s_choice == Choice.Remove ? ScaffoldTower.FindCurrent<TowerPart>(player) : null;
            s_connected = start == null ? new List<TowerPart>() : ScaffoldTower.FindConnected(start, BuildablesPlugin.Options.MostScaffolds.Value);
        }

        private static void HighlightTower()
        {
            if (Time.time < s_nextHighlight)
            {
                return;
            }

            s_nextHighlight = Time.time + SecondsBetweenHighlights;
            foreach (TowerPart part in s_connected.Where(part => part != null && part.IsBuilt))
            {
                part.GetComponent<WearNTear>().Highlight();
            }
        }

        private static string Describe()
        {
            switch (s_choice)
            {
                case Choice.BuildOnTop:
                    return s_current == null ? "Aim at a scaffolding or stand on one" : "Goes on top of the highest one";
                case Choice.Remove:
                    return s_connected.Count == 0 ? "Aim at a scaffolding or stand on one" : $"{TowerRemover.Count(s_connected)}. You get the materials back";
                default:
                    return s_plan.Count == 0 ? s_reasonForNoPlan : $"{s_plan.Count} scaffoldings, {DownwardFill.CostOf(s_plan)} wood";
            }
        }

        private static void DoChoice(Player player)
        {
            if (s_choice == Choice.Remove)
            {
                Search(player);
                TowerRemover.Remove(player, s_connected);
                s_connected.Clear();
                return;
            }

            AdjustablePiece held = HeldPiece.Find(player);
            if (held != null)
            {
                DownwardFill.Build(player, held, DownwardFill.Plan(held));
            }
        }

        /// <summary>The held piece goes to the top of the tower, and the game then builds it there as usual.</summary>
        private static void MoveToTop(Player player, GameObject held)
        {
            // Again for every frame, because a click changes the tower.
            AdjustablePiece current = s_current != null && s_current.IsBuilt ? s_current : null;
            Player.PlacementStatus status = Player.PlacementStatus.Invalid;
            if (current != null)
            {
                AdjustablePiece top = ScaffoldTower.FindTop(current);
                held.SetActive(true);
                held.transform.SetPositionAndRotation(top.Top, top.transform.rotation);
                status = FindStatus(player, top.Top);
            }

            GameAccess.PlacementStatus(player) = status;
            held.GetComponent<Piece>().SetInvalidPlacementHeightlight(status != Player.PlacementStatus.Valid);
        }

        private static Player.PlacementStatus FindStatus(Player player, Vector3 place)
        {
            if (Location.IsInsideNoBuildLocation(place))
            {
                return Player.PlacementStatus.NoBuildZone;
            }

            if (!PrivateArea.CheckAccess(place, 0f, false))
            {
                return Player.PlacementStatus.PrivateZone;
            }

            return GameAccess.IsHeldPieceInsidePlayer(player) ? Player.PlacementStatus.BlockedbyPlayer : Player.PlacementStatus.Valid;
        }

        [HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
        private static class MoveToTopPatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(Player __instance)
            {
                GameObject held = GameAccess.HeldPiece(__instance);
                if (IsOpen && s_choice == Choice.BuildOnTop && __instance == Player.m_localPlayer && held != null)
                {
                    MoveToTop(__instance, held);
                }
            }
        }

        /// <summary>Removing and filling down use the click themselves, so the game must not also build the held piece.</summary>
        [HarmonyPatch(typeof(Player), "UpdatePlacement")]
        private static class ClickPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Player __instance, bool takeInput)
            {
                if (!IsOwnClick || __instance != Player.m_localPlayer)
                {
                    return true;
                }

                if (takeInput && ZInput.GetButtonDown("Attack"))
                {
                    DoChoice(__instance);
                }

                return false;
            }
        }
    }
}
