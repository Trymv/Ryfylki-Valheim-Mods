using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildables.Climbing;
using RyfylkiBuildables.Geometry;
using RyfylkiBuildables.Pieces;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildables.Building
{
    /// <summary>Builds the scaffolding in hand and as many below it as are needed to reach the ground.</summary>
    internal static class DownwardFill
    {
        private const float DeepestGround = 200f;

        /// <summary>The rays start a bit up, or they would miss ground that is level with the bottom.</summary>
        private const float RayStart = 0.3f;

        private const float CornerInset = 0.1f;

        /// <summary>In degrees. The parts are stacked along the piece but the ground is measured straight down, so both must agree.</summary>
        private const float LargestTilt = 0.5f;

        private static readonly List<GameObject> s_preview = new List<GameObject>();
        private static float s_previewHeight;

        /// <summary>The scaffolding in hand first, and then downwards. Empty when it is not possible, see <see cref="ReasonForNoPlan"/>.</summary>
        public static List<StackedPart> Plan(AdjustablePiece held)
        {
            List<StackedPart> parts = new List<StackedPart>();
            if (held.gameObject.activeInHierarchy && IsUpright(held.transform) && TryMeasureGap(held.transform, out float gap))
            {
                parts.Add(new StackedPart(0f, held.Height));
                parts.AddRange(ScaffoldStack.FillDown(gap, held.Height, PieceHeights.Smallest));
            }

            return parts;
        }

        public static string ReasonForNoPlan(Transform held) => IsUpright(held) ? "No ground below" : "Only works with an upright scaffolding";

        public static int CostOf(List<StackedPart> parts) => parts.Sum(part => PieceHeights.CostOf(AdjustableKind.Scaffold, part.Height));

        /// <summary>Shows the parts below the one in hand. All are the same model, squeezed when they are lower.</summary>
        public static void ShowPreview(AdjustablePiece held, List<StackedPart> parts)
        {
            int count = Mathf.Min(Mathf.Max(0, parts.Count - 1), BuildablesPlugin.Options.MostScaffolds.Value);
            if (!Mathf.Approximately(s_previewHeight, held.Height))
            {
                HidePreview();
                s_previewHeight = held.Height;
            }

            while (s_preview.Count < count)
            {
                s_preview.Add(CreatePreviewPart(held));
            }

            for (int i = 0; i < s_preview.Count; i++)
            {
                s_preview[i].SetActive(i < count);
                if (i < count)
                {
                    StackedPart part = parts[i + 1];
                    s_preview[i].transform.SetPositionAndRotation(PlaceOf(held.transform, part), held.transform.rotation);
                    s_preview[i].transform.localScale = new Vector3(1f, part.Height / held.Height, 1f);
                }
            }
        }

        public static void HidePreview()
        {
            s_preview.Where(part => part != null).ToList().ForEach(Object.Destroy);
            s_preview.Clear();
        }

        public static void Build(Player player, AdjustablePiece held, List<StackedPart> parts)
        {
            Piece piece = GameAccess.HeldPieces(player).GetSelectedPiece();
            string problem = piece == null ? "$msg_invalidplacement" : FindProblem(player, piece, held.transform, parts);
            if (problem != null)
            {
                player.Message(MessageHud.MessageType.Center, problem);
                return;
            }

            if (!player.HaveStamina(GameAccess.BuildStamina(player)))
            {
                Hud.instance.StaminaBarEmptyFlash();
                return;
            }

            Vector3 origin = held.transform.position;
            Quaternion rotation = held.transform.rotation;
            bool isCheated = (player.GetInventory().ItemCheated(piece.m_resources) || player.NoCostCheat()) && !PlayerProfile.s_bypassCheatChecks;
            try
            {
                // From the ground up, so that each one stands on something.
                for (int i = parts.Count - 1; i >= 0; i--)
                {
                    PieceHeights.HeightOfJob = parts[i].Height;
                    player.PlacePiece(piece, origin + (rotation * (Vector3.up * parts[i].Bottom)), rotation, i == 0, isCheated);
                }
            }
            finally
            {
                PieceHeights.HeightOfJob = null;
            }

            Pay(player, piece, parts);
            player.Message(MessageHud.MessageType.Center, $"Built {parts.Count} scaffoldings");
        }

        private static string FindProblem(Player player, Piece piece, Transform held, List<StackedPart> parts)
        {
            int limit = BuildablesPlugin.Options.MostScaffolds.Value;
            if (parts.Count == 0)
            {
                return ReasonForNoPlan(held);
            }

            if (parts.Count > limit)
            {
                return $"{parts.Count} scaffoldings are needed, and the limit is {limit}";
            }

            if (GameAccess.IsHeldPieceInsidePlayer(player))
            {
                return "$msg_blocked";
            }

            if (parts.Any(part => Location.IsInsideNoBuildLocation(PlaceOf(held, part))))
            {
                return "$msg_nobuildzone";
            }

            if (parts.Any(part => !PrivateArea.CheckAccess(PlaceOf(held, part))))
            {
                return "$msg_privatezone";
            }

            return player.NoCostCheat() || HasMaterials(player, piece, CostOf(parts)) ? null : "$msg_missingrequirement";
        }

        /// <summary>Asks the game, because other mods add materials from chests to its answer.</summary>
        private static bool HasMaterials(Player player, Piece piece, int cost)
        {
            bool hasMaterials = false;
            WithCost(piece, cost, () => hasMaterials = player.HaveRequirements(piece, Player.RequirementMode.CanBuild));
            return hasMaterials;
        }

        private static void WithCost(Piece piece, int cost, Action action)
        {
            Piece.Requirement material = piece.m_resources[0];
            int normalAmount = material.m_amount;
            try
            {
                material.m_amount = cost;
                action();
            }
            finally
            {
                material.m_amount = normalAmount;
            }
        }

        private static void Pay(Player player, Piece piece, List<StackedPart> parts)
        {
            bool isFree = player.NoCostCheat() || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
            if (!isFree)
            {
                WithCost(piece, CostOf(parts), () => player.ConsumeResources(piece.m_resources, 0));
            }

            player.UseStamina(GameAccess.BuildStamina(player));
            ItemDrop.ItemData tool = GameAccess.ToolInHand(player);
            if (tool != null && tool.m_shared.m_useDurability)
            {
                float wear = GameAccess.PlaceDurability(player, tool) * Game.m_durabilityRate * parts.Count;
                tool.m_durability = Mathf.Max(0f, tool.m_durability - wear);
            }
        }

        private static bool IsUpright(Transform held) => Vector3.Angle(held.up, Vector3.up) <= LargestTilt;

        private static Vector3 PlaceOf(Transform held, StackedPart part) => held.position + (held.up * part.Bottom);

        /// <summary>Down to the deepest ground, so no leg hangs in the air, but never through something that is built.</summary>
        private static bool TryMeasureGap(Transform held, out float gap)
        {
            float deepestGround = -1f;
            float nearestPiece = float.MaxValue;
            int cornersWithGround = 0;
            Vector2[] corners = ScaffoldModel.Corners(ScaffoldModel.HalfWidth - CornerInset, ScaffoldModel.HalfLength - CornerInset);
            foreach (Vector2 corner in corners)
            {
                Vector3 start = held.TransformPoint(new Vector3(corner.x, RayStart, corner.y));
                if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, DeepestGround, ClimbSpace.SolidLayers, QueryTriggerInteraction.Ignore))
                {
                    float distance = Mathf.Max(0f, hit.distance - RayStart);
                    bool isPiece = hit.collider.GetComponentInParent<Piece>() != null;
                    nearestPiece = isPiece ? Mathf.Min(nearestPiece, distance) : nearestPiece;
                    deepestGround = isPiece ? deepestGround : Mathf.Max(deepestGround, distance);
                    cornersWithGround++;
                }
            }

            gap = nearestPiece < float.MaxValue ? nearestPiece : deepestGround;
            return cornersWithGround > 0;
        }

        private static GameObject CreatePreviewPart(AdjustablePiece held)
        {
            GameObject part = new GameObject("RyfylkiScaffoldPreview") { layer = LayerMask.NameToLayer("ghost") };
            AdjustablePiece.AddLook(part.transform, held.Kind, held.Height, false);
            return part;
        }
    }
}
