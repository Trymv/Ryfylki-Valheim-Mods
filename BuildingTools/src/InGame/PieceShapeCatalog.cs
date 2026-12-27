using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Works out which pieces are walls, floors, roofs and poles, mainly from their snap points, so pieces from
    /// other mods work too. It reads the prefab because an open door would give a different shape.
    /// </summary>
    internal static class PieceShapeCatalog
    {
        private const string SnapPointTag = "snappoint";

        private const Piece.UsageTagFlags NeverPole = Piece.UsageTagFlags.Doors
            | Piece.UsageTagFlags.Furniture
            | Piece.UsageTagFlags.Lighting
            | Piece.UsageTagFlags.Crafting
            | Piece.UsageTagFlags.Storage
            | Piece.UsageTagFlags.Stairs;

        private static readonly Dictionary<string, PieceShape> ShapesByPrefabName = new Dictionary<string, PieceShape>();

        private static readonly Dictionary<Piece, Bounds> BoundsByPrefab = new Dictionary<Piece, Bounds>();

        /// <summary>The box around the solid parts of a piece.</summary>
        public static Bounds BoundsOf(Piece prefab)
        {
            if (!BoundsByPrefab.TryGetValue(prefab, out Bounds bounds))
            {
                bounds = PieceGeometry.SolidBounds(prefab.gameObject) ?? new Bounds(Vector3.zero, Vector3.one * 0.3f);
                BoundsByPrefab.Add(prefab, bounds);
            }

            return bounds;
        }

        public static PieceShape ShapeOf(GameObject pieceObject)
        {
            string prefabName = Utils.GetPrefabName(pieceObject);
            if (!ShapesByPrefabName.TryGetValue(prefabName, out PieceShape shape))
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
                shape = CreateShape(prefab != null ? prefab : pieceObject);
                ShapesByPrefabName.Add(prefabName, shape);
                LogShape(prefabName, shape);
            }

            return shape;
        }

        /// <summary>The piece as it is chosen in the build menu, for a piece that is already built.</summary>
        public static Piece PrefabOf(GameObject pieceObject)
        {
            return ZNetScene.instance.GetPrefab(Utils.GetPrefabName(pieceObject))?.GetComponent<Piece>();
        }

        private static PieceShape CreateShape(GameObject prefab)
        {
            Piece piece = prefab.GetComponent<Piece>();
            if (piece == null)
            {
                return PieceShape.Other;
            }

            PieceShapeSource source = new PieceShapeSource
            {
                SnapPoints = prefab.transform.Cast<Transform>()
                    .Where(child => child.CompareTag(SnapPointTag))
                    .Select(child => child.localPosition)
                    .ToList(),
                SolidBounds = PieceGeometry.SolidBounds(prefab),
                IsTaggedWall = HasUsage(piece, Piece.UsageTagFlags.Wall),
                IsTaggedDoor = HasUsage(piece, Piece.UsageTagFlags.Doors)
            };
            string name = prefab.name.ToLowerInvariant();
            if (HasUsage(piece, Piece.UsageTagFlags.Floor) || name.Contains("floor"))
            {
                return new PieceShape { Floor = FloorShapeReader.Read(source) };
            }

            FloorShape trapdoor = prefab.GetComponent<Door>() == null ? null : FloorShapeReader.Read(source);
            if (trapdoor != null)
            {
                return new PieceShape { Trapdoor = trapdoor };
            }

            // Pointed walls under a roof are tagged or named as roof too, so try the sloping shape first.
            RoofShape roof = HasUsage(piece, Piece.UsageTagFlags.Roof) || name.Contains("roof")
                ? RoofShapeReader.Read(source)
                : null;
            if (roof != null)
            {
                return new PieceShape { Roof = roof };
            }

            PoleShape pole = HasUsage(piece, NeverPole) ? null : PoleShapeReader.Read(source);
            if (pole != null)
            {
                return new PieceShape { Pole = pole };
            }

            bool isNeverWall = HasUsage(piece, Piece.UsageTagFlags.Roof) && !source.IsTaggedWall;
            WallShape wall = isNeverWall ? null : WallShapeReader.Read(source);
            if (wall != null && name.Contains("window"))
            {
                wall.IsWindow = true;
                wall.IsDoor = true;
            }

            return wall == null ? PieceShape.Other : new PieceShape { Wall = wall };
        }

        private static bool HasUsage(Piece piece, Piece.UsageTagFlags usage) => (piece.m_usage & usage) != 0;

        private static void LogShape(string prefabName, PieceShape shape)
        {
            if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"{prefabName}: {Describe(shape)}");
            }
        }

        private static string Describe(PieceShape shape)
        {
            if (shape.Wall != null)
            {
                return $"wall from {shape.Wall.Start} to {shape.Wall.End}, height {shape.Wall.Bottom} to {shape.Wall.Top}, "
                    + $"thickness {shape.Wall.Thickness}, rectangular {shape.Wall.IsRectangular}, door {shape.Wall.IsDoor}";
            }

            if (shape.Floor != null)
            {
                return $"floor covering {shape.Floor.Area}, snap heights {string.Join(" and ", shape.Floor.SnapHeights)}, "
                    + $"solid from {shape.Floor.Bottom} to {shape.Floor.Top}";
            }

            if (shape.Trapdoor != null)
            {
                return $"trapdoor covering {shape.Trapdoor.Area}, solid from {shape.Trapdoor.Bottom} to {shape.Trapdoor.Top}";
            }

            if (shape.Pole != null)
            {
                return $"pole from {shape.Pole.Bottom} to {shape.Pole.Top}, width {shape.Pole.Width}";
            }

            return shape.Roof != null
                ? $"roof covering {shape.Roof.Area}, lower edge {shape.Roof.LowerEdge}, rises {shape.Roof.Steepness} towards {shape.Roof.Uphill}"
                : "not a wall, floor, roof or pole";
        }
    }
}
