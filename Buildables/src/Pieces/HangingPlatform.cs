using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>A floor for building out in the air. Remembers what was paid, so that a new price does not change what it gives back.</summary>
    internal sealed class HangingPlatform : TowerPart
    {
        public const int Cost = 2;

        /// <summary>Platforms of version 0.2.0 to 0.2.2 cost this, and did not save it.</summary>
        private const int CostBeforeSaving = 4;

        private static readonly int s_costData = "ryfylki.cost".GetStableHashCode();
        private static readonly List<HangingPlatform> s_built = new List<HangingPlatform>();

        /// <summary>Every loaded platform that stands in the world, without the one in the player's hand.</summary>
        public static IReadOnlyList<HangingPlatform> Built => s_built;

        public override Vector2 HalfSize => new Vector2(PlatformModel.HalfSize, PlatformModel.HalfSize);

        private void Awake()
        {
            View = GetComponent<ZNetView>();
            if (IsBuilt)
            {
                s_built.Add(this);

                // One more than the cost is saved, as for scaffoldings.
                int saved = View.GetZDO().GetInt(s_costData, 0);
                UseCost(saved > 0 ? saved - 1 : CostBeforeSaving);
            }
        }

        private void OnDestroy() => s_built.Remove(this);

        private void UseCost(int cost) => GetComponent<Piece>().m_resources[0].m_amount = cost;

        private void SaveCost()
        {
            View.GetZDO().Set(s_costData, Cost + 1);
            UseCost(Cost);
        }

        /// <summary>The game sets the creator once, right after a player has built the piece.</summary>
        [HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
        private static class SaveCostPatch
        {
            private static void Postfix(Piece __instance)
            {
                HangingPlatform platform = __instance.GetComponent<HangingPlatform>();
                if (platform != null && platform.IsBuilt)
                {
                    platform.SaveCost();
                }
            }
        }
    }
}
