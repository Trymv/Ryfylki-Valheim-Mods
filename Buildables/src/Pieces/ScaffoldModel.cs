using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>An open frame with a floor on top and a ladder at one short end. The middle of the bottom is at zero.</summary>
    internal static class ScaffoldModel
    {
        public const float HalfWidth = 1f;
        public const float HalfLength = 2f;
        private const float PostSize = 0.16f;
        private const float BeamSize = 0.1f;
        private const float BraceSize = 0.07f;
        private const float FloorThickness = 0.08f;
        private const int PlanksAcross = 4;
        private const float PlankGap = 0.015f;

        /// <summary>To the right of the middle, seen from outside.</summary>
        private const float LadderPlace = -0.4f;

        private const float PostX = HalfWidth - (PostSize * 0.5f);
        private const float PostZ = HalfLength - (PostSize * 0.5f);

        private static Vector3 LadderBottom => new Vector3(LadderPlace, 0f, HalfLength + (LadderModel.Depth * 0.5f));

        public static void AddLook(Transform look, Transform details, PartSources sources, float height, bool isWorn)
        {
            AddFrame(look, sources.Pole, height, isWorn);
            AddFloor(look, sources.Plank, height, isWorn);
            AddBraces(details, sources.Pole, height, isWorn);
            LadderModel.AddLook(look, details, sources, LadderBottom, height, isWorn);
        }

        public static void AddColliders(Transform piece, float height)
        {
            float postHeight = height - FloorThickness;
            foreach (Vector2 corner in Corners(PostX, PostZ))
            {
                PieceParts.AddBox(piece, new Vector3(corner.x, postHeight * 0.5f, corner.y), new Vector3(PostSize, postHeight, PostSize));
            }

            PieceParts.AddBox(piece, new Vector3(0f, height - (FloorThickness * 0.5f), 0f), new Vector3(HalfWidth * 2f, FloorThickness, HalfLength * 2f));
            LadderModel.AddClimbing(piece, LadderBottom, height, true);
        }

        public static void AddSnapPoints(Transform piece, float height)
        {
            int number = 1;
            foreach (Vector2 corner in Corners(HalfWidth, HalfLength))
            {
                PieceParts.AddSnapPoint(piece, $"$hud_snappoint_bottom {number}", new Vector3(corner.x, 0f, corner.y));
                PieceParts.AddSnapPoint(piece, $"$hud_snappoint_top {number}", new Vector3(corner.x, height, corner.y));
                number++;
            }
        }

        public static Vector2[] Corners(float x, float z) => new[] { new Vector2(x, z), new Vector2(-x, z), new Vector2(x, -z), new Vector2(-x, -z) };

        private static void AddFrame(Transform look, PartSource pole, float height, bool isWorn)
        {
            float postHeight = height - FloorThickness;
            foreach (Vector2 corner in Corners(PostX, PostZ))
            {
                Vector3 foot = new Vector3(corner.x, 0f, corner.y);
                pole.PlaceBetween(look, foot, foot + (Vector3.up * postHeight), PostSize, PostSize, isWorn);
            }

            float beamHeight = postHeight - (BeamSize * 0.5f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 alongSide = new Vector3(PostX * side, beamHeight, 0f);
                pole.PlaceBetween(look, alongSide + (Vector3.back * PostZ), alongSide + (Vector3.forward * PostZ), BeamSize, BeamSize, isWorn);
                Vector3 alongEnd = new Vector3(0f, beamHeight, PostZ * side);
                pole.PlaceBetween(look, alongEnd + (Vector3.left * PostX), alongEnd + (Vector3.right * PostX), BeamSize, BeamSize, isWorn);
            }
        }

        private static void AddFloor(Transform look, PartSource plank, float height, bool isWorn)
        {
            float width = HalfWidth * 2f / PlanksAcross;
            Vector3 size = new Vector3(width - PlankGap, FloorThickness, HalfLength - PlankGap);
            for (int i = 0; i < PlanksAcross; i++)
            {
                float x = -HalfWidth + (width * (i + 0.5f));
                foreach (float z in new[] { -HalfLength * 0.5f, HalfLength * 0.5f })
                {
                    plank.Place(look, new Vector3(x, height - (FloorThickness * 0.5f), z), Quaternion.identity, size, isWorn);
                }
            }
        }

        private static void AddBraces(Transform details, PartSource pole, float height, bool isWorn)
        {
            float top = height - FloorThickness - BeamSize;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 low = new Vector3(PostX * side, 0.1f, -PostZ * side);
                Vector3 high = new Vector3(PostX * side, top, PostZ * side);
                pole.PlaceBetween(details, low, high, BraceSize, BraceSize, isWorn);
            }
        }
    }
}
