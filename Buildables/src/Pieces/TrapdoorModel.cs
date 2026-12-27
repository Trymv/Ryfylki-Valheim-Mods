using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    internal enum TrapdoorMaterial
    {
        Wood,
        Ashwood,
        Iron
    }

    /// <summary>A frame of 1 x 1 m that fits in a floor, and a lid with its hinge at -Z.</summary>
    internal static class TrapdoorModel
    {
        /// <summary>Only used by ladders, see LadderSnapPatch.</summary>
        public const string LadderSnapPoint = "ryfylki_ladder_point";

        /// <summary>The top of the frame and the lid, above the position of the piece.</summary>
        public const float FloorHeight = Top;

        private const float HalfSize = 0.5f;
        private const float FrameWidth = 0.08f;
        private const float FrameThickness = 0.12f;
        private const float LidThickness = 0.06f;
        private const float LidGap = 0.01f;

        /// <summary>The top of the wooden floors of the game is 8 cm above their snap points.</summary>
        private const float Top = 0.08f;

        private const float LidSize = (HalfSize - FrameWidth - LidGap) * 2f;
        private const int WoodenPlanks = 3;
        private const int BarsAlong = 6;
        private const int BarsAcross = 3;
        private const float BarSize = 0.035f;

        private static float FramePlace => HalfSize - (FrameWidth * 0.5f);

        private static float FrameHeight => Top - (FrameThickness * 0.5f);

        public static Vector3 Hinge => new Vector3(0f, Top - (LidThickness * 0.5f), -LidSize * 0.5f);

        public static void AddFrameLook(Transform look, PartSources sources, TrapdoorMaterial material, bool isWorn)
        {
            PartSource beam = BeamOf(sources, material);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 alongSide = new Vector3(FramePlace * side, FrameHeight, 0f);
                beam.PlaceBetween(look, alongSide + (Vector3.back * HalfSize), alongSide + (Vector3.forward * HalfSize), FrameWidth, FrameThickness, isWorn);
                Vector3 alongEnd = new Vector3(0f, FrameHeight, FramePlace * side);
                float inside = HalfSize - FrameWidth;
                beam.PlaceBetween(look, alongEnd + (Vector3.left * inside), alongEnd + (Vector3.right * inside), FrameWidth, FrameThickness, isWorn);
            }
        }

        /// <param name="lid">Its position is the hinge.</param>
        public static void AddLidLook(Transform lid, PartSources sources, TrapdoorMaterial material)
        {
            Vector3 middle = Vector3.forward * (LidSize * 0.5f);
            switch (material)
            {
                case TrapdoorMaterial.Wood:
                    AddPlanks(lid, sources);
                    break;
                case TrapdoorMaterial.Ashwood:
                    sources.AshwoodFloor.Place(lid, middle, Quaternion.identity, new Vector3(LidSize, LidThickness, LidSize), false);
                    break;
                default:
                    AddBars(lid, sources.IronBar);
                    break;
            }

            AddHandles(lid, sources.IronBar);
        }

        public static void AddFrameColliders(Transform piece)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                PieceParts.AddBox(piece, new Vector3(FramePlace * side, FrameHeight, 0f), new Vector3(FrameWidth, FrameThickness, HalfSize * 2f));
                PieceParts.AddBox(piece, new Vector3(0f, FrameHeight, FramePlace * side), new Vector3((HalfSize - FrameWidth) * 2f, FrameThickness, FrameWidth));
            }
        }

        public static void AddLidCollider(Transform lid) => PieceParts.AddBox(lid, Vector3.forward * (LidSize * 0.5f), new Vector3(LidSize, LidThickness, LidSize));

        /// <summary>The corners fit the floors, and the others put a ladder in the middle of a side.</summary>
        public static void AddSnapPoints(Transform piece)
        {
            int number = 1;
            foreach (Vector2 corner in ScaffoldModel.Corners(HalfSize, HalfSize))
            {
                PieceParts.AddSnapPoint(piece, $"$hud_snappoint_corner {number}", new Vector3(corner.x, 0f, corner.y));
                number++;
            }

            foreach (Vector3 side in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
            {
                Vector3 along = Vector3.Cross(Vector3.up, side) * (LadderModel.Width * 0.5f);
                PieceParts.AddSnapPoint(piece, LadderSnapPoint, (side * FramePlace) + along);
                PieceParts.AddSnapPoint(piece, LadderSnapPoint, (side * FramePlace) - along);
            }
        }

        private static PartSource BeamOf(PartSources sources, TrapdoorMaterial material)
        {
            switch (material)
            {
                case TrapdoorMaterial.Wood:
                    return sources.Plank;
                case TrapdoorMaterial.Ashwood:
                    return sources.AshwoodBeam;
                default:
                    return sources.IronBar;
            }
        }

        private static void AddPlanks(Transform lid, PartSources sources)
        {
            float width = LidSize / WoodenPlanks;
            for (int i = 0; i < WoodenPlanks; i++)
            {
                Vector3 center = new Vector3((-LidSize * 0.5f) + (width * (i + 0.5f)), 0f, LidSize * 0.5f);
                sources.DoorPlank.Place(lid, center, Quaternion.identity, new Vector3(width - LidGap, LidThickness, LidSize), false);
            }

            foreach (float share in new[] { 0.2f, 0.8f })
            {
                Vector3 center = new Vector3(0f, -LidThickness * 0.75f, LidSize * share);
                sources.Plank.Place(lid, center, Quaternion.Euler(0f, 90f, 0f), new Vector3(0.12f, LidThickness * 0.5f, LidSize * 0.94f), false);
            }
        }

        private static void AddBars(Transform lid, PartSource bar)
        {
            for (int i = 0; i < BarsAlong; i++)
            {
                float x = Mathf.Lerp(-LidSize * 0.5f, LidSize * 0.5f, i / (BarsAlong - 1f)) * 0.95f;
                bar.PlaceBetween(lid, new Vector3(x, 0f, 0f), new Vector3(x, 0f, LidSize), BarSize, BarSize, false);
            }

            for (int i = 0; i < BarsAcross; i++)
            {
                float z = Mathf.Lerp(BarSize, LidSize - BarSize, i / (BarsAcross - 1f));
                bar.PlaceBetween(lid, new Vector3(-LidSize * 0.5f, 0f, z), new Vector3(LidSize * 0.5f, 0f, z), BarSize * 1.4f, BarSize * 1.4f, false);
            }
        }

        private static void AddHandles(Transform lid, PartSource bar)
        {
            float z = LidSize * 0.88f;
            foreach (float y in new[] { LidThickness * 0.7f, -LidThickness * 1.1f })
            {
                bar.PlaceBetween(lid, new Vector3(-0.1f, y, z), new Vector3(0.1f, y, z), BarSize, BarSize * 0.7f, false);
            }
        }
    }
}
