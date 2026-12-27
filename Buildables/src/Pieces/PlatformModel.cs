using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>A floor of 2 x 2 m on a wooden truss. The top is at zero, level with the floor of a scaffolding.</summary>
    internal static class PlatformModel
    {
        public const float HalfSize = 1f;
        private const float FloorThickness = 0.08f;
        private const float PlankGap = 0.015f;
        private const int Planks = 4;
        private const float BeamSize = 0.1f;
        private const float BraceSize = 0.08f;

        /// <summary>The middle of the beams right below the floor.</summary>
        private const float UpperBeam = -FloorThickness - (BeamSize * 0.5f);

        /// <summary>The middle of the short beams at the bottom of the truss.</summary>
        private const float LowerBeam = -0.48f;

        private const float LowerHalfLength = 0.45f;
        private const float Side = HalfSize - (BeamSize * 0.5f);

        /// <summary>A bit in from the edge, so the trusses of two platforms beside each other do not flicker.</summary>
        private const float TrussSide = 0.7f;

        public static void AddLook(Transform look, PartSources sources, bool isWorn)
        {
            AddPlanks(look, sources.Plank, isWorn);
            foreach (float side in new[] { -1f, 1f })
            {
                AddBeam(look, sources.Pole, new Vector3(Side * side, UpperBeam, -HalfSize), new Vector3(Side * side, UpperBeam, HalfSize), BeamSize, isWorn);
                AddBeam(look, sources.Pole, new Vector3(-Side, UpperBeam, Side * side), new Vector3(Side, UpperBeam, Side * side), BeamSize, isWorn);
                AddTruss(look, sources.Pole, TrussSide * side, isWorn);
                AddBeam(look, sources.Pole, new Vector3(-TrussSide, LowerBeam, LowerHalfLength * side), new Vector3(TrussSide, LowerBeam, LowerHalfLength * side), BraceSize, isWorn);
            }

            PieceParts.AddDetailLevels(look, PieceParts.AddChild(look, "details"));
        }

        /// <summary>Only the floor, so nobody walks into the truss with their head.</summary>
        public static void AddCollider(Transform piece)
        {
            const float thickness = FloorThickness + BeamSize;
            PieceParts.AddBox(piece, Vector3.down * (thickness * 0.5f), new Vector3(HalfSize * 2f, thickness, HalfSize * 2f));
        }

        public static void AddSnapPoints(Transform piece)
        {
            int number = 1;
            foreach (Vector2 corner in ScaffoldModel.Corners(HalfSize, HalfSize))
            {
                PieceParts.AddSnapPoint(piece, $"$hud_snappoint_corner {number}", new Vector3(corner.x, 0f, corner.y));
                number++;
            }
        }

        private static void AddPlanks(Transform look, PartSource plank, bool isWorn)
        {
            float width = HalfSize * 2f / Planks;
            for (int i = 0; i < Planks; i++)
            {
                Vector3 center = new Vector3(-HalfSize + (width * (i + 0.5f)), -FloorThickness * 0.5f, 0f);
                plank.Place(look, center, Quaternion.identity, new Vector3(width - PlankGap, FloorThickness, HalfSize * 2f), isWorn);
            }
        }

        /// <summary>A beam under the floor, a shorter one below it, and slanted and upright ones between them.</summary>
        private static void AddTruss(Transform look, PartSource pole, float x, bool isWorn)
        {
            AddBeam(look, pole, new Vector3(x, UpperBeam, -Side), new Vector3(x, UpperBeam, Side), BraceSize, isWorn);
            AddBeam(look, pole, new Vector3(x, LowerBeam, -LowerHalfLength), new Vector3(x, LowerBeam, LowerHalfLength), BraceSize, isWorn);
            foreach (float end in new[] { -1f, 1f })
            {
                AddBeam(look, pole, new Vector3(x, UpperBeam, Side * end), new Vector3(x, LowerBeam, LowerHalfLength * end), BraceSize, isWorn);
                AddBeam(look, pole, new Vector3(x, UpperBeam, LowerHalfLength * end), new Vector3(x, LowerBeam, LowerHalfLength * end), BraceSize, isWorn);
            }
        }

        private static void AddBeam(Transform look, PartSource pole, Vector3 from, Vector3 to, float size, bool isWorn) => pole.PlaceBetween(look, from, to, size, size, isWorn);
    }
}
