using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Chooses what a forester plants and where.</summary>
    internal static class TreePlanter
    {
        private const float ExtraSpace = 0.5f;
        private const float WaterLevel = 30f;
        private const float SteepestSlope = 0.75f;
        private const int Attempts = 40;

        /// <summary>The game's own rule for growing uses these layers.</summary>
        private static readonly int s_blockingLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");
        private static readonly Collider[] s_found = new Collider[64];

        /// <summary>What to plant next, from the shares the player chose and the seeds in the chest. Null when there is nothing.</summary>
        public static SaplingKind ChooseKind(SettlerRecord settler, Container chest)
        {
            List<string> available = TreeKinds.Saplings.Where(kind => HasSeeds(settler, chest, kind)).Select(kind => kind.Prefab.name).ToList();
            string chosen = SharedChoice.Next(settler.SharesOf(SettlerJob.Forester).Amounts, CountTrees(settler.WorkArea), available);
            return TreeKinds.Saplings.FirstOrDefault(kind => kind.Prefab.name == chosen);
        }

        public static bool HasSeeds(SettlerRecord settler, Container chest, SaplingKind kind) => SeedsOf(settler, chest, kind) >= kind.SeedAmount;

        /// <summary>Whether a tree can grow here, as far from other trees as the player wants.</summary>
        public static bool IsGoodPlace(SettlerRecord settler, SaplingKind kind, Vector3 place) => CanGrowAt(kind, place) && HasSpacing(kind, place, settler.TreeSpacing);

        private static bool HasSpacing(SaplingKind kind, Vector3 place, float extraDistance)
        {
            return extraDistance <= 0f || !Physics.OverlapSphere(place, kind.Plant.m_growRadius + ExtraSpace + extraDistance, s_blockingLayers).Any(IsTree);
        }

        private static bool IsTree(Collider part) => part.GetComponentInParent<TreeBase>() != null || part.GetComponentInParent<Plant>() != null;

        private static bool CanGrowAt(SaplingKind kind, Vector3 place)
        {
            bool isBiomeRight = (Heightmap.FindBiome(place) & kind.Plant.m_biome) != 0;
            return isBiomeRight && place.y > WaterLevel && Physics.OverlapSphereNonAlloc(place, kind.Plant.m_growRadius + ExtraSpace, s_found, s_blockingLayers) == 0;
        }

        /// <summary>Looks for free ground in the work area. Not in the town, where trees would grow into houses.</summary>
        public static bool TryFindPlace(CommanderTable table, SettlerRecord settler, SaplingKind kind, out Vector3 place)
        {
            place = Vector3.zero;
            bool isFound = false;
            for (int attempt = 0; attempt < Attempts && !isFound; attempt++)
            {
                Vector3 point = settler.WorkArea.PointAt(Random.value, Random.value);
                bool hasGround = TryFindGround(point, out place);
                isFound = hasGround && !table.Record.Area.Contains(place) && IsGoodPlace(settler, kind, place);
            }

            return isFound;
        }

        /// <returns>False when the seeds are gone or the place is no longer free.</returns>
        public static bool TryPlant(SettlerRecord settler, Container chest, SaplingKind kind, Vector3 place)
        {
            if (!IsGoodPlace(settler, kind, place) || !TryTakeSeeds(settler, chest, kind))
            {
                return false;
            }

            GameObject planted = Object.Instantiate(kind.Prefab, place, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            planted.GetComponent<Piece>().m_placeEffect.Create(place, Quaternion.identity);
            return true;
        }

        /// <summary>The ground itself, without rocks and floors on top.</summary>
        public static bool TryFindGround(Vector3 point, out Vector3 place)
        {
            place = point;
            const float above = 500f;
            int terrain = LayerMask.GetMask("terrain");
            bool isHit = Physics.Raycast(new Vector3(point.x, point.y + above, point.z), Vector3.down, out RaycastHit hit, above * 2f, terrain);
            place = isHit ? hit.point : point;
            return isHit && hit.normal.y > SteepestSlope;
        }

        private static int SeedsOf(SettlerRecord settler, Container chest, SaplingKind kind)
        {
            settler.Carried.TryGetValue(kind.Seed.name, out int carried);
            return Mathf.Max(carried, ChestAccess.CountPrefab(chest, kind.Seed.name));
        }

        public static bool TryTakeSeeds(SettlerRecord settler, Container chest, SaplingKind kind)
        {
            string seed = kind.Seed.name;
            return Goods.TryTake(settler.Carried, seed, kind.SeedAmount) || (ChestAccess.TryUse(chest) && ChestAccess.TryTake(chest, seed, kind.SeedAmount));
        }

        /// <summary>How many trees of each kind stand in the area, large and small ones.</summary>
        /// <param name="shareAt">Which part of a tree counts.</param>
        public static Dictionary<SaplingKind, float> StandIn(AreaRectangle area, System.Func<Vector3, float> shareAt)
        {
            Dictionary<string, float> trees = TreesIn(area).GroupBy(tree => tree.Name).ToDictionary(group => group.Key, group => group.Sum(tree => shareAt(tree.Place)));
            return TreeKinds.Saplings.Where(kind => trees.ContainsKey(kind.Prefab.name)).ToDictionary(kind => kind, kind => trees[kind.Prefab.name]);
        }

        private static Dictionary<string, int> CountTrees(AreaRectangle area) => TreesIn(area).GroupBy(tree => tree.Name).ToDictionary(group => group.Key, group => group.Count());

        /// <summary>Grown trees and saplings in the area, with the name of their sapling.</summary>
        private static IEnumerable<(string Name, Vector3 Place)> TreesIn(AreaRectangle area)
        {
            IEnumerable<(string Name, Vector3 Place)> grown = Forest.TreesIn(area).Select(tree => (TreeKinds.SaplingOf(Utils.GetPrefabName(tree.gameObject))?.Prefab.name, tree.transform.position));
            IEnumerable<(string Name, Vector3 Place)> small = Forest.FindIn<Plant>(area).Select(plant => (Utils.GetPrefabName(plant.gameObject), plant.transform.position));
            return grown.Concat(small).Where(tree => tree.Name != null);
        }
    }
}
