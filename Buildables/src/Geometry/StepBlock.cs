using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>
    /// Makes two low steps and a high one out of a block that is 1 m high and thick. It looks like an L from the end, with a smaller
    /// corner cut out of its foot. The top and the front are folded inwards along the new outline, so the texture is not stretched.
    /// </summary>
    internal static class StepBlock
    {
        private const float Half = StepProfile.Half;
        private const float SoftEnd = 0.08f;
        private const float Tolerance = 0.0001f;

        /// <summary>The changed part has several sides, and each gets its own corners so that its edges are sharp.</summary>
        private const int Kept = 0;
        private const int Removed = -1;

        /// <param name="halfLength">Half of the block along X.</param>
        public static SolidMesh From(SolidMesh block, float halfLength)
        {
            SplitAtFolds(block, halfLength);
            Vector2[] slidesUp = TextureSlide.Along(block, 1);
            Vector2[] slidesForward = TextureSlide.Along(block, 2);
            SolidMesh step = new SolidMesh();
            Dictionary<(int, int), int> moved = new Dictionary<(int, int), int>();
            List<OldPlace> oldPlaces = new List<OldPlace>();
            for (int i = 0; i < block.Triangles.Count; i++)
            {
                Vector3 center = block.CenterOf(i - (i % 3));
                int side = SideOf(center, halfLength);
                if (side != Removed)
                {
                    int vertex = block.Triangles[i];
                    if (!moved.TryGetValue((vertex, side), out int newVertex))
                    {
                        SolidVertex old = block.Vertices[vertex];
                        newVertex = step.Add(side == Kept ? Flatten(old, halfLength) : Fold(old, IsOnTop(center), AlongOutline(center), halfLength));
                        moved.Add((vertex, side), newVertex);
                        oldPlaces.Add(new OldPlace(old.Position, side != Kept, slidesUp[vertex], slidesForward[vertex]));
                    }

                    step.Triangles.Add(newVertex);
                }
            }

            OpenEnds.Close(step, oldPlaces);
            return step;
        }

        private static void SplitAtFolds(SolidMesh block, float halfLength)
        {
            float diagonal = 1f / Mathf.Sqrt(2f);
            block.Split(Vector3.forward, 0f);
            block.Split(Vector3.up, StepProfile.Bottom);
            block.Split(Vector3.forward, StepProfile.LowStep, IsAtFold);
            block.Split(Vector3.up, 0f, IsAtFold);
            block.Split(Vector3.up, StepProfile.LowStep, IsAtFold);
            block.Split(new Vector3(0f, 1f, -1f).normalized, 0f, IsAtFold);
            foreach (Vector3 end in new[] { Vector3.right, Vector3.left })
            {
                block.Split((end - Vector3.up).normalized, (halfLength - Half) * diagonal, IsAtFold);
                block.Split((end - Vector3.forward).normalized, (halfLength - Half) * diagonal, IsAtFold);
            }

            // The rest of the block is split as little as possible, but its edges must have the same points as the folded part.
            bool IsAtFold(int triangle) => HighestOn(1, triangle) > StepProfile.Bottom - Tolerance && HighestOn(2, triangle) > -Tolerance;
            float HighestOn(int axis, int triangle) => Enumerable.Range(triangle, 3).Max(corner => block.PositionAt(corner)[axis]);
        }

        /// <returns>A number for each side of the outline, or one of the two constants.</returns>
        private static int SideOf(Vector3 place, float halfLength)
        {
            if (place.y < StepProfile.Bottom || place.z < 0f)
            {
                return Kept;
            }

            if (Mathf.Abs(place.x) - halfLength > Mathf.Max(place.y, place.z) - Half)
            {
                return StepProfile.IsInside(place) ? Kept : Removed;
            }

            return IsOnTop(place) ? 1 : 2 + Mathf.FloorToInt((Half - place.y) / StepProfile.LowStep);
        }

        private static bool IsOnTop(Vector3 place) => place.y > place.z;

        private static float AlongOutline(Vector3 place) => IsOnTop(place) ? place.z : (2f * Half) - place.y;

        private static SolidVertex Flatten(SolidVertex vertex, float halfLength)
        {
            vertex.Position = StepProfile.FlattenEnd(vertex.Position, halfLength);
            return vertex;
        }

        /// <param name="alongSide">Any place on the same side of the outline, as the edges belong to two sides.</param>
        private static SolidVertex Fold(SolidVertex vertex, bool isOnTop, float alongSide, float halfLength)
        {
            Vector3 position = vertex.Position;
            bool isAtFold = isOnTop ? position.z < Tolerance : position.y < StepProfile.Bottom + Tolerance;
            if (isAtFold)
            {
                vertex = Flatten(vertex, halfLength);
            }
            else
            {
                float along = isOnTop ? position.z : (2f * Half) - position.y;
                float bump = (isOnTop ? position.y : position.z) - Half;
                float outwards = Mathf.SmoothStep(0f, 1f, (halfLength + bump - Mathf.Abs(position.x)) / SoftEnd);
                float x = position.x - (Mathf.Sign(position.x) * bump * (1f - outwards));
                vertex.Position = StepProfile.PlaceAt(x, along, bump, outwards);
            }

            vertex.Normal = StepProfile.Turn(vertex.Normal, alongSide);
            Vector3 tangent = StepProfile.Turn(vertex.Tangent, alongSide);
            vertex.Tangent = new Vector4(tangent.x, tangent.y, tangent.z, vertex.Tangent.w);
            return vertex;
        }
    }
}
