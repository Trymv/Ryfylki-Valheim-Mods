using System.Collections.Generic;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>The water in a work area, and the places beside it where a fisherman can stand.</summary>
    internal static class FishingZone
    {
        public const float WaterLevel = 30f;

        /// <summary>For fish, in metres.</summary>
        private const float ShallowestWater = 1f;
        private const int PlacesAlongSide = 12;
        private const float SecondsToRemember = 10f;
        private const int MostRemembered = 50;

        /// <summary>The settler may stand this far outside the area, so that it can be all water.</summary>
        private const float ShoreMargin = 8f;
        private const int PlacesInSearch = 120;
        private const int MostQuestions = 12;
        private const int Directions = 8;

        /// <summary>Higher places are roofs, trees and cliffs.</summary>
        private const float HighestPlace = 4f;
        private const float DryAbove = 0.1f;
        private const float FlattestUp = 0.8f;
        private const float EyeHeight = 1.5f;

        private static readonly float[] s_castDistances = { 4f, 7f };
        private static readonly int s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
        private static readonly Dictionary<AreaRectangle, (Heightmap.Biome Biomes, float Until)> s_known = new Dictionary<AreaRectangle, (Heightmap.Biome Biomes, float Until)>();

        /// <returns>The biomes that the water in the area belongs to. None when there is no water that is deep enough.</returns>
        public static Heightmap.Biome WaterIn(AreaRectangle area)
        {
            if (s_known.TryGetValue(area, out (Heightmap.Biome Biomes, float Until) known) && Time.time < known.Until)
            {
                return known.Biomes;
            }

            if (s_known.Count >= MostRemembered)
            {
                s_known.Clear();
            }

            Heightmap.Biome biomes = Measure(area);
            s_known[area] = (biomes, Time.time + SecondsToRemember);
            return biomes;
        }

        /// <param name="canReach">Asked for a few places only, as this takes time.</param>
        /// <param name="stand">On dry ground or a dock.</param>
        /// <param name="water">Where the hook goes, on the surface.</param>
        public static bool TryFindPlace(AreaRectangle area, System.Func<Vector3, bool> canReach, out Vector3 stand, out Vector3 water)
        {
            AreaRectangle withShore = new AreaRectangle(area.Center, area.Width + ShoreMargin * 2f, area.Length + ShoreMargin * 2f, area.Yaw);
            stand = Vector3.zero;
            water = Vector3.zero;
            bool isFound = false;
            int questions = 0;
            for (int i = 0; i < PlacesInSearch && !isFound && questions < MostQuestions; i++)
            {
                bool isAtWater = TryStandAt(withShore.PointAt(Random.value, Random.value), out stand) && TryFindWater(area, stand, out water);
                questions += isAtWater ? 1 : 0;
                isFound = isAtWater && canReach(stand);
            }

            return isFound;
        }

        private static Heightmap.Biome Measure(AreaRectangle area)
        {
            Heightmap.Biome biomes = Heightmap.Biome.None;
            for (int i = 0; i < PlacesAlongSide * PlacesAlongSide; i++)
            {
                Vector3 point = area.PointAt((i % PlacesAlongSide + 0.5f) / PlacesAlongSide, (i / PlacesAlongSide + 0.5f) / PlacesAlongSide);
                biomes |= IsWater(point) ? WorldGenerator.instance.GetBiome(point.x, point.z) : Heightmap.Biome.None;
            }

            return biomes;
        }

        /// <summary>The generator of the world knows places that are not loaded, but not what players dug.</summary>
        private static bool IsWater(Vector3 point)
        {
            bool isLoaded = ZoneSystem.instance.GetGroundHeight(point, out float height);
            float bottom = isLoaded ? height : WorldGenerator.instance.GetHeight(point.x, point.z);
            return bottom < WaterLevel - ShallowestWater;
        }

        private static bool TryStandAt(Vector3 point, out Vector3 stand)
        {
            const float startHeight = 200f;
            Vector3 start = new Vector3(point.x, WaterLevel + startHeight, point.z);
            bool isSolid = Physics.Raycast(start, Vector3.down, out RaycastHit hit, startHeight, s_solidLayers);
            stand = hit.point;
            return isSolid && hit.normal.y >= FlattestUp && stand.y > WaterLevel + DryAbove && stand.y < WaterLevel + HighestPlace;
        }

        private static bool TryFindWater(AreaRectangle area, Vector3 stand, out Vector3 water)
        {
            float firstDirection = Random.Range(0f, 360f);
            water = Vector3.zero;
            bool isFound = false;
            for (int i = 0; i < Directions * s_castDistances.Length && !isFound; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, firstDirection + i * 360f / Directions, 0f) * Vector3.forward;
                water = stand + direction * s_castDistances[i / Directions];
                water.y = WaterLevel;
                isFound = area.Contains(water) && IsWater(water) && !Physics.Linecast(stand + Vector3.up * EyeHeight, water + Vector3.up * DryAbove, s_solidLayers);
            }

            return isFound;
        }
    }
}
