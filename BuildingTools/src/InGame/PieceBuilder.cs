using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Builds the planned pieces a few at a time, so a large job does not freeze the game.</summary>
    internal sealed class PieceBuilder
    {
        private const int PiecesPerFrame = 6;

        // The game writes this on a piece that it should check for support at once.
        private const float CheckAtOnce = -1f;

        private static readonly AccessTools.FieldRef<WearNTear, float> CreateTimeField =
            AccessTools.FieldRefAccess<WearNTear, float>("m_createTime");

        private static readonly EffectList NoEffect = new EffectList();

        public bool IsBuilding { get; private set; }

        /// <param name="onFinished">Gets the ids of the new pieces, in the same order as the planned pieces.</param>
        public void StartBuilding(
            Player player, IReadOnlyList<PlannedPiece> pieces, bool isCheated, Action<List<ZDOID>> onFinished)
        {
            IsBuilding = true;
            BuildingToolsPlugin.Instance.StartCoroutine(BuildPieces(player, pieces, isCheated, onFinished));
        }

        private IEnumerator BuildPieces(
            Player player, IReadOnlyList<PlannedPiece> pieces, bool isCheated, Action<List<ZDOID>> onFinished)
        {
            List<ZDOID> builtIds = new List<ZDOID>();
            try
            {
                for (int first = 0; first < pieces.Count && player != null; first += PiecesPerFrame)
                {
                    int end = Mathf.Min(first + PiecesPerFrame, pieces.Count);
                    for (int i = first; i < end; i++)
                    {
                        // One effect per frame. Hundreds of sounds and dust clouds at once are loud and slow.
                        builtIds.Add(BuildPiece(player, pieces[i], isCheated, i == first, i == 0));
                        WaitWithSupport(builtIds[builtIds.Count - 1]);
                    }

                    yield return null;
                }
            }
            finally
            {
                IsBuilding = false;
                CheckSupport(builtIds);
                onFinished(builtIds);
            }
        }

        /// <summary>
        /// The pieces lean on each other. Those that are built first would fall before the last ones are there, but
        /// the game leaves pieces alone for half a minute when it thinks they were just loaded.
        /// </summary>
        private static void WaitWithSupport(ZDOID builtId) => SetCreateTime(builtId, Time.time);

        private static void CheckSupport(IEnumerable<ZDOID> builtIds)
        {
            foreach (ZDOID builtId in builtIds)
            {
                SetCreateTime(builtId, CheckAtOnce);
            }
        }

        private static void SetCreateTime(ZDOID builtId, float time)
        {
            WearNTear wear = ZNetScene.instance == null ? null : ZNetScene.instance.FindInstance(builtId)?.GetComponent<WearNTear>();
            if (wear != null)
            {
                CreateTimeField(wear) = time;
            }
        }

        private static ZDOID BuildPiece(Player player, PlannedPiece planned, bool isCheated, bool hasEffect, bool isSwingingHammer)
        {
            EffectList normalEffect = planned.Piece.m_placeEffect;
            planned.Piece.m_placeEffect = hasEffect ? normalEffect : NoEffect;
            try
            {
                return CutPiece.CreatePiece(planned.SavedShape, () => player.PlacePiece(
                    planned.Piece, planned.Position, planned.Rotation, isSwingingHammer, isCheated));
            }
            finally
            {
                planned.Piece.m_placeEffect = normalEffect;
            }
        }
    }
}
