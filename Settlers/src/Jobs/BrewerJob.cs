using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Makes the chosen meads in the fermenters of the town, with what is in the own chest, and collects honey, feathers and sap.</summary>
    internal sealed class BrewerJob : ShiftJob
    {
        private const float WorkDistance = 1.8f;
        private const float SecondsForMovement = 2f;
        private const int MovementsForMash = 4;
        private const int MovementsForBarrel = 2;

        /// <summary>The things from several hives are brought to the chest together.</summary>
        private const int MostHoney = 30;

        private bool _hasPotions;

        /// <returns>Why this cannot be brewed now, or null. A fermenter that is busy is no problem.</returns>
        public static string ProblemOf(CommanderTable table, SettlerRecord settler, Mead mead)
        {
            if (!table.Objects.Fermenters.Any())
            {
                return "Needs a fermenter in the town";
            }

            bool hasMash = ChestAccess.CountPrefab(table.Objects.FindChest(settler.ChestId), mead.Mash.Name) > 0;
            return hasMash || mead.Mash.Ways.Count == 0 ? MashProblem(hasMash, mead) : Kitchen.ProblemOf(table, settler, mead.Mash);
        }

        public override string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            string problem = JobList.ChestProblem(table, settler);
            bool hasWork = table.Objects.Beehives.Any() || table.Objects.SapExtractors.Any() || ShareSources.HasChosen(settler, SettlerJob.Brewer);
            return problem ?? (hasWork ? null : "Choose what to brew, or build a beehive in the town");
        }

        /// <summary>Uses the real fermenters, so they are as full afterwards as if somebody had seen the work.</summary>
        public override void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            float yield = Research.YieldOf(table, SettlerJob.Brewer);
            float share = SharedWork.ShareOfAll(table, SettlerJob.Brewer);
            foreach (Beehive hive in table.Objects.Beehives)
            {
                Barrels.TakeHoneyOf(hive, time.Seconds * share, settler.Carried, yield);
            }

            foreach (SapCollector extractor in table.Objects.SapExtractors)
            {
                Barrels.TakeSapOf(extractor, time.Seconds * share, settler.Carried, yield);
            }

            Container chest = table.Objects.FindChest(settler.ChestId);
            if (ChestAccess.TryUse(chest))
            {
                table.Objects.Fermenters.Where(Barrels.IsSheltered).ToList().ForEach(fermenter => BrewAway(table, settler, chest, fermenter, time));
            }
        }

        protected override bool MustDeliver(SettlerMind mind) => mind.Settler.Carried.Count > 0 && (_hasPotions || mind.Settler.Carried.Values.Sum() >= MostHoney);

        protected override bool Deliver(SettlerMind mind, float dt)
        {
            bool isDone = base.Deliver(mind, dt);
            _hasPotions &= !isDone;
            return isDone;
        }

        protected override Errand FindErrand(SettlerMind mind)
        {
            Errand errand = FindReady(mind) ?? FindBrewing(mind) ?? FindHoney(mind) ?? FindSap(mind);
            if (errand == null && mind.Settler.Carried.Count == 0)
            {
                IdleReason = DescribeWaiting(mind);
            }

            return errand;
        }

        private static string MashProblem(bool hasMash, Mead mead) => hasMash ? null : $"{ShareSources.TitleOf(mead.Mash.Item)} is missing in the chest";

        private static void BrewAway(CommanderTable table, SettlerRecord settler, Container chest, Fermenter fermenter, WorkTime time)
        {
            double freeSince = time.Start;
            bool isBrewing = true;
            while (isBrewing)
            {
                if (Barrels.ContentOf(fermenter) != 0)
                {
                    double readyAt = Barrels.ReadyAt(fermenter);
                    isBrewing = readyAt <= time.End;
                    if (isBrewing)
                    {
                        freeSince = System.Math.Max(freeSince, readyAt);
                        Barrels.Empty(fermenter, settler.Carried, Research.YieldOf(table, SettlerJob.Brewer));
                    }
                }
                else
                {
                    Mead mead = ChooseMead(table, settler, chest);
                    isBrewing = mead != null && TryGetMash(table, chest, mead);
                    if (isBrewing)
                    {
                        Barrels.Fill(fermenter, mead, freeSince);
                    }
                }
            }
        }

        /// <summary>From the chest, or made at once at the cauldron.</summary>
        private static bool TryGetMash(CommanderTable table, Container chest, Mead mead)
        {
            if (ChestAccess.TryTake(chest, mead.Mash.Name, 1))
            {
                return true;
            }

            CookingWay way = Kitchen.FindWay(table, chest, mead.Mash);
            bool isMade = way != null && CookJob.FindStationAway(table, chest, way) != null && Kitchen.TryTakeIngredients(chest, way, 1);
            if (isMade && way.Amount > 1)
            {
                ChestAccess.PutIn(chest, new Dictionary<string, int> { [mead.Mash.Name] = way.Amount - 1 });
            }

            return isMade;
        }

        /// <summary>The one that is furthest behind its share. What is in the fermenters counts too.</summary>
        private static Mead ChooseMead(CommanderTable table, SettlerRecord settler, Container chest)
        {
            Dictionary<string, int> shares = settler.SharesOf(SettlerJob.Brewer).Amounts;
            List<Mead> wanted = shares.Where(share => share.Value > 0).Select(share => Meads.Find(share.Key)).Where(mead => mead != null).ToList();
            List<string> possible = wanted.Where(mead => ProblemOf(table, settler, mead) == null).Select(mead => mead.Name).ToList();
            List<int> brewing = table.Objects.Fermenters.Select(Barrels.ContentOf).ToList();
            Dictionary<string, int> existing = wanted.ToDictionary(mead => mead.Name, mead =>
                ChestAccess.CountPrefab(chest, mead.Name)
                + CountCarried(settler, mead.Name)
                + brewing.Count(content => content == mead.Mash.Name.GetStableHashCode()) * mead.Amount);
            return Meads.Find(SharedChoice.Next(shares, existing, possible));
        }

        private static int CountCarried(SettlerRecord settler, string name) => settler.Carried.TryGetValue(name, out int amount) ? amount : 0;

        private Errand FindReady(SettlerMind mind)
        {
            Fermenter ready = Nearest(mind, mind.Table.Objects.Fermenters.Where(Barrels.IsReady));
            return ready == null ? null : MakeErrand(ready, "Going to a fermenter", "Emptying the fermenter", MovementsForBarrel, () =>
            {
                if (Barrels.IsReady(ready))
                {
                    Barrels.Empty(ready, mind.Settler.Carried, Research.YieldOf(mind.Table, SettlerJob.Brewer));
                    _hasPotions = true;
                    mind.Table.Save();
                }
            });
        }

        private Errand FindBrewing(SettlerMind mind)
        {
            Fermenter free = Nearest(mind, mind.Table.Objects.Fermenters.Where(barrel => Barrels.ContentOf(barrel) == 0 && Barrels.IsSheltered(barrel)));
            Container chest = mind.Table.Objects.FindChest(mind.Settler.ChestId);
            Mead mead = free == null ? null : ChooseMead(mind.Table, mind.Settler, chest);
            if (mead == null)
            {
                return null;
            }

            if (ChestAccess.CountPrefab(chest, mead.Mash.Name) == 0)
            {
                return MakeMash(mind, chest, mead);
            }

            return MakeErrand(free, "Going to a fermenter", $"Filling the fermenter for {ShareSources.TitleOf(mead.Item)}", MovementsForBarrel, () =>
            {
                if (Barrels.ContentOf(free) == 0 && ChestAccess.TryUse(chest) && ChestAccess.TryTake(chest, mead.Mash.Name, 1))
                {
                    Barrels.Fill(free, mead, ZNet.instance.GetTimeSeconds());
                }
            });
        }

        private Errand MakeMash(SettlerMind mind, Container chest, Mead mead)
        {
            CookingWay way = Kitchen.FindWay(mind.Table, chest, mead.Mash);
            Component station = way == null ? null : Kitchen.FindStation(mind.Table, chest, way);
            if (station == null)
            {
                Fireplace cold = way == null ? null : Kitchen.FindColdFire(mind.Table, chest, way);
                return cold == null ? null : CookJob.LightFire(chest, cold);
            }

            Errand errand = MakeErrand(station, "Going to brew", $"Making {ShareSources.TitleOf(mead.Mash.Item)}", MovementsForMash, () =>
            {
                if (ChestAccess.TryUse(chest) && Kitchen.TryTakeIngredients(chest, way, 1))
                {
                    Goods.Add(mind.Settler.Carried, mead.Mash.Name, way.Amount);
                    _hasPotions = true;
                    mind.Table.Save();
                }
            });

            // Others may use the same cauldron.
            errand.Goal = null;
            return errand;
        }

        private static Errand FindHoney(SettlerMind mind)
        {
            Beehive hive = Nearest(mind, mind.Table.Objects.Beehives.Where(known => Barrels.HoneyIn(known) > 0));
            return hive == null ? null : MakeCollecting(mind, hive, hive.m_name, hive.m_honeyItem, () => Barrels.TakeHoney(hive, mind.Settler.Carried, Research.YieldOf(mind.Table, SettlerJob.Brewer)));
        }

        private static Errand FindSap(SettlerMind mind)
        {
            SapCollector extractor = Nearest(mind, mind.Table.Objects.SapExtractors.Where(known => Barrels.SapIn(known) > 0));
            return extractor == null ? null : MakeCollecting(mind, extractor, extractor.m_name, extractor.m_spawnItem, () => Barrels.TakeSap(extractor, mind.Settler.Carried, Research.YieldOf(mind.Table, SettlerJob.Brewer)));
        }

        /// <summary>Nests can be on a roof, and roots high above the ground.</summary>
        private static Errand MakeCollecting(SettlerMind mind, Component goal, string name, ItemDrop item, System.Action take)
        {
            Errand errand = MakeErrand(goal, $"Going to: {Localization.instance.Localize(name)}", $"Collecting {ShareSources.TitleOf(item.gameObject).ToLowerInvariant()}", MovementsForBarrel, () =>
            {
                take();
                mind.Table.Save();
            });
            errand.Place = ReachPlace.For(mind, goal);
            return errand;
        }

        private static Errand MakeErrand(Component goal, string walkStatus, string workStatus, int movements, System.Action onDone)
        {
            return new Errand
            {
                Goal = goal,
                Place = goal.transform.position,
                Focus = goal.transform.position,
                Distance = WorkDistance,
                IsAtHome = true,
                WalkStatus = walkStatus,
                WorkStatus = workStatus,
                SecondsForEach = SecondsForMovement,
                Times = movements,
                OnDone = onDone,
            };
        }

        /// <summary>That nobody else goes to.</summary>
        private static T Nearest<T>(SettlerMind mind, IEnumerable<T> parts)
            where T : Component
        {
            return parts
                .Where(part => SettlerBody.All.All(other => other == mind.Body || other.Goal != part))
                .OrderBy(part => Vector3.Distance(part.transform.position, mind.transform.position))
                .FirstOrDefault();
        }

        private static string DescribeWaiting(SettlerMind mind)
        {
            Dictionary<string, int> shares = mind.Settler.SharesOf(SettlerJob.Brewer).Amounts;
            List<Mead> wanted = shares.Where(share => share.Value > 0).OrderByDescending(share => share.Value).Select(share => Meads.Find(share.Key)).Where(mead => mead != null).ToList();
            if (wanted.Count == 0)
            {
                return "Waiting for the bees, birds and sap";
            }

            List<Fermenter> fermenters = mind.Table.Objects.Fermenters.ToList();
            if (fermenters.Exists(barrel => Barrels.ContentOf(barrel) == 0 && !Barrels.IsSheltered(barrel)))
            {
                return "A fermenter needs a roof and walls around it";
            }

            string problem = ProblemOf(mind.Table, mind.Settler, wanted[0]);
            bool hasFree = fermenters.Count == 0 || fermenters.Exists(barrel => Barrels.ContentOf(barrel) == 0);
            return hasFree && problem != null ? $"{ShareSources.TitleOf(wanted[0].Item)}: {problem}" : "Waiting for the fermenters";
        }
    }
}
