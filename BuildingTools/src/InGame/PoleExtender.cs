using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans poles from the held piece down to the first thing below it.</summary>
    internal static class PoleExtender
    {
        private const float LongestFall = 200f;
        private const float RayStart = 0.05f;
        private const float ShortestGap = 0.05f;
        private const float LargestDistanceToCarriedPiece = 0.4f;
        private const float SmallestUndersideTilt = -0.3f;
        private const float DepthInGround = 0.1f;
        private const float SameAxisTolerance = 0.2f;
        private const float SameHeightTolerance = 0.2f;

        public static BuildPlan Plan(FillRequest request)
        {
            PoleShape pole = request.HeldShape.Pole;
            Quaternion rotation = Quaternion.Euler(0f, request.HeldPiece.eulerAngles.y, 0f);
            Vector3 axis = request.HeldPiece.position + (rotation * new Vector3(pole.Axis.x, 0f, pole.Axis.y));
            return PlanColumn(pole, new Vector3(axis.x, FindTop(request, pole), axis.z), rotation);
        }

        /// <summary>Poles from the held piece up to the first thing above it.</summary>
        public static BuildPlan PlanUp(FillRequest request)
        {
            const float DepthBelowCeiling = 0.03f;
            PoleShape pole = request.HeldShape.Pole;
            Quaternion rotation = Quaternion.Euler(0f, request.HeldPiece.eulerAngles.y, 0f);
            Vector3 axis = request.HeldPiece.position + (rotation * new Vector3(pole.Axis.x, 0f, pole.Axis.y));
            RaycastHit? ceiling = Aim.CeilingAbove(new Vector3(axis.x, FindTop(request, pole) - (pole.Length * 0.5f), axis.z));
            return ceiling.HasValue
                ? PlanColumn(pole, new Vector3(axis.x, ceiling.Value.point.y - DepthBelowCeiling, axis.z), rotation)
                : BuildPlan.Refused("There is no floor or roof above this pole.");
        }

        /// <summary>One column of poles from its top down to the first thing below.</summary>
        public static BuildPlan PlanColumn(PoleShape pole, Vector3 columnTop, Quaternion rotation)
        {
            float top = TopBelowExistingPoles(columnTop, columnTop.y);
            RaycastHit? below = FindBelow(new Vector3(columnTop.x, top, columnTop.z));
            if (!below.HasValue)
            {
                return BuildPlan.Refused("There is nothing below this pole.");
            }

            // On the ground the last pole goes a bit into the earth, like the game's own poles on a slope.
            bool isOnPiece = below.Value.collider.GetComponentInParent<Piece>() != null;
            float gap = top - below.Value.point.y;
            if (gap < ShortestGap)
            {
                return BuildPlan.Refused("This pole already reaches down.");
            }

            float length = isOnPiece ? gap : gap + DepthInGround;
            int count = Mathf.Max(1, Mathf.CeilToInt((length - ShortestGap) / pole.Length));
            if (count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value)
            {
                return BuildPlan.Refused(BuildPlan.TooLargeMessage());
            }

            float lowest = isOnPiece ? below.Value.point.y : top - (count * pole.Length);
            return CreatePlan(pole, new Vector3(columnTop.x, top, columnTop.z), rotation, lowest, count);
        }

        private static BuildPlan CreatePlan(PoleShape pole, Vector3 top, Quaternion rotation, float lowest, int count)
        {
            List<PlannedPiece> pieces = new List<PlannedPiece>();
            List<PreviewFace> faces = new List<PreviewFace>();
            Vector3 halfWidth = rotation * Vector3.right * (pole.Width * 0.5f);
            for (int i = 0; i < count; i++)
            {
                float pieceTop = top.y - (i * pole.Length);
                float pieceBottom = i == count - 1 ? Mathf.Max(lowest, pieceTop - pole.Length) : pieceTop - pole.Length;
                pieces.Add(CreatePiece(pole, new Vector3(top.x, pieceTop, top.z), pieceBottom, rotation));
                Vector3 foot = new Vector3(top.x, pieceBottom, top.z);
                faces.AddRange(PreviewFaces.ForWall(foot - halfWidth, foot + halfWidth, pole.Width, pieceTop - pieceBottom));
            }

            return BuildPlan.Ready(pieces, faces);
        }

        private static PlannedPiece CreatePiece(PoleShape pole, Vector3 top, float bottom, Quaternion rotation)
        {
            float length = top.y - bottom;
            Vector3 middleOfModel = new Vector3(pole.Axis.x, pole.Middle, pole.Axis.y);
            Vector3 position = new Vector3(top.x, bottom + (length * 0.5f), top.z) - (rotation * middleOfModel);
            bool isWhole = length > pole.Length - 0.01f;
            return new PlannedPiece(position, rotation, isWhole ? null : new[] { UpperPart(pole, length) }, CutView.Side);
        }

        /// <summary>Seen from the side: x is the height, and the lower end is cut off.</summary>
        private static TilePart UpperPart(PoleShape pole, float length)
        {
            float bottom = pole.Middle - (length * 0.5f);
            float top = pole.Middle + (length * 0.5f);
            float near = pole.Axis.y - pole.Width;
            float far = pole.Axis.y + pole.Width;
            ConvexPolygon polygon = new ConvexPolygon(
                new[] { new Vector2(bottom, near), new Vector2(top, near), new Vector2(top, far), new Vector2(bottom, far) },
                new[] { EdgeKind.TileBorder, EdgeKind.TileBorder, EdgeKind.TileBorder, EdgeKind.RoomBoundary });
            return new TilePart(polygon, new Vector2((length - pole.Length) * 0.5f, 0f));
        }

        /// <summary>
        /// Looking up at a floor, the game may hold the pole above it. The pole should hang below it then.
        /// </summary>
        private static float FindTop(FillRequest request, PoleShape pole)
        {
            float top = request.HeldPiece.position.y + pole.Top;
            Transform camera = GameCamera.instance.transform;
            bool isLookingAtUnderside = Physics.Raycast(
                    camera.position, camera.forward, out RaycastHit hit, 50f, Aim.SolidLayers, QueryTriggerInteraction.Ignore)
                && hit.normal.y < SmallestUndersideTilt;
            bool isAboveUnderside = isLookingAtUnderside && request.HeldPiece.position.y + pole.Middle > hit.point.y;
            return isAboveUnderside ? top - pole.Length : top;
        }

        private static float TopBelowExistingPoles(Vector3 axis, float top)
        {
            List<(float Bottom, float Top)> poles = FindPolesOnAxis(axis, top);
            float lowestTop = top;
            foreach ((float poleBottom, float poleTop) in poles.OrderByDescending(pole => pole.Top))
            {
                bool continuesPole = Mathf.Abs(poleTop - lowestTop) < SameHeightTolerance && poleBottom < lowestTop;
                lowestTop = continuesPole ? poleBottom : lowestTop;
            }

            return lowestTop;
        }

        private static List<(float Bottom, float Top)> FindPolesOnAxis(Vector3 axis, float top)
        {
            List<Piece> pieces = new List<Piece>();
            Piece.GetAllPiecesInRadius(new Vector3(axis.x, top, axis.z), LongestFall, pieces);
            return pieces
                .Where(piece => Mathf.Abs(piece.transform.position.x - axis.x) < 1f
                    && Mathf.Abs(piece.transform.position.z - axis.z) < 1f
                    && piece.transform.up.y > 0.99f)
                .Select(piece => (Piece: piece, PieceShapeCatalog.ShapeOf(piece.gameObject).Pole))
                .Where(standing => standing.Pole != null && IsOnAxis(standing.Piece, standing.Pole, axis))
                .Select(standing => HeightsOf(standing.Piece, standing.Pole))
                .ToList();
        }

        private static bool IsOnAxis(Piece piece, PoleShape pole, Vector3 axis)
        {
            Vector3 position = piece.transform.TransformPoint(new Vector3(pole.Axis.x, 0f, pole.Axis.y));
            return Vector2.Distance(PieceShapeSource.SeenFromAbove(position), PieceShapeSource.SeenFromAbove(axis)) < SameAxisTolerance;
        }

        private static (float Bottom, float Top) HeightsOf(Piece piece, PoleShape pole)
        {
            float height = piece.transform.position.y;
            CutPiece cutPiece = piece.GetComponent<CutPiece>();
            if (cutPiece == null)
            {
                return (height + pole.Bottom, height + pole.Top);
            }

            List<float> cutHeights = cutPiece.Parts.SelectMany(part => part.Polygon.Points).Select(point => point.x).ToList();
            return (height + cutHeights.Min(), height + cutHeights.Max());
        }

        private static RaycastHit? FindBelow(Vector3 top)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                top + (Vector3.down * RayStart), Vector3.down, LongestFall, Aim.SolidLayers, QueryTriggerInteraction.Ignore);
            return hits
                .Where(hit => !IsCarriedPiece(hit, top.y))
                .OrderBy(hit => hit.distance)
                .Select(hit => (RaycastHit?)hit)
                .FirstOrDefault();
        }

        /// <summary>A sloping roof or thick beam can reach a bit below the top of the pole that carries it.</summary>
        private static bool IsCarriedPiece(RaycastHit hit, float top)
        {
            Piece piece = hit.collider.GetComponentInParent<Piece>();
            return piece != null
                && top - hit.point.y < LargestDistanceToCarriedPiece
                && piece.transform.position.y > top - LargestDistanceToCarriedPiece;
        }
    }
}
