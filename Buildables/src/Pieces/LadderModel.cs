using RyfylkiBuildables.Climbing;
using RyfylkiBuildables.Geometry;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>Two rails with rungs between them. The middle of the bottom is at zero, and the ladder is climbed from +Z.</summary>
    internal static class LadderModel
    {
        public const float Width = 0.6f;
        public const float Depth = 0.1f;
        private const float RailWidth = 0.08f;
        private const float RungThickness = 0.055f;

        public static void AddLook(Transform look, Transform details, PartSources sources, Vector3 bottom, float height, bool isWorn)
        {
            float railPlace = (Width - RailWidth) * 0.5f;
            foreach (float x in new[] { -railPlace, railPlace })
            {
                Vector3 foot = bottom + new Vector3(x, 0f, 0f);
                sources.Pole.PlaceBetween(look, foot, foot + (Vector3.up * height), RailWidth, Depth * 0.8f, isWorn);
            }

            float spacing = LadderRungs.Spacing(height);
            for (int i = 1; i <= LadderRungs.Count(height); i++)
            {
                Vector3 middle = bottom + (Vector3.up * ((spacing * i) - (RungThickness * 0.5f)));
                Vector3 side = Vector3.right * (railPlace + (RailWidth * 0.25f));
                sources.Pole.PlaceBetween(details, middle - side, middle + side, RungThickness, RungThickness, isWorn);
            }
        }

        /// <param name="isOneSided">True when there is something behind the ladder.</param>
        public static void AddClimbing(Transform piece, Vector3 bottom, float height, bool isOneSided)
        {
            Transform ladder = PieceParts.AddChild(piece, "Ladder", bottom);
            BoxCollider box = ladder.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (height * 0.5f);
            box.size = new Vector3(Width, height, Depth);
            ClimbableLadder climbable = ladder.gameObject.AddComponent<ClimbableLadder>();
            climbable.Length = height;
            climbable.IsOneSided = isOneSided;
        }

        /// <summary>At the outside of the rails, so the ladder stands beside a corner and not in front of it.</summary>
        public static void AddSnapPoints(Transform piece, float height)
        {
            int number = 1;
            foreach (float x in new[] { -Width * 0.5f, Width * 0.5f })
            {
                PieceParts.AddSnapPoint(piece, $"$hud_snappoint_bottom {number}", new Vector3(x, 0f, 0f));
                PieceParts.AddSnapPoint(piece, $"$hud_snappoint_top {number}", new Vector3(x, height, 0f));
                number++;
            }
        }
    }
}
