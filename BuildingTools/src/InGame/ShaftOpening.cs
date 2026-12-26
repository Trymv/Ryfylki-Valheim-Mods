using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Makes a hole through every floor, roof and beam above a place, for a chimney.</summary>
    internal sealed class ShaftOpening
    {
        private const float SmallestOverlapArea = 0.02f;
        private const float SmallestRestArea = 0.01f;
        private const float LowestCeiling = 0.5f;

        private readonly List<Piece> _cutPieces = new List<Piece>();
        private readonly List<PlannedPiece> _rests = new List<PlannedPiece>();

        /// <param name="hole">The corners in the world, counter-clockwise seen from above.</param>
        /// <param name="outline">The outside of the chimney, which decides how high it must be.</param>
        /// <param name="inside">The open space between the walls of the chimney.</param>
        public ShaftOpening(
            BuildingSite site, IReadOnlyList<Vector3> hole, IReadOnlyList<Vector3> outline, IReadOnlyList<Vector3> inside, float bottom)
        {
            foreach (Piece piece in site.Pieces.Where(piece => IsNear(piece, outline, bottom)))
            {
                List<TilePart> parts = PartsOf(piece);
                float? highest = parts == null ? null : HighestOverlap(piece, parts, ToLocal(piece, outline));
                if (highest > bottom + LowestCeiling)
                {
                    Highest = Mathf.Max(Highest ?? float.MinValue, highest.Value);
                    Cut(piece, parts, ToLocal(piece, hole));
                }
                else if (parts == null && IsInTheWay(piece, inside, bottom))
                {
                    ObstacleCount++;
                }
            }
        }

        /// <summary>The highest point of the roof around the chimney. Null under the open sky.</summary>
        public float? Highest { get; private set; }

        /// <summary>Walls and poles inside the chimney, which stay where they are.</summary>
        public int ObstacleCount { get; private set; }

        public IReadOnlyList<Piece> CutPieces => _cutPieces;

        /// <summary>What is built again of the pieces with a hole in them.</summary>
        public IReadOnlyList<PlannedPiece> Rests => _rests;

        /// <summary>The kind of roof that the chimney goes through, or null.</summary>
        public Piece RoofKind => _cutPieces
            .Where(piece => PieceShapeCatalog.ShapeOf(piece.gameObject).Roof != null)
            .Select(piece => PieceShapeCatalog.PrefabOf(piece.gameObject))
            .GroupBy(prefab => prefab)
            .OrderByDescending(kind => kind.Count())
            .FirstOrDefault()?.Key;

        private void Cut(Piece piece, List<TilePart> parts, ConvexPolygon hole)
        {
            if (parts.Sum(part => part.Polygon.IntersectedWith(hole)?.Area ?? 0f) < SmallestOverlapArea)
            {
                return;
            }

            _cutPieces.Add(piece);
            List<TilePart> rest = parts
                .SelectMany(part => part.Polygon.Without(hole, SmallestRestArea).Select(polygon => new TilePart(polygon, part.ModelOffset, part.ModelHeight)))
                .Where(part => part.Polygon.Area > SmallestRestArea)
                .ToList();
            if (rest.Count > 0)
            {
                RoofShape roof = PieceShapeCatalog.ShapeOf(piece.gameObject).Roof;
                PlannedTile tile = new PlannedTile(rest, false, roof == null ? Vector2.zero : roof.Uphill * roof.Steepness);
                Vector3 centre = new Vector3(tile.Position.x, tile.Height, tile.Position.y);
                _rests.Add(new PlannedPiece(piece.transform.TransformPoint(centre), piece.transform.rotation, tile.PartsRelativeToPosition())
                {
                    Piece = PieceShapeCatalog.PrefabOf(piece.gameObject)
                });
            }
        }

        /// <summary>Seen from above. Null for a piece that cannot or should not get a hole.</summary>
        private static List<TilePart> PartsOf(Piece piece)
        {
            bool isUpright = piece.transform.up.y > 0.999f;
            Rect? area = isUpright ? AreaOf(piece) : null;
            if (!area.HasValue || PieceShapeCatalog.PrefabOf(piece.gameObject) == null)
            {
                return null;
            }

            CutPiece cutPiece = piece.GetComponent<CutPiece>();
            if (cutPiece != null)
            {
                return cutPiece.View == CutView.Above ? cutPiece.Parts.ToList() : null;
            }

            return new List<TilePart> { new TilePart(ConvexPolygon.Rectangle(area.Value.min, area.Value.max, EdgeKind.TileBorder), Vector2.zero) };
        }

        private static Rect? AreaOf(Piece piece)
        {
            PieceShape shape = PieceShapeCatalog.ShapeOf(piece.gameObject);
            if (shape.Floor != null || shape.Roof != null)
            {
                return shape.Floor?.Area ?? shape.Roof.Area;
            }

            // Ridges, corners of roofs and beams (also those of logs, which are named as walls) have no simple shape, but can be cut like everything else.
            string name = Utils.GetPrefabName(piece.gameObject).ToLowerInvariant();
            bool isPartOfRoof = shape.Wall == null && shape.Pole == null && (name.Contains("roof") || name.Contains("beam"));
            isPartOfRoof |= name.Contains("wall_log");
            if (!isPartOfRoof)
            {
                return null;
            }

            Bounds bounds = PieceShapeCatalog.BoundsOf(PieceShapeCatalog.PrefabOf(piece.gameObject) ?? piece);
            return Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
        }

        private static float? HighestOverlap(Piece piece, List<TilePart> parts, ConvexPolygon outline)
        {
            List<float> heights = parts
                .Select(part => (Part: part, Overlap: part.Polygon.IntersectedWith(outline)))
                .Where(overlap => overlap.Overlap != null && overlap.Overlap.Area > SmallestOverlapArea)
                .SelectMany(overlap => overlap.Overlap.Points.Select(point => HeightAt(piece, overlap.Part, point)))
                .ToList();
            return heights.Count == 0 ? (float?)null : heights.Max();
        }

        private static float HeightAt(Piece piece, TilePart part, Vector2 point)
        {
            PieceShape shape = PieceShapeCatalog.ShapeOf(piece.gameObject);
            if (shape.Roof != null)
            {
                return piece.transform.position.y + part.ModelHeight + RoofSurface.HeightAt(shape.Roof, point - part.ModelOffset);
            }

            float top = shape.Floor?.Top ?? PieceShapeCatalog.BoundsOf(PieceShapeCatalog.PrefabOf(piece.gameObject)).max.y;
            return piece.transform.position.y + part.ModelHeight + top;
        }

        private static ConvexPolygon ToLocal(Piece piece, IReadOnlyList<Vector3> corners)
        {
            List<Vector2> points = corners.Select(corner => PieceShapeSource.SeenFromAbove(piece.transform.InverseTransformPoint(corner))).ToList();
            return new ConvexPolygon(points, points.ConvertAll(_ => EdgeKind.RoomBoundary));
        }

        /// <summary>True for a wall or pole that reaches into the open space of the chimney.</summary>
        private static bool IsInTheWay(Piece piece, IReadOnlyList<Vector3> inside, float bottom)
        {
            PieceShape shape = PieceShapeCatalog.ShapeOf(piece.gameObject);
            Piece prefab = shape.Wall == null && shape.Pole == null ? null : PieceShapeCatalog.PrefabOf(piece.gameObject);
            if (prefab == null)
            {
                return false;
            }

            Bounds bounds = PieceShapeCatalog.BoundsOf(prefab);
            ConvexPolygon footprint = ConvexPolygon.Rectangle(
                PieceShapeSource.SeenFromAbove(bounds.min), PieceShapeSource.SeenFromAbove(bounds.max), EdgeKind.Internal);
            return piece.transform.TransformPoint(bounds.center).y > bottom
                && (footprint.IntersectedWith(ToLocal(piece, inside))?.Area ?? 0f) > SmallestOverlapArea;
        }

        private static bool IsNear(Piece piece, IReadOnlyList<Vector3> outline, float bottom)
        {
            const float LargestPiece = 6f;
            Vector3 position = piece.transform.position;
            return position.y > bottom - LargestPiece
                && position.x > outline.Min(corner => corner.x) - LargestPiece && position.x < outline.Max(corner => corner.x) + LargestPiece
                && position.z > outline.Min(corner => corner.z) - LargestPiece && position.z < outline.Max(corner => corner.z) + LargestPiece;
        }
    }
}
