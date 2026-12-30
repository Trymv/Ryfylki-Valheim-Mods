using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The places of the grid that pieces can snap to.</summary>
    public enum GridPoints
    {
        None,
        Crossings,
        LineMiddles,
        SquareMiddles
    }

    /// <summary>A grid of squares seen from above, turned around the middle of the world. Points in the grid are in metres along its lines.</summary>
    public sealed class GridSnapping
    {
        private static readonly Dictionary<GridPoints, Vector2[]> PlacesInSquare = new Dictionary<GridPoints, Vector2[]>
        {
            [GridPoints.None] = new Vector2[0],
            [GridPoints.Crossings] = new[] { Vector2.zero },
            [GridPoints.LineMiddles] = new[] { new Vector2(0.5f, 0f), new Vector2(0f, 0.5f) },
            [GridPoints.SquareMiddles] = new[] { new Vector2(0.5f, 0.5f) }
        };

        private readonly float _size;

        // The middle of the world can be 10 km away, where a float would be wrong by millimetres.
        private readonly double _sine;
        private readonly double _cosine;

        /// <param name="size">Metres between two lines.</param>
        /// <param name="degrees">Clockwise seen from above, like the rotation of pieces in the game.</param>
        public GridSnapping(float size, float degrees)
        {
            _size = size;
            _sine = Math.Sin(degrees * Math.PI / 180.0);
            _cosine = Math.Cos(degrees * Math.PI / 180.0);
        }

        /// <summary>The points of one square of the grid, as shares of its size.</summary>
        public static IReadOnlyList<Vector2> PlacesOf(GridPoints kind) => PlacesInSquare[kind];

        public Vector2 ToGrid(Vector2 world)
        {
            return new Vector2((float)((world.x * _cosine) - (world.y * _sine)), (float)((world.x * _sine) + (world.y * _cosine)));
        }

        public Vector2 ToWorld(Vector2 grid)
        {
            return new Vector2((float)((grid.x * _cosine) + (grid.y * _sine)), (float)((grid.y * _cosine) - (grid.x * _sine)));
        }

        /// <summary>
        /// How far a piece must move, so that one of its points lies on a point of the grid. Uses the point that is
        /// closest to such a place already.
        /// </summary>
        public Vector2 OffsetToGrid(IEnumerable<Vector2> points, GridPoints kind)
        {
            Vector2 offsetInGrid = points.Select(ToGrid)
                .SelectMany(point => PlacesOf(kind).Select(place => Closest(point, place) - point))
                .OrderBy(offset => offset.sqrMagnitude)
                .FirstOrDefault();
            return ToWorld(offsetInGrid);
        }

        private Vector2 Closest(Vector2 point, Vector2 place)
        {
            return (new Vector2(Mathf.Round((point.x / _size) - place.x), Mathf.Round((point.y / _size) - place.y)) + place) * _size;
        }
    }
}
