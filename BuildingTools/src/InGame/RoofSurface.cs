using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>The sloping surface of a built roof piece.</summary>
    internal sealed class RoofSurface
    {
        private RoofSurface(Piece piece, RoofShape shape, List<List<Vector3>> outlines)
        {
            Piece = piece;
            Shape = shape;
            Outlines = outlines;
        }

        public Piece Piece { get; }

        public RoofShape Shape { get; }

        /// <summary>Corners in the world of every part that is left of the piece.</summary>
        public List<List<Vector3>> Outlines { get; }

        /// <summary>Returns null when the piece is not a simple sloping roof.</summary>
        public static RoofSurface Of(Piece piece)
        {
            RoofShape shape = PieceShapeCatalog.ShapeOf(piece.gameObject).Roof;
            return shape == null ? null : new RoofSurface(piece, shape, OutlinesOf(piece, shape));
        }

        public static float HeightAt(RoofShape roof, Vector2 point)
        {
            Vector2 fromLowerEdge = point - PieceShapeSource.SeenFromAbove(roof.LowerEdge);
            return roof.LowerEdge.y + (Vector2.Dot(fromLowerEdge, roof.Uphill) * roof.Steepness);
        }

        private static List<List<Vector3>> OutlinesOf(Piece piece, RoofShape shape)
        {
            CutPiece cutPiece = piece.GetComponent<CutPiece>();
            IEnumerable<TilePart> parts = cutPiece != null
                ? cutPiece.Parts
                : new[] { new TilePart(ConvexPolygon.Rectangle(shape.Area.min, shape.Area.max, EdgeKind.TileBorder), Vector2.zero) };
            return parts.Select(part => part.Polygon.Points.Select(point => piece.transform.TransformPoint(new Vector3(
                point.x, HeightAt(shape, point - part.ModelOffset) + part.ModelHeight, point.y))).ToList()).ToList();
        }
    }
}
