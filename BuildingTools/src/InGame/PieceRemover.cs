using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Removes a whole floor, roof or row of walls, whichever the player looks at.</summary>
    internal static class PieceRemover
    {
        public static BuildPlan Plan(FillRequest request)
        {
            Piece target = request.TargetPiece;
            PieceShape shape = target == null ? PieceShape.Other : PieceShapeCatalog.ShapeOf(target.gameObject);
            List<Piece> pieces = FindPieces(request, target, shape);
            if (pieces == null || pieces.Count == 0)
            {
                return BuildPlan.Refused("Look at a wall, roof or floor to remove all of it.");
            }

            List<PreviewFace> faces = pieces.SelectMany(FacesOf).ToList();
            return pieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage(), faces)
                : BuildPlan.Replacing(pieces, new List<PlannedPiece>(), faces);
        }

        private static List<Piece> FindPieces(FillRequest request, Piece target, PieceShape shape)
        {
            if (shape.Floor != null)
            {
                return PieceSwapper.ConnectedFloors(target);
            }

            if (shape.Roof != null)
            {
                return PieceSwapper.ConnectedRoofs(target).ConvertAll(roof => roof.Piece);
            }

            return shape.Wall != null ? WallSwapper.WholeRow(request) : null;
        }

        private static IEnumerable<PreviewFace> FacesOf(Piece piece)
        {
            RoofSurface roof = RoofSurface.Of(piece);
            return roof != null
                ? roof.Outlines.Select(outline => PreviewFaces.ForSurface(outline, 0.2f))
                : PreviewFaces.ForPiece(PieceShapeCatalog.PrefabOf(piece.gameObject) ?? piece, piece.transform.position, piece.transform.rotation);
        }
    }
}
