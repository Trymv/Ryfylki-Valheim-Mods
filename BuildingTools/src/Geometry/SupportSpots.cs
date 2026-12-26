using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Finds as few places as possible for poles, so that no part of a roof is far from a wall or pole.</summary>
    public static class SupportSpots
    {
        private const float GridStep = 0.5f;

        public static List<Vector2> Find(IReadOnlyList<Vector2> boundary, IEnumerable<Vector2> existingPoles, float reach)
        {
            List<Vector2> points = PointsInside(boundary);
            List<float> distances = points.ConvertAll(point => DistanceToBoundary(boundary, point));
            foreach (Vector2 pole in existingPoles)
            {
                ShortenDistances(points, distances, pole);
            }

            List<Vector2> spots = new List<Vector2>();
            while (points.Count > 0 && distances.Max() > reach)
            {
                // The points are sorted from the middle, so of equally far places the most central one is used.
                int farthest = distances.IndexOf(distances.Max());
                spots.Add(points[farthest]);
                ShortenDistances(points, distances, points[farthest]);
            }

            return spots;
        }

        private static List<Vector2> PointsInside(IReadOnlyList<Vector2> boundary)
        {
            // Measured from the middle, so a symmetrical house gets symmetrical poles.
            Vector2 middle = new Vector2(
                (boundary.Min(point => point.x) + boundary.Max(point => point.x)) * 0.5f,
                (boundary.Min(point => point.y) + boundary.Max(point => point.y)) * 0.5f);
            int columns = Mathf.CeilToInt((boundary.Max(point => point.x) - middle.x) / GridStep);
            int rows = Mathf.CeilToInt((boundary.Max(point => point.y) - middle.y) / GridStep);
            return Enumerable.Range(-columns, (columns * 2) + 1)
                .SelectMany(column => Enumerable.Range(-rows, (rows * 2) + 1).Select(row => new Vector2(column, row)))
                .OrderBy(cell => cell.sqrMagnitude)
                .Select(cell => middle + (cell * GridStep))
                .Where(point => PolygonMath.Contains(boundary, point))
                .ToList();
        }

        private static float DistanceToBoundary(IReadOnlyList<Vector2> boundary, Vector2 point)
        {
            return Enumerable.Range(0, boundary.Count)
                .Min(i => PolygonMath.DistanceToSegment(boundary[i], boundary[(i + 1) % boundary.Count], point));
        }

        private static void ShortenDistances(List<Vector2> points, List<float> distances, Vector2 pole)
        {
            for (int i = 0; i < points.Count; i++)
            {
                distances[i] = Mathf.Min(distances[i], Vector2.Distance(points[i], pole));
            }
        }
    }
}
