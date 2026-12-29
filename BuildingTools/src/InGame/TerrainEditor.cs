using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Changes the ground within a shape. The game itself can only do that for circles of fixed sizes.</summary>
    internal static class TerrainEditor
    {
        // The points of the ground are one metre apart. Those exactly on the edge should count.
        private const float EdgeTolerance = 1.001f;
        private const float SmallestStep = 0.01f;

        /// <summary>How far outside the shape Fill lowers the ground under a floor, in metres.</summary>
        public const float FillMargin = 2f;

        /// <summary>The cubic metres that would be added or removed, and whether the limit of the game stops it.</summary>
        /// <param name="fill">The plan from WallFill. Null for the other tools.</param>
        public static (float Volume, bool IsLimited) MeasureFlattening(
            BrushShape shape, float targetHeight, HoeToolKind kind, IReadOnlyDictionary<(int X, int Y), float> fill)
        {
            float volume = 0f;
            bool isLimited = false;
            Vector3 centre = new Vector3(shape.Centre.x, targetHeight, shape.Centre.y);
            foreach (TerrainZone zone in TerrainZone.FindForReading(centre, shape.Reach + 1f))
            {
                foreach ((int x, int y) in PointsWithin(zone, shape, shape.Radius))
                {
                    float wanted = WantedStep(zone, x, y, shape, targetHeight, kind, fill);
                    float change = zone.ChangeAt(x, y);
                    float possible = Mathf.Clamp(change + wanted, -TerrainLimit.Largest, TerrainLimit.Largest) - change;
                    isLimited |= Mathf.Abs(wanted - possible) > SmallestStep;

                    // Digging below a floor costs nothing.
                    possible = kind == HoeToolKind.FillToWalls ? Mathf.Max(0f, possible) : possible;

                    // The last row belongs to the next zone too, and should only be paid for once.
                    bool isShared = x == zone.PointsPerSide - 1 || y == zone.PointsPerSide - 1;
                    volume += isShared ? 0f : Mathf.Abs(possible);
                }
            }

            return (volume, isLimited);
        }

        public static void Flatten(IEnumerable<TerrainZone> zones, BrushShape shape, float targetHeight, HoeToolKind kind)
        {
            // Found before anything changes, because it depends on the ground around too.
            IReadOnlyDictionary<(int X, int Y), float> fill = kind == HoeToolKind.FillToWalls ? WallFill.Plan(shape, targetHeight) : null;
            foreach (TerrainZone zone in zones)
            {
                IEnumerable<(int X, int Y)> points = fill == null
                    ? PointsWithin(zone, shape, shape.Radius)
                    : PointsAround(zone, shape.Centre, shape.Reach + FillMargin);
                foreach ((int x, int y) in points)
                {
                    float step = WantedStep(zone, x, y, shape, targetHeight, kind, fill);
                    if (step != 0f)
                    {
                        zone.SetChange(x, y, zone.ChangeAt(x, y) + step);
                    }
                }

                if (fill != null)
                {
                    PaintFilled(zone, shape, fill);
                }
            }

        }

        /// <summary>Makes dirt of every square metre with a corner that was raised.</summary>
        private static void PaintFilled(TerrainZone zone, BrushShape shape, IReadOnlyDictionary<(int X, int Y), float> fill)
        {
            HashSet<(int X, int Y)> raised = new HashSet<(int X, int Y)>(PointsAround(zone, shape.Centre, shape.Reach + 1f)
                .Where(point => fill.TryGetValue(WallFill.KeyOf(zone.PointAt(point.X, point.Y)), out float height) && height > zone.HeightAt(point.X, point.Y))
                .Select(point => WallFill.KeyOf(zone.PointAt(point.X, point.Y))));
            foreach ((int x, int y) in PointsAround(zone, shape.Centre, shape.Reach + 1f))
            {
                (int pointX, int pointY) = WallFill.KeyOf(zone.PointAt(x, y));
                bool isFilled = raised.Contains((pointX, pointY)) || raised.Contains((pointX + 1, pointY))
                    || raised.Contains((pointX, pointY + 1)) || raised.Contains((pointX + 1, pointY + 1));
                if (isFilled)
                {
                    zone.Paint(x, y, Heightmap.m_paintMaskDirt, 1f);
                }
            }
        }

        /// <summary>Does the same as the game does for a circle, but within any shape.</summary>
        public static void Apply(IReadOnlyList<TerrainZone> zones, BrushShape shape, Vector3 position, TerrainOp.Settings settings, bool isKeepingRoad)
        {
            float levelHeight = position.y + settings.m_levelOffset;

            // From all zones, because a road can lie right beside the border between two of them.
            HashSet<(int X, int Y)> road = isKeepingRoad ? FindRoad(zones, shape) : new HashSet<(int X, int Y)>();
            if (settings.m_raise)
            {
                Raise(zones, shape, position.y, settings);
            }

            foreach (TerrainZone zone in zones)
            {
                if (settings.m_level)
                {
                    ForEachPoint(zone, shape, settings.m_levelRadius, (x, y, _) =>
                        zone.SetChange(x, y, zone.ChangeAt(x, y) + levelHeight + RiseAt(zone, shape, x, y) - zone.HeightAt(x, y)));
                }

                if (settings.m_smooth)
                {
                    ForEachPoint(zone, shape, settings.m_smoothRadius, (x, y, share) =>
                    {
                        if (!PavedGround.IsCornerOfAny(road, WallFill.KeyOf(zone.PointAt(x, y))))
                        {
                            zone.Smooth(x, y, (levelHeight + RiseAt(zone, shape, x, y) - zone.HeightAt(x, y)) * (1f - Mathf.Pow(Mathf.Clamp01(share), settings.m_smoothPower)));
                        }
                    });
                }

                if (settings.m_paintCleared)
                {
                    Paint(zone, shape, position.y, settings, isKeepingRoad);
                }
            }
        }

        private static HashSet<(int X, int Y)> FindRoad(IEnumerable<TerrainZone> zones, BrushShape shape)
        {
            return new HashSet<(int X, int Y)>(zones.SelectMany(zone => PointsAround(zone, shape.Centre, shape.Reach + 1f)
                .Where(point => PavedGround.IsRoad(zone.PaintAt(point.X, point.Y)))
                .Select(point => WallFill.KeyOf(zone.PointAt(point.X, point.Y)))));
        }

        private static float RiseAt(TerrainZone zone, BrushShape shape, int x, int y) => shape.RiseAt(zone.PointAt(x, y));

        private static float WantedStep(TerrainZone zone, int x, int y, BrushShape shape, float targetHeight, HoeToolKind kind,
            IReadOnlyDictionary<(int X, int Y), float> fill)
        {
            float current = zone.HeightAt(x, y);
            float height = targetHeight + RiseAt(zone, shape, x, y);
            if (fill != null)
            {
                height = fill.TryGetValue(WallFill.KeyOf(zone.PointAt(x, y)), out float filled) ? filled : current;
            }

            float step = height - current;
            bool isRaised = step > SmallestStep && kind != HoeToolKind.FlattenByDigging;
            bool isLowered = step < -SmallestStep && kind != HoeToolKind.FlattenWithStone;
            return isRaised || isLowered ? step : 0f;
        }

        /// <summary>All zones together, because the points at the border belong to both.</summary>
        private static void Raise(IReadOnlyList<TerrainZone> zones, BrushShape shape, float height, TerrainOp.Settings settings)
        {
            float reach = shape.Reach + 1f;
            Dictionary<(int X, int Y), float> before = new Dictionary<(int X, int Y), float>();
            foreach (TerrainZone zone in zones)
            {
                foreach ((int x, int y) in PointsAround(zone, shape.Centre, reach))
                {
                    before[WallFill.KeyOf(zone.PointAt(x, y))] = zone.HeightAt(x, y);
                }
            }

            Dictionary<(int X, int Y), float> raised = GroundRaise.Plan(before, shape, settings.m_raiseRadius, height, settings.m_raiseDelta);
            foreach (TerrainZone zone in zones)
            {
                foreach ((int x, int y) in PointsAround(zone, shape.Centre, reach).Where(point => raised.ContainsKey(WallFill.KeyOf(zone.PointAt(point.X, point.Y)))))
                {
                    zone.SetChange(x, y, zone.ChangeAt(x, y) + raised[WallFill.KeyOf(zone.PointAt(x, y))] - zone.HeightAt(x, y));
                }
            }
        }

        private static void Paint(TerrainZone zone, BrushShape shape, float height, TerrainOp.Settings settings, bool isKeepingRoad)
        {
            Color color = ColorOf(settings.m_paintType);
            bool isChangingSnow = settings.m_paintType == TerrainModifier.PaintType.Cultivate && WorldGenerator.IsDeepnorth(shape.Centre.x, shape.Centre.y);
            for (int y = 0; y < zone.PointsPerSide; y++)
            {
                for (int x = 0; x < zone.PointsPerSide; x++)
                {
                    float share = shape.ShareAt(zone.PaintPointAt(x, y), settings.m_paintRadius);
                    bool isTooHigh = settings.m_paintHeightCheck && zone.HeightAt(x, y) > height + RiseAt(zone, shape, x, y);
                    if (share < 1f && !isTooHigh)
                    {
                        Color ground = zone.PaintAt(x, y);
                        float strength = StrengthAt(share, settings) * (isKeepingRoad && isChangingSnow ? 1f - PavedGround.ShareOf(ground) : 1f);
                        PaintPoint(zone, x, y, isKeepingRoad ? PavedGround.PaintBeside(ground, color) : color, strength, isChangingSnow);
                    }
                }
            }
        }

        private static void PaintPoint(TerrainZone zone, int x, int y, Color color, float strength, bool isChangingSnow)
        {
            if (isChangingSnow)
            {
                zone.ChangeSnow(x, y, strength);
            }
            else
            {
                zone.Paint(x, y, color, strength);
            }
        }

        private static float StrengthAt(float share, TerrainOp.Settings settings)
        {
            bool hasCurve = settings.m_paintCurve != null && settings.m_paintCurve.length > 0;
            float strength = hasCurve ? settings.m_paintCurve.Evaluate(share) : Mathf.Pow(1f - share, settings.m_paintExp);
            return strength * settings.m_paintStrength;
        }

        private static Color ColorOf(TerrainModifier.PaintType type)
        {
            switch (type)
            {
                case TerrainModifier.PaintType.Cultivate:
                    return Heightmap.m_paintMaskCultivated;
                case TerrainModifier.PaintType.Paved:
                    return Heightmap.m_paintMaskPaved;
                case TerrainModifier.PaintType.Reset:
                    return Heightmap.m_paintMaskNothing;
                case TerrainModifier.PaintType.ClearVegetation:
                    return Heightmap.m_paintMaskClearVegetation;
                case TerrainModifier.PaintType.DeepSnow:
                    return Heightmap.m_paintMaskDeepSnow;
                default:
                    return Heightmap.m_paintMaskDirt;
            }
        }

        private static void ForEachPoint(TerrainZone zone, BrushShape shape, float radius, Action<int, int, float> change)
        {
            foreach ((int x, int y) in PointsWithin(zone, shape, radius))
            {
                change(x, y, shape.ShareAt(zone.PointAt(x, y), radius));
            }
        }

        public static IEnumerable<(int X, int Y)> PointsWithin(TerrainZone zone, BrushShape shape, float radius)
        {
            // Only looks at the points around the shape, because the preview does this many times per second.
            return PointsAround(zone, shape.Centre, radius * Mathf.Sqrt(2f) * EdgeTolerance)
                .Where(point => shape.ShareAt(zone.PointAt(point.X, point.Y), radius) <= EdgeTolerance);
        }

        /// <summary>All points of the zone in a square around a place.</summary>
        public static IEnumerable<(int X, int Y)> PointsAround(TerrainZone zone, Vector2 centre, float reach)
        {
            Vector2 first = zone.PointAt(0, 0);
            float spacing = zone.PointAt(1, 0).x - first.x;
            return from y in IndexesAround((centre.y - first.y) / spacing, reach / spacing, zone.PointsPerSide)
                   from x in IndexesAround((centre.x - first.x) / spacing, reach / spacing, zone.PointsPerSide)
                   select (X: x, Y: y);
        }

        private static IEnumerable<int> IndexesAround(float middle, float reach, int count)
        {
            int first = Mathf.Max(0, Mathf.FloorToInt(middle - reach));
            int last = Mathf.Min(count - 1, Mathf.CeilToInt(middle + reach));
            return Enumerable.Range(first, Mathf.Max(0, last - first + 1));
        }
    }
}
