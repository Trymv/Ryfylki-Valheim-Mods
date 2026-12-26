using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>The space a built piece takes up, in its own coordinates, also when it is cut.</summary>
    internal sealed class SolidPart
    {
        private const float RoofThickness = 0.3f;

        private readonly CutPiece _cut;

        public SolidPart(Piece piece)
        {
            Bounds = PieceShapeCatalog.BoundsOf(PieceShapeCatalog.PrefabOf(piece.gameObject));
            _cut = piece.GetComponent<CutPiece>();
            if (_cut != null && _cut.Parts.Count > 0)
            {
                Bounds = BoundsOfRest(Bounds, PieceShapeCatalog.ShapeOf(piece.gameObject).Roof);
            }
        }

        public Bounds Bounds { get; }

        /// <summary>For a point inside the bounds: false where the piece has been cut away.</summary>
        public bool Contains(Vector3 point)
        {
            return _cut == null || _cut.Parts.Any(part => PolygonMath.Contains(part.Polygon.Points, Flat(point)));
        }

        private Vector2 Flat(Vector3 point)
        {
            switch (_cut.View)
            {
                case CutView.Front:
                    return new Vector2(point.x, point.y);
                case CutView.Side:
                    return new Vector2(point.y, point.z);
                default:
                    return new Vector2(point.x, point.z);
            }
        }

        /// <summary>A cut piece stands in the middle of what is left, so it can reach outside its normal bounds.</summary>
        private Bounds BoundsOfRest(Bounds whole, RoofShape roof)
        {
            List<Vector2> corners = _cut.Parts.SelectMany(part => part.Polygon.Points).ToList();
            Vector2 from = new Vector2(corners.Min(corner => corner.x), corners.Min(corner => corner.y));
            Vector2 to = new Vector2(corners.Max(corner => corner.x), corners.Max(corner => corner.y));
            Vector3 min = whole.min;
            Vector3 max = whole.max;
            switch (_cut.View)
            {
                case CutView.Front:
                    (min.x, min.y, max.x, max.y) = (from.x, from.y, to.x, to.y);
                    break;
                case CutView.Side:
                    (min.y, min.z, max.y, max.z) = (from.x, from.y, to.x, to.y);
                    break;
                default:
                    (min.x, min.z, max.x, max.z) = (from.x, from.y, to.x, to.y);
                    (min.y, max.y) = HeightsOfRest(whole, roof);
                    break;
            }

            Bounds rest = new Bounds();
            rest.SetMinMax(min, max);
            return rest;
        }

        private (float Lowest, float Highest) HeightsOfRest(Bounds whole, RoofShape roof)
        {
            if (roof == null)
            {
                return (whole.min.y, whole.max.y);
            }

            List<float> heights = _cut.Parts.SelectMany(part => part.Polygon.Points.Select(corner =>
                part.ModelHeight + RoofSurface.HeightAt(roof, corner - part.ModelOffset))).ToList();
            return (heights.Min() - RoofThickness, heights.Max());
        }
    }
}
