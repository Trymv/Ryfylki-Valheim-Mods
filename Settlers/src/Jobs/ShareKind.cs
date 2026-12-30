using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Something that a settler can make or bring, for the list with shares.</summary>
    internal sealed class ShareKind
    {
        public ShareKind(string name, GameObject item, string title = null)
        {
            ItemDrop.ItemData.SharedData shared = item.GetComponent<ItemDrop>().m_itemData.m_shared;
            Name = name;
            Title = title ?? Localization.instance.Localize(shared.m_name);
            Icon = shared.m_icons.Length > 0 ? shared.m_icons[0] : null;
        }

        /// <summary>Saved with the settler.</summary>
        public string Name { get; }

        public string Title { get; }

        /// <summary>Can be null.</summary>
        public Sprite Icon { get; }
    }

    /// <summary>What the settlers of one job can choose from.</summary>
    internal interface IShareSource
    {
        string Heading { get; }

        IReadOnlyList<ShareKind> Kinds { get; }

        /// <returns>Why this cannot be made or found now, or null.</returns>
        string ProblemOf(CommanderTable table, SettlerRecord settler, string kind);

        /// <returns>False for what nobody in the town could bring or make yet. It is not in the list then.</returns>
        bool IsOpen(CommanderTable table, string kind);
    }

    /// <summary>For jobs that make something out of other things, and do not only find it.</summary>
    internal interface IRecipeSource
    {
        /// <returns>What must be in the chest to make it, or null when nobody knows.</returns>
        string DescribeCost(string kind);
    }

    internal static class ShareSources
    {
        private static readonly Dictionary<SettlerJob, IShareSource> s_sources = new Dictionary<SettlerJob, IShareSource>
        {
            [SettlerJob.Forester] = new TreeShares(),
            [SettlerJob.Farmer] = new CropShares(),
            [SettlerJob.Cook] = new DishShares(),
            [SettlerJob.Gatherer] = new WildShares(),
            [SettlerJob.Hunter] = new GameShares(),
            [SettlerJob.Fisherman] = new FishShares(),
            [SettlerJob.Brewer] = new MeadShares(),
        };

        /// <returns>Null for jobs without shares.</returns>
        public static IShareSource Of(SettlerJob job) => s_sources.TryGetValue(job, out IShareSource source) ? source : null;

        public static bool HasChosen(SettlerRecord settler, SettlerJob job) => settler.SharesOf(job).Amounts.Values.Any(share => share > 0);

        public static string TitleOf(GameObject item) => Localization.instance.Localize(item.GetComponent<ItemDrop>().m_itemData.m_shared.m_name);

        /// <summary>The game shows new recipes in the same way, when the player has held something for the first time.</summary>
        public static bool IsKnown(GameObject item) => Player.m_localPlayer.NoCostCheat() || Player.m_localPlayer.IsMaterialKnown(item.GetComponent<ItemDrop>().m_itemData.m_shared.m_name);

        private sealed class TreeShares : IShareSource, IRecipeSource
        {
            public string Heading => "Trees to plant";

            public IReadOnlyList<ShareKind> Kinds => TreeKinds.Saplings.Select(kind => new ShareKind(kind.Prefab.name, kind.Seed, kind.Title)).ToList();

            public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind) => SeedProblem(table, settler, TreeKinds.Saplings.FirstOrDefault(sapling => sapling.Prefab.name == kind));

            public string DescribeCost(string kind) => RecipeText.Of(TreeKinds.Saplings.FirstOrDefault(sapling => sapling.Prefab.name == kind));

            public bool IsOpen(CommanderTable table, string kind)
            {
                SaplingKind sapling = TreeKinds.Saplings.FirstOrDefault(known => known.Prefab.name == kind);
                return sapling != null && IsKnown(sapling.Seed);
            }
        }

        private sealed class CropShares : IShareSource, IRecipeSource
        {
            public string Heading => "Crops to grow";

            public IReadOnlyList<ShareKind> Kinds => CropKinds.All.Select(kind => new ShareKind(kind.Prefab.name, kind.Seed, kind.Title)).ToList();

            public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind)
            {
                SaplingKind crop = CropKinds.Find(kind);
                bool isWrongBiome = crop != null && !settler.WorkArea.IsEmpty && (Heightmap.FindBiome(settler.WorkArea.Center) & crop.Plant.m_biome) == 0;
                return isWrongBiome ? "Does not grow in this biome" : SeedProblem(table, settler, crop);
            }

            public string DescribeCost(string kind) => RecipeText.Of(CropKinds.Find(kind));

            public bool IsOpen(CommanderTable table, string kind)
            {
                SaplingKind crop = CropKinds.Find(kind);
                return crop != null && IsKnown(crop.Seed);
            }
        }

        private static string SeedProblem(CommanderTable table, SettlerRecord settler, SaplingKind kind)
        {
            if (kind == null)
            {
                return "Not in the game any more";
            }

            return TreePlanter.HasSeeds(settler, table.Objects.FindChest(settler.ChestId), kind) ? null : $"{TitleOf(kind.Seed)} is missing in {settler.Name}'s chest";
        }
    }
}
