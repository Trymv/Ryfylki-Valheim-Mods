using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Stands beside the water in the work area and fishes. Each fish costs a piece of its bait from the chest.</summary>
    internal sealed class FishermanJob : ShiftJob
    {
        private const int MostCarried = 10;
        private const float SecondsBetweenThrows = 20f;
        private const float StandDistance = 0.8f;

        private bool _hasPlace;
        private Vector3 _stand;
        private Vector3 _water;

        /// <returns>Why this fish cannot be caught now, or null.</returns>
        public static string ProblemOf(CommanderTable table, SettlerRecord settler, WildKind fish)
        {
            return settler.WorkArea.IsEmpty
                ? "Needs a work area with water"
                : Research.ProblemOf(table, SettlerJob.Fisherman, fish.Biome) ?? BaitProblem(table, settler, fish);
        }

        /// <summary>The names of all fish that can be caught with their bait. The bait brings them, also from far away.</summary>
        public static string DescribeFish(CommanderTable table)
        {
            List<string> names = WildKinds.Fish.Where(fish => Research.IsOpen(table, SettlerJob.Fisherman, fish.Biome)).Select(fish => ShareSources.TitleOf(fish.Item)).Distinct().ToList();
            return names.Count == 0 ? "None yet (Research)" : string.Join(", ", names);
        }

        public override string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            string problem = JobList.ChestProblem(table, settler);
            if (problem != null)
            {
                return problem;
            }

            if (settler.WorkArea.IsEmpty)
            {
                return "Needs a work area with water";
            }

            if (FishingZone.WaterIn(settler.WorkArea) == Heightmap.Biome.None)
            {
                return "The work area has no deep water";
            }

            return ToolBox.FindFishingRod(settler) == null ? "Needs a fishing rod in a tool slot" : ProblemOfAll(table, settler);
        }

        public override void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            float luck = DailyLuck.At(settler.Id, time.Start, EnvMan.instance.m_dayLengthSec);
            int catches = WorkMath.WholeAmount(workSeconds * luck / SettlersPlugin.Options.SecondsForFish.Value, Random.value);
            bool isBiting = true;
            for (int i = 0; i < catches && isBiting; i++)
            {
                isBiting = TryCatch(table, settler);
            }
        }

        protected override bool MustDeliver(SettlerMind mind) => mind.Settler.Carried.Values.Sum() >= MostCarried;

        protected override Errand FindErrand(SettlerMind mind)
        {
            _hasPlace = _hasPlace || FishingZone.TryFindPlace(mind.Settler.WorkArea, place => HasWayTo(mind, place), out _stand, out _water);
            if (!_hasPlace)
            {
                IdleReason = "Finds no way to a place beside the water";
                return null;
            }

            ItemDrop.ItemData rod = ToolBox.FindFishingRod(mind.Settler);
            float luck = DailyLuck.At(mind.Settler.Id, ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec);
            float secondsForFish = SettlersPlugin.Options.SecondsForFish.Value / luck;
            int throws = Mathf.Max(1, Mathf.RoundToInt(secondsForFish / SecondsBetweenThrows));
            return new Errand
            {
                Place = _stand,
                Focus = _water,
                Distance = StandDistance,
                WalkStatus = "Going to fish",
                WorkStatus = "Fishing",
                Tool = rod,
                Animation = Errand.AnimationOf(rod),
                Times = throws,
                SecondsForEach = secondsForFish / throws,
                OnDone = () => Catch(mind),
                MayClimb = true,
                OnStuck = () => _hasPlace = false,
            };
        }

        /// <summary>The next shift starts at another place.</summary>
        protected override bool Deliver(SettlerMind mind, float dt)
        {
            _hasPlace = false;
            return base.Deliver(mind, dt);
        }

        /// <summary>Not behind a wall or on an island. Docks can have steep stairs.</summary>
        private static bool HasWayTo(SettlerMind mind, Vector3 place)
        {
            Vector3 start = mind.transform.position;
            return Pathfinding.instance.HavePath(start, place, GentlePaths.Walker) || Pathfinding.instance.HavePath(start, place, GentlePaths.Climber);
        }

        private static void Catch(SettlerMind mind)
        {
            if (TryCatch(mind.Table, mind.Settler))
            {
                mind.Table.Save();
            }
        }

        /// <returns>False when there is no bait, or somebody uses the chest.</returns>
        private static bool TryCatch(CommanderTable table, SettlerRecord settler)
        {
            Container chest = table.Objects.FindChest(settler.ChestId);
            if (!ChestAccess.TryUse(chest))
            {
                return false;
            }

            Dictionary<string, int> wanted = WantedBy(settler);
            List<string> biting = WildKinds.Fish.Where(known => ProblemOf(table, settler, known) == null).Select(known => known.Name).ToList();
            string chosen = WeightedChoice.Pick(wanted, biting, Random.value);
            WildKind fish = WildKinds.Fish.FirstOrDefault(known => known.Name == chosen);
            GameObject bait = fish == null ? null : BaitOf(fish);
            bool isCaught = fish != null && (bait == null || ChestAccess.TryTake(chest, bait.name, 1));
            if (isCaught)
            {
                float amount = Mathf.Max(1, fish.Source.GetComponent<Fish>().m_pickupItemStackSize) * Research.YieldOf(table, SettlerJob.Fisherman);
                Goods.Add(settler.Carried, fish.Item.name, WorkMath.WholeAmount(amount, Random.value));
            }

            return isCaught;
        }

        /// <summary>Everything with bait, as often as each other, when the player has not chosen anything.</summary>
        private static Dictionary<string, int> WantedBy(SettlerRecord settler)
        {
            return ShareSources.HasChosen(settler, SettlerJob.Fisherman)
                ? settler.SharesOf(SettlerJob.Fisherman).Amounts
                : WildKinds.Fish.ToDictionary(fish => fish.Name, _ => 1);
        }

        /// <returns>Null when at least one wanted fish can be caught, and otherwise what is wrong with the most wanted one.</returns>
        private static string ProblemOfAll(CommanderTable table, SettlerRecord settler)
        {
            Dictionary<string, int> wanted = WantedBy(settler);
            List<string> problems = WildKinds.Fish
                .Where(fish => wanted.TryGetValue(fish.Name, out int share) && share > 0)
                .OrderByDescending(fish => wanted[fish.Name])
                .Select(fish => ProblemOf(table, settler, fish))
                .ToList();
            return problems.Contains(null) ? null : problems.FirstOrDefault() ?? "None of the chosen fish are in this world";
        }

        private static string BaitProblem(CommanderTable table, SettlerRecord settler, WildKind fish)
        {
            GameObject bait = BaitOf(fish);
            bool hasBait = bait == null || ChestAccess.CountPrefab(table.Objects.FindChest(settler.ChestId), bait.name) > 0;
            return hasBait ? null : $"{ShareSources.TitleOf(bait)} is missing in {settler.Name}'s chest";
        }

        private static GameObject BaitOf(WildKind fish)
        {
            Fish.BaitSetting best = fish.Source.GetComponent<Fish>().m_baits.Where(bait => bait.m_bait != null).OrderByDescending(bait => bait.m_chance).FirstOrDefault();
            return best == null ? null : best.m_bait.gameObject;
        }
    }

    internal sealed class FishShares : IShareSource
    {
        public string Heading => "What to fish";

        public IReadOnlyList<ShareKind> Kinds => WildKinds.Fish.Select(fish => new ShareKind(fish.Name, fish.Item)).ToList();

        public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind)
        {
            WildKind fish = WildKinds.Fish.FirstOrDefault(known => known.Name == kind);
            return fish == null ? "Not in this world" : FishermanJob.ProblemOf(table, settler, fish);
        }

        public bool IsOpen(CommanderTable table, string kind) => WildKinds.Fish.Any(fish => fish.Name == kind && Research.IsOpen(table, SettlerJob.Fisherman, fish.Biome));
    }
}
