using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Where the tiles of a floor lie, and how they are turned, in the floor plan.</summary>
    public sealed class FloorGrid
    {
        private const float SamePlaceTolerance = 0.01f;
        private const float SameDirectionTolerance = 0.005f;

        /// <summary>The grid of the held piece, which the floor plan itself follows.</summary>
        public static readonly FloorGrid OfHeldPiece = new FloorGrid(Vector2.zero, Vector2.right);

        private FloorGrid(Vector2 origin, Vector2 right)
        {
            Origin = origin;
            Right = right;
            Up = new Vector2(-right.y, right.x);
        }

        public Vector2 Origin { get; }

        public Vector2 Right { get; }

        public Vector2 Up { get; }

        /// <summary>The grid with a corner of a tile in the given place, along a side of another floor.</summary>
        public static FloorGrid WithCornerAt(Vector2 corner, Vector2 side, Rect tile)
        {
            Vector2 right = ClosestToHeldPiece(side.normalized);
            FloorGrid turned = new FloorGrid(Vector2.zero, right);
            return new FloorGrid(corner - turned.ToPlan(tile.min), right);
        }

        public Vector2 ToGrid(Vector2 planPosition)
        {
            Vector2 offset = planPosition - Origin;
            return new Vector2(Vector2.Dot(offset, Right), Vector2.Dot(offset, Up));
        }

        public Vector2 ToPlan(Vector2 gridPosition) => Origin + (Right * gridPosition.x) + (Up * gridPosition.y);

        public ConvexPolygon ToGrid(ConvexPolygon polygon)
        {
            return new ConvexPolygon(polygon.Points.Select(ToGrid).ToList(), polygon.EdgeKinds);
        }

        /// <summary>True when the tiles of both grids lie in the same places.</summary>
        public bool IsSameAs(FloorGrid other, Rect tile)
        {
            Vector2 offset = ToGrid(other.Origin);
            return Vector2.Distance(Right, other.Right) < SameDirectionTolerance
                && IsWholeStep(offset.x, tile.width)
                && IsWholeStep(offset.y, tile.height);
        }

        private static bool IsWholeStep(float distance, float step)
        {
            return Mathf.Abs(distance - (Mathf.Round(distance / step) * step)) < SamePlaceTolerance;
        }

        /// <summary>Quarter turns of the held piece are kept, because they decide the direction of the planks.</summary>
        private static Vector2 ClosestToHeldPiece(Vector2 side)
        {
            Vector2 turned = new Vector2(-side.y, side.x);
            return new[] { side, -side, turned, -turned }.OrderByDescending(direction => direction.x).First();
        }
    }
}
