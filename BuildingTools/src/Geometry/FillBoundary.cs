using System;
using System.Collections.Generic;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>What stands at one small spot, between the ground and the height that it should be filled to.</summary>
    public enum FillSpotKind
    {
        Open,

        /// <summary>Free, but so close to something built that there may be a wall between this spot and the next.</summary>
        BesideBuilding,

        /// <summary>Inside something built, so that ground here cannot be seen.</summary>
        InsideBuilding
    }

    public readonly struct FillSpot
    {
        public FillSpot(FillSpotKind kind, float ceiling = float.PositiveInfinity, bool canDigBelow = false)
        {
            Kind = kind;
            Ceiling = ceiling;
            CanDigBelow = canDigBelow;
        }

        public FillSpotKind Kind { get; }

        /// <summary>The ground would come through a floor when it gets higher than this.</summary>
        public float Ceiling { get; }

        /// <summary>A floor hides the ground here, and does not fall when the ground sinks.</summary>
        public bool CanDigBelow { get; }

        public bool IsUnderFloor => Kind == FillSpotKind.InsideBuilding && !float.IsPositiveInfinity(Ceiling);
    }

    /// <summary>What the ground may do at each spot.</summary>
    public sealed class FillArea
    {
        public FillArea(FillSpot[,] spots, float[,] limits, int spotsPerMetre)
        {
            SpotsPerMetre = spotsPerMetre;
            Spots = spots;
            Limits = limits;
        }

        public int SpotsPerMetre { get; }

        public FillSpot[,] Spots { get; }

        /// <summary>The highest allowed ground: a height, FillBoundary.Protected, or infinity where it does not matter.</summary>
        public float[,] Limits { get; }

        /// <summary>Free outside the area.</summary>
        public FillSpot SpotAt(int x, int y)
        {
            bool isInside = x >= 0 && y >= 0 && x < Spots.GetLength(0) && y < Spots.GetLength(1);
            return isInside ? Spots[x, y] : new FillSpot(FillSpotKind.Open);
        }

        /// <summary>Also counts one spot into the walls, or a hole could show between the wall and the first spot beside it.</summary>
        public bool IsVisible(int x, int y)
        {
            bool isVisible = false;
            for (int nearX = Math.Max(0, x - 1); nearX <= Math.Min(Spots.GetLength(0) - 1, x + 1); nearX++)
            {
                for (int nearY = Math.Max(0, y - 1); nearY <= Math.Min(Spots.GetLength(1) - 1, y + 1); nearY++)
                {
                    isVisible |= Spots[nearX, nearY].Kind != FillSpotKind.InsideBuilding;
                }
            }

            return isVisible;
        }
    }

    /// <summary>
    /// Finds out how high the ground may become at each spot. Earth is poured out at one spot and spreads until walls
    /// stop it. The ground must not change where it does not come, such as inside a house.
    /// </summary>
    public sealed class FillBoundary
    {
        /// <summary>The ground may not become higher than it is.</summary>
        public const float Protected = float.NegativeInfinity;

        private static readonly (int X, int Y)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        private static readonly (int X, int Y)[] Neighbours = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        private readonly FillSpot[,] _spots;
        private readonly Func<(int X, int Y), (int X, int Y), bool> _isClearBetween;
        private readonly bool[,] _isReached;

        /// <param name="isClearBetween">Whether nothing built stands between two spots next to each other.</param>
        public FillBoundary(FillSpot[,] spots, Func<(int X, int Y), (int X, int Y), bool> isClearBetween)
        {
            _spots = spots;
            _isClearBetween = isClearBetween;
            _isReached = new bool[spots.GetLength(0), spots.GetLength(1)];
        }

        /// <summary>
        /// The spots along a wall belong to the side that can be reached without crossing it. Twice, because those in
        /// a corner only have other spots along walls around them. In steps, because it asks the game about many walls.
        /// </summary>
        public IEnumerable<object> SpreadInSteps((int X, int Y) start)
        {
            SpreadFrom(start);
            for (int round = 0; round < 2; round++)
            {
                List<(int X, int Y)> found = new List<(int X, int Y)>();
                foreach ((int X, int Y) spot in AllSpots().FindAll(IsWaitingBesideWall))
                {
                    if (IsReachableAlongWall(spot))
                    {
                        found.Add(spot);
                    }

                    yield return null;
                }

                found.ForEach(spot => _isReached[spot.X, spot.Y] = true);
            }
        }

        /// <summary>Call this after the last step.</summary>
        public FillArea FindArea(int spotsPerMetre) => new FillArea(_spots, WidenedLimits(), spotsPerMetre);

        private void SpreadFrom((int X, int Y) start)
        {
            Queue<(int X, int Y)> waiting = new Queue<(int X, int Y)>();
            TryReach(start, waiting);
            while (waiting.Count > 0)
            {
                (int x, int y) = waiting.Dequeue();
                foreach ((int stepX, int stepY) in Sides)
                {
                    TryReach((x + stepX, y + stepY), waiting);
                }
            }
        }

        private void TryReach((int X, int Y) spot, Queue<(int X, int Y)> waiting)
        {
            if (Exists(spot) && !_isReached[spot.X, spot.Y] && _spots[spot.X, spot.Y].Kind == FillSpotKind.Open)
            {
                _isReached[spot.X, spot.Y] = true;
                waiting.Enqueue(spot);
            }
        }

        private bool IsWaitingBesideWall((int X, int Y) spot) => _spots[spot.X, spot.Y].Kind == FillSpotKind.BesideBuilding && !_isReached[spot.X, spot.Y];

        private bool IsReachableAlongWall((int X, int Y) spot)
        {
            return Array.Exists(Neighbours, step => IsReachedAndClear(spot, (spot.X + step.X, spot.Y + step.Y)));
        }

        private bool IsReachedAndClear((int X, int Y) spot, (int X, int Y) neighbour)
        {
            return Exists(neighbour) && _isReached[neighbour.X, neighbour.Y] && _isClearBetween(spot, neighbour);
        }

        /// <summary>Also counts one spot into the walls, or the ground could show between the wall and the first spot behind it.</summary>
        private float[,] WidenedLimits()
        {
            float[,] limits = new float[_spots.GetLength(0), _spots.GetLength(1)];
            foreach ((int x, int y) in AllSpots())
            {
                float limit = LimitAt((x, y));
                foreach ((int stepX, int stepY) in Neighbours)
                {
                    (int X, int Y) neighbour = (x + stepX, y + stepY);
                    limit = Exists(neighbour) ? Math.Min(limit, LimitAt(neighbour)) : limit;
                }

                limits[x, y] = limit;
            }

            return limits;
        }

        private float LimitAt((int X, int Y) spot)
        {
            FillSpot content = _spots[spot.X, spot.Y];
            if (content.Kind == FillSpotKind.InsideBuilding)
            {
                return content.Ceiling;
            }

            return _isReached[spot.X, spot.Y] ? float.PositiveInfinity : Protected;
        }

        private bool Exists((int X, int Y) spot) => spot.X >= 0 && spot.Y >= 0 && spot.X < _spots.GetLength(0) && spot.Y < _spots.GetLength(1);

        private List<(int X, int Y)> AllSpots()
        {
            List<(int X, int Y)> spots = new List<(int X, int Y)>(_spots.Length);
            for (int x = 0; x < _spots.GetLength(0); x++)
            {
                for (int y = 0; y < _spots.GetLength(1); y++)
                {
                    spots.Add((x, y));
                }
            }

            return spots;
        }
    }
}
