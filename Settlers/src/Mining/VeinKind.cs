using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>A rock that a mine can use up, with metal or something else of value.</summary>
    internal sealed class VeinKind
    {
        /// <summary>Of black metal. The gold veins of the game are harder than any pickaxe, as players break them with dynamite.</summary>
        private const int BestPickaxe = 3;

        /// <param name="level">What the miners of a town must have researched.</param>
        /// <param name="prefabName">The rock that is made of many parts.</param>
        /// <param name="wholeName">The rock before the first hit, or null when it is always made of parts.</param>
        /// <param name="isBuried">Whether it lies below the ground until somebody digs it free.</param>
        public VeinKind(string title, int level, bool isBuried, string prefabName, string wholeName = null)
        {
            IsBuried = isBuried;
            Title = title;
            Level = level;
            Hash = prefabName.GetStableHashCode();
            WholeHash = wholeName == null ? 0 : wholeName.GetStableHashCode();
        }

        public string Title { get; }

        public int Level { get; }

        public bool IsBuried { get; }

        public int Hash { get; }

        public int WholeHash { get; }

        /// <summary>The tool tier that a miner needs.</summary>
        public int PickaxeTier => Mathf.Min(Rock.m_minToolTier, BestPickaxe);

        /// <summary>Null when the game no longer has this rock.</summary>
        public MineRock5 Rock
        {
            get
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(Hash);
                return prefab == null ? null : prefab.GetComponent<MineRock5>();
            }
        }
    }

    internal static class VeinKinds
    {
        /// <summary>The underground veins of this mod, and those of the game.</summary>
        public static readonly IReadOnlyList<VeinKind> All = new[]
        {
            new VeinKind("Copper vein", 2, true, VeinPrefabs.Copper),
            new VeinKind("Tin vein", 2, true, VeinPrefabs.Tin),
            new VeinKind("Iron vein", 3, true, VeinPrefabs.Iron),
            new VeinKind("Flametal vein", 7, true, VeinPrefabs.Flametal),
            new VeinKind("Gold vein", 8, true, VeinPrefabs.Gold),
            new VeinKind("Copper deposit", 2, false, "rock4_copper_frac", "rock4_copper"),
            new VeinKind("Silver vein", 4, true, "silvervein_frac", "silvervein"),
            new VeinKind("Silver vein", 4, false, "rock3_silver_frac", "rock3_silver"),
            new VeinKind("Giant brain", 6, false, "giant_brain_frac", "giant_brain"),
            new VeinKind("Gold vein", 8, true, "goldvein_frac", "goldvein"),
        };

        /// <returns>Null for everything that is no vein.</returns>
        public static VeinKind Of(ZDO data)
        {
            int prefab = data.GetPrefab();
            return All.FirstOrDefault(kind => kind.Hash == prefab || (kind.WholeHash != 0 && kind.WholeHash == prefab));
        }
    }
}
