using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Hunts animals around the town with a bow. Larger animals need a better one.</summary>
    internal sealed class HunterJob : WildJob
    {
        protected override SettlerJob Job => SettlerJob.Hunter;

        protected override float FindsEachSecond => SettlersPlugin.Options.AnimalsEachDay.Value / MineMath.WorkSecondsEachDay;

        protected override string LeaveStatus => "Leaving to hunt";

        protected override IReadOnlyList<WildKind> Kinds => WildKinds.Game;

        /// <returns>Null when the settler can hunt it here.</returns>
        public static string ProblemOf(CommanderTable table, SettlerRecord settler, WildKind animal)
        {
            string problem = PlaceProblem(table, SettlerJob.Hunter, animal, Surroundings.Of(table).Land, "live");
            if (problem != null)
            {
                return problem;
            }

            ItemDrop.ItemData bow = ToolBox.FindBow(settler);
            float strength = bow == null ? 0f : bow.GetDamage().GetTotalDamage();
            float needed = HuntMath.BowDamageNeeded(Research.LowestLevelOf(animal.Biome), animal.Source.GetComponent<Character>().m_health);
            return strength >= needed ? null : DescribeBow(needed);
        }

        private static string DescribeBow(float damage)
        {
            string name = Bows.NameFor(damage);
            return name == null ? $"Needs a stronger bow, with {damage:0} damage" : $"Needs a stronger bow, with {damage:0} damage, such as: {name}";
        }

        protected override string ToolProblem(SettlerRecord settler) => ToolBox.FindBow(settler) == null ? "Needs a bow in a tool slot" : null;

        protected override ItemDrop.ItemData ToolOf(SettlerRecord settler) => ToolBox.FindBow(settler);

        protected override string ProblemOfKind(CommanderTable table, SettlerRecord settler, WildKind kind) => ProblemOf(table, settler, kind);

        protected override void AddFind(SettlerRecord settler, string kind)
        {
            CharacterDrop drops = WildKinds.Game.First(animal => animal.Name == kind).Source.GetComponent<CharacterDrop>();
            foreach (KeyValuePair<GameObject, int> drop in drops.GenerateDropList())
            {
                Goods.Add(settler.Carried, drop.Key.name, drop.Value);
            }
        }
    }

    internal sealed class GameShares : IShareSource
    {
        public string Heading => "What to hunt";

        public IReadOnlyList<ShareKind> Kinds => WildKinds.Game.Select(animal => new ShareKind(animal.Name, animal.Item, Localization.instance.Localize(animal.Source.GetComponent<Character>().m_name))).ToList();

        public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind)
        {
            WildKind animal = WildKinds.Game.FirstOrDefault(known => known.Name == kind);
            return animal == null ? "Not in this world" : HunterJob.ProblemOf(table, settler, animal);
        }

        public bool IsOpen(CommanderTable table, string kind) => WildKinds.Game.Any(animal => animal.Name == kind && Research.IsOpen(table, SettlerJob.Hunter, animal.Biome));
    }
}
