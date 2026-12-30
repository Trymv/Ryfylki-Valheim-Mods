using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Something that lives or grows outside, and the biomes where it does.</summary>
    internal sealed class WildKind
    {
        public WildKind(string name, GameObject source, GameObject item, Heightmap.Biome biome)
        {
            Name = name;
            Source = source;
            Item = item;
            Biome = biome;
        }

        /// <summary>Saved with the settler.</summary>
        public string Name { get; }

        /// <summary>The plant, animal or fish.</summary>
        public GameObject Source { get; }

        /// <summary>For the picture.</summary>
        public GameObject Item { get; }

        public Heightmap.Biome Biome { get; }
    }

    /// <summary>What can be found in this world, from the lists that the game itself uses to fill it. Also has things of other mods.</summary>
    internal static class WildKinds
    {
        /// <summary>Animals that a settler hunts, and not the monsters.</summary>
        private static readonly HashSet<string> s_animals = new HashSet<string> { "Deer", "Boar", "Neck", "Bjorn", "Wolf", "Lox", "Hare", "Asksvin", "Moose", "Seal" };

        private static ZoneSystem s_world;
        private static List<WildKind> s_plants = new List<WildKind>();
        private static List<WildKind> s_game = new List<WildKind>();
        private static List<WildKind> s_fish = new List<WildKind>();

        /// <summary>By the name of what is picked.</summary>
        public static IReadOnlyList<WildKind> Plants
        {
            get
            {
                Refresh();
                return s_plants;
            }
        }

        public static IReadOnlyList<WildKind> Game
        {
            get
            {
                Refresh();
                return s_game;
            }
        }

        public static IReadOnlyList<WildKind> Fish
        {
            get
            {
                Refresh();
                return s_fish;
            }
        }

        private static void Refresh()
        {
            if (s_world == ZoneSystem.instance)
            {
                return;
            }

            s_world = ZoneSystem.instance;
            s_plants = FindPlants();
            List<SpawnSystem.SpawnData> spawns = FindSpawns();
            s_game = Group(spawns.Where(spawn => s_animals.Contains(spawn.m_prefab.name)), prefab => MainDropOf(prefab));
            s_fish = Group(spawns.Where(spawn => spawn.m_prefab.GetComponent<Fish>() != null), ItemOfFish);
            SettlersPlugin.Log.LogInfo($"To gather: {Names(s_plants)}. To hunt: {Names(s_game)}. To fish: {Names(s_fish)}.");
        }

        public static GameObject ItemOfFish(GameObject fish)
        {
            GameObject caught = fish.GetComponent<Fish>().m_pickupItem;
            return caught != null ? caught : fish;
        }

        private static string Names(IEnumerable<WildKind> kinds) => string.Join(", ", kinds.Select(kind => kind.Name));

        private static List<WildKind> FindPlants()
        {
            HashSet<string> ores = FindOres();
            return s_world.m_vegetation
                .Where(plant => plant.m_enable && plant.m_prefab != null)
                .Select(plant => (Data: plant, Pickable: plant.m_prefab.GetComponent<Pickable>()))
                .Where(plant => plant.Pickable != null && plant.Pickable.m_itemPrefab != null && plant.Pickable.m_itemPrefab.GetComponent<ItemDrop>() != null)
                .GroupBy(plant => plant.Pickable.m_itemPrefab.name)
                .Where(group => !ores.Contains(group.Key))
                .Select(group => new WildKind(group.Key, group.First().Pickable.gameObject, group.First().Pickable.m_itemPrefab, Join(group.Select(plant => plant.Data.m_biome))))
                .OrderBy(kind => ShareSources.TitleOf(kind.Item))
                .ToList();
        }

        /// <summary>Metal is the work of the miner. A windmill has no fuel, so barley stays.</summary>
        private static HashSet<string> FindOres()
        {
            IEnumerable<string> ores = ZNetScene.instance.m_prefabs
                .Where(prefab => prefab != null)
                .Select(prefab => prefab.GetComponent<Smelter>())
                .Where(smelter => smelter != null && smelter.m_fuelItem != null && smelter.m_maxFuel > 0)
                .SelectMany(smelter => smelter.m_conversion)
                .Where(conversion => conversion.m_from != null)
                .Select(conversion => conversion.m_from.name);
            return new HashSet<string>(ores);
        }

        private static List<SpawnSystem.SpawnData> FindSpawns()
        {
            SpawnSystem system = s_world.m_zoneCtrlPrefab.GetComponent<SpawnSystem>();
            return system.m_spawnLists.SelectMany(list => list.m_spawners).Where(spawn => spawn.m_enabled && spawn.m_prefab != null).ToList();
        }

        private static List<WildKind> Group(IEnumerable<SpawnSystem.SpawnData> spawns, System.Func<GameObject, GameObject> findItem)
        {
            return spawns
                .GroupBy(spawn => spawn.m_prefab.name)
                .Select(group => new WildKind(group.Key, group.First().m_prefab, findItem(group.First().m_prefab), Join(group.Select(spawn => spawn.m_biome))))
                .Where(kind => kind.Item != null && kind.Item.GetComponent<ItemDrop>() != null)
                .ToList();
        }

        /// <summary>The meat when there is some.</summary>
        private static GameObject MainDropOf(GameObject animal)
        {
            CharacterDrop drops = animal.GetComponent<CharacterDrop>();
            return drops == null
                ? null
                : drops.m_drops.Where(drop => drop.m_prefab != null).OrderByDescending(drop => drop.m_prefab.name.Contains("Meat") ? 1 : 0).Select(drop => drop.m_prefab).FirstOrDefault();
        }

        private static Heightmap.Biome Join(IEnumerable<Heightmap.Biome> biomes) => biomes.Aggregate(Heightmap.Biome.None, (all, biome) => all | biome);
    }
}
