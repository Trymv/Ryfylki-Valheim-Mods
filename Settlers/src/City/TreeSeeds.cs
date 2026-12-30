using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>A tree that can be planted.</summary>
    internal sealed class SaplingKind
    {
        public SaplingKind(GameObject prefab)
        {
            Prefab = prefab;
            Plant = prefab.GetComponent<Plant>();
            Piece piece = prefab.GetComponent<Piece>();
            Seed = piece.m_resources[0].m_resItem.gameObject;
            SeedAmount = Mathf.Max(1, piece.m_resources[0].m_amount);
            Title = Localization.instance.Localize(piece.m_name);
            Family = TreeKinds.FamilyOf(Plant.m_grownPrefabs[0].name);
        }

        public GameObject Prefab { get; }

        public Plant Plant { get; }

        public GameObject Seed { get; }

        public int SeedAmount { get; }

        public string Title { get; }

        /// <summary>The same for all sizes and colours of a tree, such as "birch".</summary>
        public string Family { get; }
    }

    /// <summary>Knows which seeds belong to which trees, from the saplings of the game and of other mods.</summary>
    internal static class TreeKinds
    {
        private static ZNetScene s_scene;
        private static List<SaplingKind> s_saplings = new List<SaplingKind>();

        public static IReadOnlyList<SaplingKind> Saplings
        {
            get
            {
                if (s_scene != ZNetScene.instance)
                {
                    s_scene = ZNetScene.instance;
                    s_saplings = s_scene.m_prefabs.Where(IsTreeSapling).Select(prefab => new SaplingKind(prefab)).ToList();
                    SettlersPlugin.Log.LogInfo($"Trees that can be planted: {string.Join(", ", s_saplings.Select(kind => $"{kind.Prefab.name} from {kind.Seed.name}"))}.");
                }

                return s_saplings;
            }
        }

        /// <summary>The letters before the first number or underscore: Birch1_aut and Birch2 are both birch.</summary>
        public static string FamilyOf(string treeName) => new string(treeName.TakeWhile(char.IsLetter).ToArray()).ToLowerInvariant();

        /// <returns>Null for trees that cannot be planted.</returns>
        public static SaplingKind SaplingOf(string treeName) => Saplings.FirstOrDefault(kind => kind.Family == FamilyOf(treeName));

        public static bool IsSeed(string prefabName) => Saplings.Any(kind => kind.Seed.name == prefabName);

        public static int RollSeeds() => WorkMath.WholeAmount(SettlersPlugin.Options.SeedsPerTree.Value, Random.value);

        private static bool IsTreeSapling(GameObject prefab)
        {
            Plant plant = prefab == null ? null : prefab.GetComponent<Plant>();
            Piece piece = plant == null ? null : prefab.GetComponent<Piece>();
            return piece != null
                && piece.m_resources.Length > 0
                && piece.m_resources[0].m_resItem != null
                && plant.m_grownPrefabs.Length > 0
                && plant.m_grownPrefabs[0] != null
                && plant.m_grownPrefabs[0].GetComponent<TreeBase>() != null;
        }
    }

    /// <summary>Remembers which tree is being felled, for the drops below.</summary>
    [HarmonyPatch(typeof(TreeBase), "RPC_Damage")]
    internal static class FelledTreePatch
    {
        public static TreeBase Current { get; private set; }

        private static void Prefix(TreeBase __instance) => Current = __instance;

        private static void Finalizer() => Current = null;
    }

    /// <summary>Gives trees the wanted number of seeds instead of the chance of the game.</summary>
    [HarmonyPatch(typeof(DropTable), nameof(DropTable.GetDropList), new System.Type[0])]
    internal static class SeedDropPatch
    {
        private static void Postfix(ref List<GameObject> __result)
        {
            SaplingKind kind = FelledTreePatch.Current == null ? null : TreeKinds.SaplingOf(Utils.GetPrefabName(FelledTreePatch.Current.gameObject));
            if (kind != null)
            {
                __result = __result.Where(drop => drop != kind.Seed).Concat(Enumerable.Repeat(kind.Seed, TreeKinds.RollSeeds())).ToList();
            }
        }
    }
}
