using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    internal sealed class GathererJob : WildJob
    {
        protected override SettlerJob Job => SettlerJob.Gatherer;

        protected override float FindsEachSecond => SettlersPlugin.Options.PlantsEachDay.Value / MineMath.WorkSecondsEachDay;

        protected override string LeaveStatus => "Leaving to gather";

        protected override IReadOnlyList<WildKind> Kinds => WildKinds.Plants;

        public static string ProblemOf(CommanderTable table, WildKind plant) => PlaceProblem(table, SettlerJob.Gatherer, plant, Surroundings.Of(table).Land, "grow");

        protected override ItemDrop.ItemData ToolOf(SettlerRecord settler) => null;

        protected override string ProblemOfKind(CommanderTable table, SettlerRecord settler, WildKind kind) => ProblemOf(table, kind);

        protected override void AddFind(SettlerRecord settler, string kind) => Goods.AddPicked(settler.Carried, WildKinds.Plants.First(plant => plant.Name == kind).Source.GetComponent<Pickable>());
    }

    internal sealed class WildShares : IShareSource
    {
        public string Heading => "What to gather";

        public IReadOnlyList<ShareKind> Kinds => WildKinds.Plants.Select(plant => new ShareKind(plant.Name, plant.Item)).ToList();

        public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind)
        {
            WildKind plant = WildKinds.Plants.FirstOrDefault(known => known.Name == kind);
            return plant == null ? "Not in this world" : GathererJob.ProblemOf(table, plant);
        }

        public bool IsOpen(CommanderTable table, string kind) => WildKinds.Plants.Any(plant => plant.Name == kind && Research.IsOpen(table, SettlerJob.Gatherer, plant.Biome));
    }
}
