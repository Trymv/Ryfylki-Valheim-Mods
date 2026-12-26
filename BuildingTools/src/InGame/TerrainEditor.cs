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

        /// <summary>The cubic metres that would be added or removed, and whether the limit of the game stops it.</summary>
        public static (float Volume, bool IsLimited) MeasureFlattening(BrushShape shape, float targetHeight, HoeToolKind kind)
        {
            float volume = 0f;
            bool isLimited = false;
            Vector3 centre = new Vector3(shape.Centre.x, targetHeight, shape.Centre.y);
            foreach (TerrainZone zone in TerrainZone.FindForReading(centre, shape.Reach + 1f))
            {
                foreach ((int x, int y) in PointsWithin(zone, shape, shape.Radius))
                {
                    float wanted = WantedStep(zone, x, y, targetHeight + RiseAt(zone, shape, x, y), kind);
                    float change = zone.ChangeAt(x, y);
                    float possible = Mathf.Clamp(change + wanted, -TerrainLimit.Largest, TerrainLimit.Largest) - change;
                    isLimited |= Mathf.Abs(wanted - possible) > SmallestStep;

                    // The last row belongs to the next zone too, and should only be paid for once.
                    bool isShared = x == zone.PointsPerSide - 1 || y == zone.PointsPerSide - 1;
                    volume += isShared ? 0f : Mathf.Abs(possible);
                }
            }

            return (volume, isLimited);
        }

        public static void Flatten(IEnumerable<TerrainZone> zones, BrushShape shape, float targetHeight, HoeToolKind kind)
        {
            foreach (TerrainZone zone in zones)
            {
                foreach ((int x, int y) in PointsWithin(zone, shape, shape.Radius))
                {
                    float step = WantedStep(zone, x, y, targetHeight + RiseAt(zone, shape, x, y), kind);
                    if (step != 0f)
                    {
                        zone.SetChange(x, y, zone.ChangeAt(x, y) + step);
                    }
                }
            }
        }

        /// <summary>Does the same as the game does for a circle, but within any shape.</summary>
        public static void Apply(IReadOnlyList<TerrainZone> zones, BrushShape shape, Vector3 position, TerrainOp.Settings settings)
        {
            float levelHeight = position.y + settings.m_levelOffset;
            foreach (TerrainZone zone in zones)
            {
                if (settings.m_level)
                {
                    ForEachPoint(zone, shape, settings.m_levelRadius, (x, y, _) =>
                        zone.SetChange(x, y, zone.ChangeAt(x, y) + levelHeight + RiseAt(zone, shape, x, y) - zone.HeightAt(x, y)));
                }

                if (settings.m_raise)
                {
                    ForEachPoint(zone, shape, settings.m_raiseRadius, (x, y, _) => Raise(zone, x, y, position.y + RiseAt(zone, shape, x, y), settings.m_raiseDelta));
                }

                if (settings.m_smooth)
                {
                    ForEachPoint(zone, shape, settings.m_smoothRadius, (x, y, share) =>
                        zone.Smooth(x, y, (levelHeight + RiseAt(zone, shape, x, y) - zone.HeightAt(x, y)) * (1f - Mathf.Pow(Mathf.Clamp01(share), settings.m_smoothPower))));
                }

                if (settings.m_paintCleared)
                {
                    Paint(zone, shape, position.y, settings);
                }
            }
        }

        private static float RiseAt(TerrainZone zone, BrushShape shape, int x, int y) => shape.RiseAt(zone.PointAt(x, y));

        private static float WantedStep(TerrainZone zone, int x, int y, float targetHeight, HoeToolKind kind)
        {
            float step = targetHeight - zone.HeightAt(x, y);
            bool isWanted = kind == HoeToolKind.FlattenWithStone ? step > SmallestStep : step < -SmallestStep;
            return isWanted ? step : 0f;
        }

        private static void Raise(TerrainZone zone, int x, int y, float height, float delta)
        {
            float current = zone.HeightAt(x, y);
            float wanted = height + delta;
            bool isWanted = delta > 0f ? wanted > current : wanted < current;
            if (isWanted)
            {
                float step = delta > 0f ? Mathf.Min(wanted - current, delta) : wanted - current;
                zone.SetChange(x, y, zone.ChangeAt(x, y) + step);
            }
        }

        private static void Paint(TerrainZone zone, BrushShape shape, float height, TerrainOp.Settings settings)
        {
            Color color = ColorOf(settings.m_paintType);
            for (int y = 0; y < zone.PointsPerSide; y++)
            {
                for (int x = 0; x < zone.PointsPerSide; x++)
                {
                    float share = shape.ShareAt(zone.PaintPointAt(x, y), settings.m_paintRadius);
                    bool isTooHigh = settings.m_paintHeightCheck && zone.HeightAt(x, y) > height + RiseAt(zone, shape, x, y);
                    if (share < 1f && !isTooHigh)
                    {
                        zone.Paint(x, y, color, StrengthAt(share, settings));
                    }
                }
            }
        }

        private static float StrengthAt(float share, TerrainOp.Settings settings)
        {
            bool hasCurve = settings.m_paintCurve != null && settings.m_paintCurve.length > 0;
            float strength = hasCurve ? settings.m_paintCurve.Evaluate(share) : Mathf.Pow(1f - share, settings.m_paintExp);
            return Mathf.Clamp01(strength * settings.m_paintStrength);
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

        private static IEnumerable<(int X, int Y)> PointsWithin(TerrainZone zone, BrushShape shape, float radius)
        {
            // Only looks at the points around the shape, because the preview does this many times per second.
            Vector2 first = zone.PointAt(0, 0);
            float spacing = zone.PointAt(1, 0).x - first.x;
            float reach = radius * Mathf.Sqrt(2f) * EdgeTolerance;
            return from y in IndexesAround((shape.Centre.y - first.y) / spacing, reach / spacing, zone.PointsPerSide)
                   from x in IndexesAround((shape.Centre.x - first.x) / spacing, reach / spacing, zone.PointsPerSide)
                   where shape.ShareAt(zone.PointAt(x, y), radius) <= EdgeTolerance
                   select (x, y);
        }

        private static IEnumerable<int> IndexesAround(float middle, float reach, int count)
        {
            int first = Mathf.Max(0, Mathf.FloorToInt(middle - reach));
            int last = Mathf.Min(count - 1, Mathf.CeilToInt(middle + reach));
            return Enumerable.Range(first, Mathf.Max(0, last - first + 1));
        }
    }
}
