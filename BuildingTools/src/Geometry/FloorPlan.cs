using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>A piece of one tile. The offset tells where that tile's model has its origin.</summary>
    public sealed class TilePart
    {
        public TilePart(ConvexPolygon polygon, Vector2 modelOffset, float modelHeight = 0f)
        {
            Polygon = polygon;
            ModelOffset = modelOffset;
            ModelHeight = modelHeight;
        }

        public ConvexPolygon Polygon { get; }

        public Vector2 ModelOffset { get; }

        /// <summary>Height of the model's origin. Only roofs have parts at different heights.</summary>
        public float ModelHeight { get; }

        public TilePart Moved(Vector2 offset, float heightOffset)
        {
            return new TilePart(Polygon.Moved(offset), ModelOffset + offset, ModelHeight + heightOffset);
        }

        /// <summary>The same part on a piece that is turned half a round, so x points the other way.</summary>
        /// <param name="modelMiddle">Middle of the model along x. A model that is longer to one side moves when it turns.</param>
        public TilePart TurnedAround(float modelMiddle)
        {
            return new TilePart(
                Polygon.Mirrored(point => new Vector2(-point.x, point.y)), new Vector2(-ModelOffset.x - (modelMiddle * 2f), ModelOffset.y), ModelHeight);
        }
    }

    public sealed class PlannedTile
    {
        private readonly Vector2 _slope;

        /// <param name="slope">How much the surface rises per metre in both directions. Zero for floors.</param>
        public PlannedTile(IEnumerable<TilePart> parts, bool isWhole, Vector2 slope)
        {
            Parts = parts.ToList();
            IsWhole = isWhole;
            _slope = slope;
        }

        public List<TilePart> Parts { get; }

        /// <summary>True for an uncut tile, which can be built as the game's normal floor piece.</summary>
        public bool IsWhole { get; private set; }

        public float Area => Parts.Sum(part => part.Polygon.Area);

        /// <summary>Whole tiles keep their grid position. Cut tiles are placed at the middle of what is left.</summary>
        public Vector2 Position => IsWhole ? Parts[0].ModelOffset : CentreOfParts();

        public float Height => Vector2.Dot(_slope, Position);

        public IEnumerable<TilePart> PartsRelativeToPosition()
        {
            Vector2 position = Position;
            float height = Height;
            return Parts.Select(part => part.Moved(-position, -height));
        }

        public void TakeOver(PlannedTile other)
        {
            Parts.AddRange(other.Parts);
            IsWhole = false;
        }

        private Vector2 CentreOfParts()
        {
            Vector2 weightedSum = Vector2.zero;
            foreach (TilePart part in Parts)
            {
                weightedSum += part.Polygon.Centroid() * part.Polygon.Area;
            }

            return weightedSum / Area;
        }
    }

    public enum FloorPlanStatus
    {
        Ready,
        NoRoom,
        TooLarge,
        AlreadyCovered
    }

    public sealed class FloorPlan
    {
        public FloorPlan(FloorPlanStatus status, IReadOnlyList<PlannedTile> tiles, WalledRoom room)
        {
            Status = status;
            Tiles = tiles;
            Room = room;
        }

        public FloorPlanStatus Status { get; }

        public IReadOnlyList<PlannedTile> Tiles { get; }

        public WalledRoom Room { get; }

        public static FloorPlan WithoutTiles(FloorPlanStatus status, WalledRoom room)
        {
            return new FloorPlan(status, new List<PlannedTile>(), room);
        }
    }
}
