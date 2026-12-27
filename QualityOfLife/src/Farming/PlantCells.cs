using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>Finds the places in the grid where a plant would grow, with the same rules as the game.</summary>
    internal static class PlantCells
    {
        private const float ExtraSpace = 0.05f;
        private const float QuarterTurn = 90f;
        private static int s_spaceMask;
        private static int s_quarterTurns;

        private static int SpaceMask => s_spaceMask != 0 ? s_spaceMask : s_spaceMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");

        /// <summary>
        /// The held plant is the corner closest to the player, and the grid grows forward and to the right from there.
        /// Turning the plant turns the whole grid.
        /// </summary>
        public static List<Vector3> Find(Transform held, Piece piece, Plant plant)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            float distance = DistanceBetween(plant);
            Quaternion turn = Quaternion.Euler(0f, FindTurn(held.eulerAngles.y), 0f);
            List<Vector3> cells = new List<Vector3>();
            for (int row = 0; row < options.PlantRows.Value; row++)
            {
                for (int column = 0; column < options.PlantColumns.Value; column++)
                {
                    Vector3 offset = turn * new Vector3(column * distance, 0f, row * distance);
                    if (TryFindGround(held.position + offset, out Vector3 cell) && CanGrow(cell, piece, plant))
                    {
                        cells.Add(cell);
                    }
                }
            }

            return cells;
        }

        /// <summary>The corners of the whole field, half a plant further out than the plants themselves.</summary>
        public static Vector3[] FindCorners(Transform held, Plant plant)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            float distance = DistanceBetween(plant);
            float outside = distance * 0.5f;
            float right = (options.PlantColumns.Value * distance) - outside;
            float far = (options.PlantRows.Value * distance) - outside;
            Quaternion turn = Quaternion.Euler(0f, FindTurn(held.eulerAngles.y), 0f);
            Vector3[] corners = { new Vector3(-outside, 0f, -outside), new Vector3(-outside, 0f, far), new Vector3(right, 0f, far), new Vector3(right, 0f, -outside) };
            return System.Array.ConvertAll(corners, corner => held.position + (turn * corner));
        }

        private static float DistanceBetween(Plant plant) => (plant.m_growRadius * 2f) + ExtraSpace;

        /// <summary>
        /// Chooses the side of the plant that points most the way the player looks. This is only done when a new plant is taken
        /// out. After that the field turns with the scroll wheel alone, or it would jump from side to side.
        /// </summary>
        public static void ChooseDirection(Transform held)
        {
            float lookTurn = Quaternion.LookRotation(Player.m_localPlayer.GetLookDir()).eulerAngles.y;
            s_quarterTurns = Mathf.RoundToInt(Mathf.DeltaAngle(held.eulerAngles.y, lookTurn) / QuarterTurn);
        }

        private static float FindTurn(float plantTurn) => plantTurn + (s_quarterTurns * QuarterTurn);

        private static bool TryFindGround(Vector3 point, out Vector3 ground)
        {
            bool isFound = Heightmap.GetHeight(point, out float height);
            ground = new Vector3(point.x, height, point.z);
            return isFound;
        }

        private static bool CanGrow(Vector3 cell, Piece piece, Plant plant)
        {
            Heightmap ground = Heightmap.FindHeightmap(cell);
            if (ground == null || (ground.GetBiome(cell) & plant.m_biome) == 0 || (piece.m_cultivatedGroundOnly && !ground.IsCultivated(cell)))
            {
                return false;
            }

            return !Physics.OverlapSphere(cell, plant.m_growRadius, SpaceMask).Any() && PrivateArea.CheckAccess(cell, 0f, false) && !Location.IsInsideNoBuildLocation(cell);
        }
    }
}
