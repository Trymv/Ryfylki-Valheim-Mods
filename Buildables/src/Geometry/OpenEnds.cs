using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>Where a vertex was before the folding, and whether it belongs to a folded side.</summary>
    internal readonly struct OldPlace
    {
        public OldPlace(Vector3 position, bool isFolded, Vector2 slideUp, Vector2 slideForward)
        {
            Position = position;
            IsFolded = isFolded;
            SlideUp = slideUp;
            SlideForward = slideForward;
        }

        public Vector3 Position { get; }

        public bool IsFolded { get; }

        /// <summary>How far the texture moves for each metre upwards.</summary>
        public Vector2 SlideUp { get; }

        /// <summary>How far the texture moves for each metre forwards.</summary>
        public Vector2 SlideForward { get; }
    }

    /// <summary>
    /// Closes the narrow openings at both ends of a folded block. Stones are uneven, so the folded sides do not end exactly
    /// where the end of the block was cut.
    /// </summary>
    internal static class OpenEnds
    {
        private const float SmallestArea = 0.0000001f;

        /// <param name="oldPlaces">Where the vertices were before the folding, when the edges of the sides still met.</param>
        public static void Close(SolidMesh mesh, List<OldPlace> oldPlaces)
        {
            Dictionary<Vector3, List<(int From, int To)>> edges = FindOpenEdges(mesh, oldPlaces);

            // The opening starts at the top and ends at the front, where the cut end of the block meets the folded side.
            foreach (Vector3 start in edges.Keys.Where(place => place.y > place.z && IsMeeting(place)).ToList())
            {
                Fill(mesh, oldPlaces, Follow(false, start), Follow(true, start));
            }

            bool IsMeeting(Vector3 place) => EdgesAt(place, true).Count == 1 && EdgesAt(place, false).Count == 1;
            List<(int From, int To)> EdgesAt(Vector3 place, bool isFolded) => edges[place].Where(edge => oldPlaces[edge.From].IsFolded == isFolded).ToList();

            List<(int From, int To)> Follow(bool isFolded, Vector3 start)
            {
                List<(int From, int To)> way = new List<(int From, int To)> { EdgesAt(start, isFolded)[0] };
                Vector3 place = OtherEnd(way[0], start);
                while (!IsMeeting(place) && way.Count < mesh.Vertices.Count)
                {
                    way.Add(EdgesAt(place, isFolded).First(edge => edge != way[way.Count - 1]));
                    place = OtherEnd(way[way.Count - 1], place);
                }

                return way;
            }

            Vector3 OtherEnd((int From, int To) edge, Vector3 place) => oldPlaces[edge.From].Position == place ? oldPlaces[edge.To].Position : oldPlaces[edge.From].Position;
        }

        /// <summary>Edges with a triangle on one side only, found from both of their ends.</summary>
        private static Dictionary<Vector3, List<(int From, int To)>> FindOpenEdges(SolidMesh mesh, List<OldPlace> oldPlaces)
        {
            Dictionary<(Vector3, Vector3), (int From, int To)> all = new Dictionary<(Vector3, Vector3), (int From, int To)>();
            for (int i = 0; i < mesh.Triangles.Count; i++)
            {
                int from = mesh.Triangles[i];
                int to = mesh.Triangles[i % 3 == 2 ? i - 2 : i + 1];
                all[(oldPlaces[from].Position, oldPlaces[to].Position)] = (from, to);
            }

            Dictionary<Vector3, List<(int From, int To)>> open = new Dictionary<Vector3, List<(int From, int To)>>();
            foreach (KeyValuePair<(Vector3, Vector3), (int From, int To)> edge in all.Where(edge => !all.ContainsKey((edge.Key.Item2, edge.Key.Item1))))
            {
                AddEdge(open, edge.Key.Item1, edge.Value);
                AddEdge(open, edge.Key.Item2, edge.Value);
            }

            return open;
        }

        private static void AddEdge(Dictionary<Vector3, List<(int From, int To)>> edges, Vector3 place, (int From, int To) edge)
        {
            if (!edges.TryGetValue(place, out List<(int From, int To)> atPlace))
            {
                atPlace = new List<(int From, int To)>();
                edges.Add(place, atPlace);
            }

            atPlace.Add(edge);
        }

        /// <summary>Fills the space between two lines that start and end at the same points.</summary>
        private static void Fill(
            SolidMesh mesh, List<OldPlace> oldPlaces, List<(int From, int To)> cut, List<(int From, int To)> folded)
        {
            bool isCutAgainstWay = IsAgainstWay(cut);
            List<Vector3> cutLine = LineOf(mesh, cut, isCutAgainstWay);
            List<Vector3> foldedLine = LineOf(mesh, folded, !isCutAgainstWay);
            List<int> cutVertices = cut.Select(edge => isCutAgainstWay ? edge.To : edge.From).ToList();
            cutVertices.Add(isCutAgainstWay ? cut.Last().From : cut.Last().To);
            int onCut = 0;
            int onFolded = 0;
            while (onCut < cutLine.Count - 1 || onFolded < foldedLine.Count - 1)
            {
                bool isCutNext = onFolded == foldedLine.Count - 1
                    || (onCut < cutLine.Count - 1 && Along(cutLine[onCut + 1]) >= Along(foldedLine[onFolded + 1]));
                Vector3 next = isCutNext ? cutLine[onCut + 1] : foldedLine[onFolded + 1];
                Vector3[] corners = isCutAgainstWay
                    ? new[] { cutLine[onCut], next, foldedLine[onFolded] }
                    : new[] { cutLine[onCut], foldedLine[onFolded], next };
                SolidVertex nearest = mesh.Vertices[cutVertices[onCut]];
                OldPlace texture = oldPlaces[cutVertices[onCut]];
                AddTriangle(mesh, corners, nearest, texture, StepProfile.IsWall(nearest.Position) ? texture.SlideForward : texture.SlideUp);
                onCut += isCutNext ? 1 : 0;
                onFolded += isCutNext ? 0 : 1;
            }

            // The edges go round the cut end in one direction, so the first one tells the direction of all.
            bool IsAgainstWay(List<(int From, int To)> way) => way.Count > 1
                ? mesh.Vertices[way[0].From].Position == mesh.Vertices[way[1].To].Position
                : Along(mesh.Vertices[way[0].From].Position) < Along(mesh.Vertices[way[0].To].Position);
        }

        private static List<Vector3> LineOf(SolidMesh mesh, List<(int From, int To)> way, bool isAgainstWay)
        {
            List<Vector3> line = way.Select(edge => mesh.Vertices[isAgainstWay ? edge.To : edge.From].Position).ToList();
            line.Add(mesh.Vertices[isAgainstWay ? way.Last().From : way.Last().To].Position);
            return line;
        }

        /// <summary>Highest at the top of the inner wall, and lowest at the front of the lower step.</summary>
        private static float Along(Vector3 place) => place.y - place.z;

        /// <param name="nearest">On the cut end. Its texture goes on over the triangle, into the part that was cut away.</param>
        private static void AddTriangle(SolidMesh mesh, Vector3[] corners, SolidVertex nearest, OldPlace texture, Vector2 slideInwards)
        {
            Vector3 normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]);
            if (normal.magnitude > SmallestArea)
            {
                nearest.Normal = normal.normalized;
                foreach (Vector3 corner in corners)
                {
                    Vector3 offset = corner - nearest.Position;
                    SolidVertex vertex = nearest;
                    vertex.Position = corner;
                    vertex.Uv += (texture.SlideUp * offset.y) + (texture.SlideForward * offset.z) + (slideInwards * Mathf.Abs(offset.x));
                    mesh.Triangles.Add(mesh.Add(vertex));
                }
            }
        }
    }
}
