using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>
    /// Puts veins deep in the ground near players. Only the host does this. The seed of the world decides where, and it also
    /// works in parts of the world that were visited before the mod was installed.
    /// </summary>
    internal static class VeinPlacer
    {
        private const float SecondsBetweenSteps = 1f;
        private const int ZonesAround = 2;
        private const int Attempts = 4;
        private const float DepthAboveVein = 1.5f;
        private const float LargestHeightDifference = 9f;
        private const float LowestGround = 31.5f;

        private const float HalfZone = 32f;

        private const Heightmap.Biome MetalBiomes = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.Mistlands;

        private static readonly string[] s_metals = { VeinPrefabs.Copper, VeinPrefabs.Tin, VeinPrefabs.Iron };
        private static readonly HashSet<Vector2s> s_done = new HashSet<Vector2s>();
        private static readonly List<ZDO> s_found = new List<ZDO>();
        private static readonly int s_marker = VeinPrefabs.Marker.GetStableHashCode();

        private static ZDOMan s_world;
        private static float s_nextStep;

        public static void Update()
        {
            if (Time.time < s_nextStep || !VeinPrefabs.AreReady || ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null || ZNetScene.instance == null)
            {
                return;
            }

            s_nextStep = Time.time + SecondsBetweenSteps;
            if (s_world != ZDOMan.instance)
            {
                s_world = ZDOMan.instance;
                s_done.Clear();
            }

            foreach (Vector2s zone in ZonesNearPlayers().Where(zone => !s_done.Contains(zone) && GameAccess.IsZoneGenerated(ZoneSystem.instance, zone)).ToList())
            {
                s_done.Add(zone);
                CheckZone(zone);
            }
        }

        private static IEnumerable<Vector2s> ZonesNearPlayers()
        {
            IEnumerable<Vector3> places = ZNet.instance.GetPeers().Where(peer => peer.IsReady()).Select(peer => peer.m_refPos);
            if (Player.m_localPlayer != null)
            {
                places = places.Concat(new[] { Player.m_localPlayer.transform.position });
            }

            return places.Select(ZoneSystem.GetZone).Distinct().SelectMany(ZonesAroundOf).Distinct();
        }

        private static IEnumerable<Vector2s> ZonesAroundOf(Vector2s middle)
        {
            IEnumerable<int> steps = Enumerable.Range(-ZonesAround, ZonesAround * 2 + 1);
            return steps.SelectMany(x => steps.Select(y => new Vector2s(middle.x + x, middle.y + y)));
        }

        private static void CheckZone(Vector2s zone)
        {
            const float percent = 100f;
            System.Random dice = VeinDice.Of(ZNet.World.m_seed, zone.x, zone.y);
            if (dice.NextDouble() * percent >= SettlersPlugin.Options.VeinChance.Value || HasMarker(zone))
            {
                return;
            }

            Vector3 middle = ZoneSystem.GetZonePos(zone);
            bool isPlaced = false;
            for (int attempt = 0; attempt < Attempts && !isPlaced; attempt++)
            {
                isPlaced = TryPlace(middle, dice);
            }
        }

        private static bool HasMarker(Vector2s zone)
        {
            s_found.Clear();
            ZDOMan.instance.FindSectorObjects(zone, new SimulationDistance(0, 0), s_found);
            return s_found.Any(data => data.GetPrefab() == s_marker);
        }

        private static bool TryPlace(Vector3 middle, System.Random dice)
        {
            float reach = HalfZone - VeinPrefabs.Radius;
            float x = middle.x + ((float)dice.NextDouble() * 2f - 1f) * reach;
            float z = middle.z + ((float)dice.NextDouble() * 2f - 1f) * reach;
            float turn = (float)dice.NextDouble() * 360f;
            int metal = dice.Next(s_metals.Length);
            string prefab = PrefabFor(WorldGenerator.instance.GetBiome(x, z), metal);
            if (prefab == null || !TryFindDepth(x, z, out float height))
            {
                return false;
            }

            Vector3 place = new Vector3(x, height, z);
            Make(prefab, place, Quaternion.Euler(0f, turn, 0f));
            Make(VeinPrefabs.Marker, place, Quaternion.identity);
            return true;
        }

        private static string PrefabFor(Heightmap.Biome biome, int metal)
        {
            if (biome == Heightmap.Biome.AshLands)
            {
                return VeinPrefabs.Flametal;
            }

            if (biome == Heightmap.Biome.DeepNorth)
            {
                return VeinPrefabs.Gold;
            }

            return (biome & MetalBiomes) != 0 ? s_metals[metal] : null;
        }

        /// <summary>So deep that nothing can be seen, also on a slope. Never below lava, where nobody can dig.</summary>
        private static bool TryFindDepth(float x, float z, out float height)
        {
            const int directions = 8;
            List<Vector3> places = new List<Vector3> { new Vector3(x, 0f, z) };
            for (int i = 0; i < directions; i++)
            {
                float angle = i * Mathf.PI * 2f / directions;
                places.Add(new Vector3(x + Mathf.Cos(angle) * VeinPrefabs.Radius, 0f, z + Mathf.Sin(angle) * VeinPrefabs.Radius));
            }

            List<float> ground = places.Select(place => GroundAt(place.x, place.z)).ToList();
            height = ground.Min() - DepthAboveVein - VeinPrefabs.Top;
            return ground.Min() > LowestGround && ground.Max() - ground.Min() < LargestHeightDifference && !places.Any(place => ZoneSystem.IsLavaPreHeightmap(place));
        }

        /// <summary>The generator does not know where players have dug, and is less exact between two biomes.</summary>
        private static float GroundAt(float x, float z)
        {
            float natural = WorldGenerator.instance.GetHeight(x, z);
            return Heightmap.GetHeight(new Vector3(x, natural, z), out float real) ? Mathf.Min(natural, real) : natural;
        }

        /// <summary>Only the saved data. The game makes the object itself for players that are near.</summary>
        private static void Make(string prefabName, Vector3 place, Quaternion rotation)
        {
            int hash = prefabName.GetStableHashCode();
            GameObject prefab = ZNetScene.instance.GetPrefab(hash);
            if (prefab == null)
            {
                return;
            }

            ZNetView view = prefab.GetComponent<ZNetView>();
            ZDO data = ZDOMan.instance.CreateNewZDO(place, hash);
            data.Persistent = true;
            data.Type = view.m_type;
            data.Distant = view.m_distant;
            data.SetPrefab(hash);
            data.SetRotation(rotation);
        }
    }
}
