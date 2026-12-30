using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Reads the visible shape of doors and windows, because an arched door has the same snap points as a square one.
    /// The prefab is used, where the door is always closed.
    /// </summary>
    internal static class DoorOutlineReader
    {
        private static readonly Dictionary<string, DoorOutline> OutlinesByPrefabName = new Dictionary<string, DoorOutline>();

        /// <summary>x is measured from the origin of the piece in the direction from the start to the end of the shape.</summary>
        public static DoorOutline Read(StandingWall door)
        {
            string prefabName = Utils.GetPrefabName(door.Piece.gameObject);
            if (!OutlinesByPrefabName.TryGetValue(prefabName, out DoorOutline outline))
            {
                Piece prefab = PieceShapeCatalog.PrefabOf(door.Piece.gameObject);
                outline = Create(prefab == null ? door.Piece : prefab, door.Shape);
                OutlinesByPrefabName.Add(prefabName, outline);
                Log(prefabName, outline);
            }

            return outline;
        }

        private static DoorOutline Create(Piece prefab, WallShape shape)
        {
            Vector3 along = (shape.End - shape.Start).normalized;
            List<Vector2> corners = ModelsOf(prefab)
                .SelectMany(filter => CornersOf(MeshReader.Read(filter.sharedMesh, PieceGeometry.ChildToPiece(filter.transform, prefab.transform)), along))
                .ToList();
            return corners.Count >= 3
                ? DoorOutline.Trace(corners)
                : DoorOutline.Rectangle(Rect.MinMaxRect(Vector3.Dot(shape.Start, along), shape.Bottom, Vector3.Dot(shape.End, along), shape.Top));
        }

        private static IEnumerable<MeshFilter> ModelsOf(Piece prefab)
        {
            HashSet<Renderer> farAwayModels = PieceGeometry.FarAwayModels(prefab.gameObject);
            return prefab.GetComponentsInChildren<MeshFilter>(true).Where(filter =>
            {
                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                return filter.sharedMesh != null && renderer != null && renderer.enabled
                    && !farAwayModels.Contains(renderer) && PieceGeometry.IsPartOfNewPiece(filter.transform, prefab);
            });
        }

        private static IEnumerable<Vector2> CornersOf(MeshData model, Vector3 along)
        {
            return model.Submeshes.SelectMany(corners => corners).Select(corner =>
            {
                Vector3 position = model.Vertices[corner].PiecePosition;
                return new Vector2(Vector3.Dot(position, along), position.y);
            });
        }

        private static void Log(string prefabName, DoorOutline outline)
        {
            if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"{prefabName}: door outline from the height {outline.Bottom:0.##}, top {string.Join(" ", outline.Top.Select(point => $"({point.x:0.##} {point.y:0.##})"))}");
            }
        }
    }
}
