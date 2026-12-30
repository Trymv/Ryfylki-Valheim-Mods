using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class PreviewFaces
    {
        private const float OutlineWidth = 0.06f;
        private const float PieceLineWidth = 0.02f;

        public static IEnumerable<PreviewFace> ForTiles(IEnumerable<PlannedTile> tiles, Func<Vector2, Vector3> toWorld)
        {
            return tiles.SelectMany(tile => tile.Parts).Select(part => new PreviewFace(
                part.Polygon.Points.Select(toWorld).ToList(),
                part.Polygon.EdgeKinds.Select(LineWidthOf).ToList()));
        }

        /// <summary>One thin strip along every wall of the room.</summary>
        public static List<PreviewFace> ForOutline(WalledRoom room, Func<Vector2, Vector3> toWorld)
        {
            return room == null
                ? new List<PreviewFace>()
                : Enumerable.Range(0, room.Boundary.Count)
                    .Select(i => new[] { room.Boundary[i], room.Boundary[(i + 1) % room.Boundary.Count] })
                    .Select(ends => WallLine(toWorld(ends[0]), toWorld(ends[1])))
                    .ToList();
        }

        /// <summary>All sides of a wall piece except the bottom.</summary>
        public static IEnumerable<PreviewFace> ForWall(Vector3 start, Vector3 end, float thickness, float height)
        {
            Vector3 up = Vector3.up * height;
            Vector3 side = Vector3.Cross(Vector3.up, (end - start).normalized) * (thickness * 0.5f);
            PreviewSolid solid = PreviewSolid.Create(new[] { start - side, end - side, end + side, start + side }, up);
            return solid == null
                ? new[] { Outlined(start - side + up, end - side + up, end + side + up, start + side + up) }
                : solid.Faces(PieceLineWidth, true);
        }

        /// <summary>A part of a wall seen from outside. The bottom and the inside are left out.</summary>
        public static IEnumerable<PreviewFace> ForUprightShape(IReadOnlyList<Vector3> outerCorners, Vector3 inward)
        {
            const float FacingDown = -0.5f;
            PreviewSolid solid = PreviewSolid.Create(outerCorners, inward);
            if (solid == null)
            {
                return new[] { Outlined(outerCorners.ToArray()) };
            }

            Vector3 middle = (solid.Smallest + solid.Largest) * 0.5f;
            return solid.Faces(PieceLineWidth, false).Where(face =>
                face.Normal.y * Mathf.Sign(Vector3.Dot(face.Normal, face.Corners[0] - middle)) > FacingDown);
        }

        /// <summary>The same faces, but nothing else in the preview hides them, and they hide nothing.</summary>
        private static IEnumerable<PreviewFace> Loose(IEnumerable<PreviewFace> faces) => faces.Select(face => new PreviewFace(face.Corners, face.LineWidths));

        /// <summary>A simple shape for any piece: the slope of a roof, and otherwise the box around it.</summary>
        public static IEnumerable<PreviewFace> ForPiece(Piece prefab, Vector3 position, Quaternion rotation)
        {
            PieceShape shape = PieceShapeCatalog.ShapeOf(prefab.gameObject);
            RoofShape roof = shape.Roof;
            if (roof != null)
            {
                Rect area = roof.Area;
                Vector2[] corners = new[] { area.min, new Vector2(area.xMax, area.yMin), area.max, new Vector2(area.xMin, area.yMax) };
                return new[]
                {
                    ForSurface(corners.Select(corner =>
                        position + (rotation * new Vector3(corner.x, RoofSurface.HeightAt(roof, corner), corner.y))), 0.1f)
                };
            }

            Bounds bounds = PieceShapeCatalog.BoundsOf(prefab);
            Vector3 middle = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 half = Vector3.right * bounds.extents.x;
            IEnumerable<PreviewFace> faces = ForWall(position + (rotation * (middle - half)), position + (rotation * (middle + half)), bounds.size.z, bounds.size.y);

            // The box around a chair or a stair is mostly empty, so it must not hide what is next to it.
            return shape.CanFill ? faces : Loose(faces);
        }

        /// <summary>A small post that shows which point snaps.</summary>
        public static IEnumerable<PreviewFace> ForMarker(Vector3 point)
        {
            const float Width = 0.16f;
            const float Height = 0.7f;
            Vector3 half = Vector3.right * (Width * 0.5f);
            return Loose(ForWall(point - half, point + half, Width, Height));
        }

        /// <summary>One flat surface, lifted a bit so it is not hidden inside the piece.</summary>
        public static PreviewFace ForSurface(IEnumerable<Vector3> corners, float lift)
        {
            return Outlined(corners.Select(corner => corner + (Vector3.up * lift)).ToArray());
        }

        private static PreviewFace WallLine(Vector3 start, Vector3 end)
        {
            Vector3 side = Vector3.Cross(Vector3.up, (end - start).normalized) * OutlineWidth;
            return Outlined(start - side, end - side, end + side, start + side);
        }

        private static PreviewFace Outlined(params Vector3[] corners)
        {
            return new PreviewFace(corners, corners.Select(_ => PieceLineWidth).ToList());
        }

        private static float LineWidthOf(EdgeKind edgeKind)
        {
            switch (edgeKind)
            {
                case EdgeKind.RoomBoundary:
                case EdgeKind.RoofSeam:
                    return OutlineWidth;
                case EdgeKind.TileBorder:
                    return PieceLineWidth;
                default:
                    return 0f;
            }
        }
    }
}
