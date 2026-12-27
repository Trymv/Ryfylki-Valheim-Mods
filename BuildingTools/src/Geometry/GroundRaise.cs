using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Raises the points of the ground inside a shape. The points are one metre apart, so a small shape can lie between
    /// them, or only hold one that is already high. Something close by is raised then, or the player would see nothing happen.
    /// </summary>
    public static class GroundRaise
    {
        // Points exactly on the edge should count.
        private const float EdgeTolerance = 1.001f;
        private const float SmallestStep = 0.01f;

        /// <param name="before">The height of every point around, by its place in whole metres.</param>
        /// <param name="aimHeight">The height of the ground where the player aims.</param>
        /// <param name="delta">How much a point can rise at once, and how far above the aim it can end.</param>
        /// <returns>The new heights of the points that change.</returns>
        public static Dictionary<(int X, int Y), float> Plan(
            IReadOnlyDictionary<(int X, int Y), float> before, BrushShape shape, float radius, float aimHeight, float delta)
        {
            float StepAt((int X, int Y) point)
            {
                float wanted = aimHeight + shape.RiseAt(new Vector2(point.X, point.Y)) + delta;
                return Mathf.Clamp(wanted - before[point], 0f, delta);
            }

            List<(int X, int Y)> raised = before.Keys
                .Where(point => shape.ShareAt(new Vector2(point.X, point.Y), radius) <= EdgeTolerance && StepAt(point) > SmallestStep)
                .ToList();
            float enough = delta / 2f;
            if (!raised.Exists(point => StepAt(point) >= enough))
            {
                raised.AddRange(CornersAround(shape.Centre)
                    .Where(point => before.ContainsKey(point) && StepAt(point) >= enough)
                    .OrderBy(point => (new Vector2(point.X, point.Y) - shape.Centre).sqrMagnitude)
                    .Take(1));
            }

            return raised.ToDictionary(point => point, point => before[point] + StepAt(point));
        }

        /// <summary>The aim is on the ground between these, so at least one of them is not higher than the aim.</summary>
        private static IEnumerable<(int X, int Y)> CornersAround(Vector2 place)
        {
            int x = Mathf.FloorToInt(place.x);
            int y = Mathf.FloorToInt(place.y);
            return new[] { (x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1) };
        }
    }
}
