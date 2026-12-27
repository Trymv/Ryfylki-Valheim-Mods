using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    internal enum AdjustableKind
    {
        Scaffold,
        Ladder
    }

    /// <summary>
    /// A scaffolding or ladder. The prefab is empty: the look, colliders and snap points are made here, for the height that is
    /// saved with the piece.
    /// </summary>
    internal sealed class AdjustablePiece : TowerPart
    {
        private const float HeightWhenMissing = 2f;
        private static readonly int s_heightData = "ryfylki.height".GetStableHashCode();
        private static readonly int s_costData = "ryfylki.cost".GetStableHashCode();

        /// <summary>Scaffoldings of version 0.1.0 cost this for every height.</summary>
        private const int CostBeforeSaving = 2;

        private static readonly List<AdjustablePiece> s_built = new List<AdjustablePiece>();

        /// <summary>Set on the prefab. The game copies public fields to every new piece.</summary>
        public AdjustableKind Kind;

        private bool _isPrepared;
        private bool _isNew;

        /// <summary>Every loaded piece that stands in the world, without the one in the player's hand.</summary>
        public static IReadOnlyList<AdjustablePiece> Built => s_built;

        public bool IsScaffold => Kind == AdjustableKind.Scaffold;

        public override bool IsInTower => IsScaffold;

        public override Vector2 HalfSize => IsScaffold ? new Vector2(ScaffoldModel.HalfWidth, ScaffoldModel.HalfLength) : new Vector2(LadderModel.Width, LadderModel.Depth) * 0.5f;

        /// <summary>Must happen before the game looks for the renderers of the piece.</summary>
        private void Prepare()
        {
            if (_isPrepared)
            {
                return;
            }

            _isPrepared = true;
            View = GetComponent<ZNetView>();
            Height = FindHeight(View == null ? null : View.GetZDO());
            Build();
            Piece piece = GetComponent<Piece>();
            piece.m_resources[0].m_amount = FindPaidCost(View == null ? null : View.GetZDO());
        }

        private void Awake()
        {
            Prepare();
            if (IsBuilt)
            {
                s_built.Add(this);
            }
        }

        private void OnDestroy() => s_built.Remove(this);

        private float FindHeight(ZDO data)
        {
            if (data == null)
            {
                return PieceHeights.Chosen(Kind);
            }

            float saved = data.GetFloat(s_heightData, 0f);
            if (saved > 0f)
            {
                return saved;
            }

            float height = data.IsOwner() ? PieceHeights.Chosen(Kind) : HeightWhenMissing;
            if (data.IsOwner())
            {
                data.Set(s_heightData, height);
                _isNew = true;
            }

            return height;
        }

        /// <summary>What was paid when it was built, so that a new price never gives back more or less than that.</summary>
        private int FindPaidCost(ZDO data)
        {
            int cost = PieceHeights.CostOf(Kind, Height);
            if (data == null)
            {
                return cost;
            }

            int saved = data.GetInt(s_costData, 0);
            if (saved > 0)
            {
                return saved - 1;
            }

            if (_isNew)
            {
                // One more than the cost, because zero means that nothing is saved.
                data.Set(s_costData, cost + 1);
                return cost;
            }

            return IsScaffold ? Mathf.Min(cost, CostBeforeSaving) : cost;
        }

        private void Build()
        {
            WearNTear wear = GetComponent<WearNTear>();
            wear.m_comOffset = Vector3.up * (Height * 0.5f);
            PieceParts.UseLooks(wear, AddLook(transform, Kind, Height, false), AddLook(transform, Kind, Height, true));
            if (IsScaffold)
            {
                ScaffoldModel.AddColliders(transform, Height);
                ScaffoldModel.AddSnapPoints(transform, Height);
            }
            else
            {
                LadderModel.AddClimbing(transform, Vector3.zero, Height, false);
                LadderModel.AddSnapPoints(transform, Height);
            }
        }

        public static Transform AddLook(Transform parent, AdjustableKind kind, float height, bool isWorn)
        {
            Transform look = PieceParts.AddChild(parent, isWorn ? "Worn" : "New");
            Transform details = PieceParts.AddChild(look, "details");
            if (kind == AdjustableKind.Scaffold)
            {
                ScaffoldModel.AddLook(look, details, PieceRegistry.Sources, height, isWorn);
            }
            else
            {
                LadderModel.AddLook(look, details, PieceRegistry.Sources, Vector3.zero, height, isWorn);
            }

            PieceParts.AddDetailLevels(look, details);
            return look;
        }

        [HarmonyPatch(typeof(WearNTear), "Awake")]
        private static class PreparePatch
        {
            private static void Prefix(WearNTear __instance)
            {
                AdjustablePiece piece = __instance.GetComponent<AdjustablePiece>();
                if (piece != null)
                {
                    piece.Prepare();
                }
            }
        }
    }
}
