using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>What the buttons of the window do.</summary>
    internal static class CityActions
    {
        private const string Coins = "Coins";
        private const float TableSize = 2f;
        private const float TableHeight = 1.2f;
        private const float SmallestSide = 5f;
        public const float GateSize = 2f;
        private const float FarthestGate = 15f;
        private const int MostGates = 8;

        /// <summary>The game only keeps things loaded near the player, so an area cannot be a very long strip.</summary>
        private const float LongestSide = 160f;
        private const float LongestShape = 2.5f;

        private static float s_nextWorldUpgrade;
        private static WorldResearch s_awaited;
        private static int s_awaitedRank;

        public static bool CanPay(Player player, IEnumerable<(string Item, int Amount)> cost) => player.NoCostCheat() || cost.All(part => CountItem(player, part.Item) >= part.Amount);

        public static string Describe(IEnumerable<(string Item, int Amount)> cost)
        {
            return string.Join(", ", cost.Select(part => $"{part.Amount} {Localization.instance.Localize(SharedName(part.Item))}"));
        }

        /// <summary>Rises with the number of settlers, dead ones included.</summary>
        public static IReadOnlyList<(string Item, int Amount)> HireCost(CommanderTable table) => new[] { (Coins, Prices.NextSettler(SettlersPlugin.Options.HireCost.Value, table.Record.Settlers.Count)) };

        public static IReadOnlyList<(string Item, int Amount)> ReviveCost() => new[] { (Coins, SettlersPlugin.Options.HireCost.Value) };

        public static void Upgrade(Player player, CommanderTable table)
        {
            CityLevel next = CityLevels.At(table.Record.Level + 1);
            if (table.Record.Level < CityLevels.Highest && TryPay(player, next.Cost))
            {
                table.Record.Level++;
                table.Save();
            }
        }

        public static void RaiseProfession(Player player, CommanderTable table, SettlerJob job)
        {
            if (Research.RaiseProblem(table, job) == null && TownPurse.TryPay(player, table, ProfessionCosts.ForLevel(job.ToString(), table.Record.LevelOf(job) + 1)))
            {
                table.Record.RaiseLevel(job);
                table.Save();
            }
        }

        public static void RaiseEfficiency(Player player, CommanderTable table, SettlerJob job)
        {
            int next = table.Record.EfficiencyOf(job) + 1;
            if (next <= ProfessionCosts.HighestEfficiency && TownPurse.TryPay(player, table, ProfessionCosts.ForEfficiency(job.ToString(), next)))
            {
                table.Record.RaiseEfficiency(job);
                table.Save();
            }
        }

        public static void RaiseTravel(Player player, CommanderTable table)
        {
            if (Research.RaiseTravelProblem(table) == null && TownPurse.TryPay(player, table, TravelTiers.At(table.Record.TravelLevel + 1).Cost))
            {
                table.Record.TravelLevel++;
                table.Save();
            }
        }

        public static void RaiseStamina(Player player, CommanderTable table)
        {
            int next = table.Record.StaminaLevel + 1;
            if (next <= UpgradeCosts.HighestStamina && TownPurse.TryPay(player, table, UpgradeCosts.ForStamina(next)))
            {
                table.Record.StaminaLevel = next;
                table.Save();
            }
        }

        public static void UnlockGuardBows(Player player, CommanderTable table)
        {
            if (!table.Record.HasGuardBows && TownPurse.TryPay(player, table, UpgradeCosts.GuardBows))
            {
                table.Record.HasGuardBows = true;
                table.Save();
            }
        }

        public static void UnlockScout(Player player, CommanderTable table)
        {
            if (!table.Record.HasScout && TownPurse.TryPay(player, table, UpgradeCosts.Scout))
            {
                table.Record.HasScout = true;
                table.Save();
            }
        }

        public static void UnlockBruteTactics(Player player, CommanderTable table)
        {
            if (!table.Record.HasBruteTactics && TownPurse.TryPay(player, table, UpgradeCosts.BruteTactics))
            {
                table.Record.HasBruteTactics = true;
                table.Save();
            }
        }

        public static void UnlockTrollTactics(Player player, CommanderTable table)
        {
            if (!table.Record.HasTrollTactics && TownPurse.TryPay(player, table, UpgradeCosts.TrollTactics))
            {
                table.Record.HasTrollTactics = true;
                table.Save();
            }
        }

        public static void UnlockHealer(Player player, CommanderTable table)
        {
            if (!table.Record.HasHealer && TownPurse.TryPay(player, table, UpgradeCosts.Healer))
            {
                table.Record.HasHealer = true;
                table.Save();
            }
        }

        public static void UnlockBallistaDefence(Player player, CommanderTable table)
        {
            if (!table.Record.HasBallistaDefence && TownPurse.TryPay(player, table, UpgradeCosts.BallistaDefence))
            {
                table.Record.HasBallistaDefence = true;
                table.Save();
            }
        }

        public static void UnlockLandnam(Player player, CommanderTable table)
        {
            if (!table.Record.HasLandnam && TownPurse.TryPay(player, table, UpgradeCosts.Landnam))
            {
                table.Record.HasLandnam = true;
                table.Save();
            }
        }

        public static void UnlockVeizla(Player player, CommanderTable table)
        {
            if (!table.Record.HasVeizla && TownPurse.TryPay(player, table, UpgradeCosts.Veizla))
            {
                table.Record.HasVeizla = true;
                table.Save();
            }
        }

        public static void RaiseDoors(Player player, CommanderTable table, int rank)
        {
            if (rank <= UpgradeCosts.HighestDoors)
            {
                RaiseForWorld(player, table, DefensiveMeasures.Doors, rank, UpgradeCosts.ForDoors(rank));
            }
        }

        public static void RaiseDefensiveMeasures(Player player, CommanderTable table, int rank)
        {
            if (rank <= UpgradeCosts.HighestDefensiveMeasures)
            {
                RaiseForWorld(player, table, DefensiveMeasures.Buildings, rank, UpgradeCosts.ForDefensiveMeasures(rank));
            }
        }

        public static void RaiseArmour(Player player, CommanderTable table)
        {
            int next = table.Record.ArmourLevel + 1;
            if (next <= UpgradeCosts.HighestSmith && TownPurse.TryPay(player, table, UpgradeCosts.ForArmour(next)))
            {
                table.Record.ArmourLevel = next;
                table.Save();
            }
        }

        public static void RaiseDamage(Player player, CommanderTable table)
        {
            int next = table.Record.DamageLevel + 1;
            if (next <= UpgradeCosts.HighestSmith && TownPurse.TryPay(player, table, UpgradeCosts.ForDamage(next)))
            {
                table.Record.DamageLevel = next;
                table.Save();
            }
        }

        public static void UnlockCallToArms(Player player, CommanderTable table)
        {
            bool isPossible = table.Record.HasScout && !table.Record.HasCallToArms;
            if (isPossible && TownPurse.TryPay(player, table, UpgradeCosts.CallToArms))
            {
                table.Record.HasCallToArms = true;
                table.Save();
            }
        }

        public static void RaisePortals(Player player, CommanderTable table, int rank)
        {
            if (Research.RaisePortalProblem(rank) == null)
            {
                RaiseForWorld(player, table, PortalPermits.Research, rank, PortalTiers.At(rank).Cost);
            }
        }

        /// <param name="rank">The one that the button showed. A second click before the server answers must not pay again.</param>
        private static void RaiseForWorld(Player player, CommanderTable table, WorldResearch research, int rank, IReadOnlyList<(string Item, int Amount)> cost)
        {
            const float secondsForAnswer = 3f;
            bool isWaiting = Time.time < s_nextWorldUpgrade && research.Rank < s_awaitedRank && research == s_awaited;
            if (!isWaiting && rank == research.Rank + 1 && TownPurse.TryPay(player, table, cost))
            {
                s_nextWorldUpgrade = Time.time + secondsForAnswer;
                s_awaited = research;
                s_awaitedRank = rank;
                research.RaiseTo(rank);
            }
        }

        public static void AddGate(CommanderTable table)
        {
            Selections.Start(table, new PlaceSelection("a gate of the town", GateSize, place => GateProblem(table, place), place =>
            {
                table.Record.Gates.Add(place);
                table.Save();
            }));
        }

        /// <param name="gate">As it is saved.</param>
        public static void RemoveGate(CommanderTable table, Vector3 gate)
        {
            table.Record.Gates.Remove(gate);
            table.Save();
        }

        public static void RemoveGates(CommanderTable table)
        {
            table.Record.Gates.Clear();
            table.Save();
        }

        public static void Hire(Player player, CommanderTable table)
        {
            if (table.Record.Settlers.Count < table.Record.Limits.MostSettlers && TryPay(player, HireCost(table)))
            {
                table.Hire();
            }
        }

        public static void Revive(Player player, CommanderTable table, long settlerId)
        {
            // Two clicks at once must not cost twice.
            bool isDead = table.Record.Find(settlerId)?.IsAlive == false;
            if (isDead && TryPay(player, ReviveCost()))
            {
                table.Revive(settlerId);
            }
        }

        public static void Spawn(CommanderTable table, long settlerId)
        {
            if (table.Record.Find(settlerId)?.IsPacked == true)
            {
                table.Spawn(settlerId);
            }
        }

        public static void ChooseCityArea(CommanderTable table)
        {
            float yaw = table.transform.eulerAngles.y;
            Selections.Start(table, new AreaSelection("Town area", table.Record.Area, yaw, LimitsFor(table.Record.Limits.LargestSize), area => CityAreaProblem(table, area), area =>
            {
                table.Record.Area = area;
                table.Save();
                table.Objects.Refresh(area);
            }));
        }

        public static void MoveTable(CommanderTable table)
        {
            Selections.Start(table, new PlaceSelection("a new place for the table", TableSize, place => TablePlaceProblem(table, place), place =>
            {
                Vector3 towardsPlayer = Player.m_localPlayer.transform.position - place;
                towardsPlayer.y = 0f;
                table.MoveTo(place, Quaternion.LookRotation(towardsPlayer.sqrMagnitude < 0.01f ? Vector3.forward : towardsPlayer));
            }));
        }

        public static void ChooseFoodChest(CommanderTable table)
        {
            Selections.Start(table, new ObjectSelection<Container>("the shared chest", chest => InCityProblem(table, chest), chest =>
            {
                table.Record.FoodChestId = ObjectId.GetOrMake(chest);
                table.Save();
            }));
        }

        public static void ChooseBed(CommanderTable table, long settlerId)
        {
            Selections.Start(table, new ObjectSelection<Bed>("a bed", bed => BedProblem(table, bed, settlerId), bed =>
            {
                table.Record.Find(settlerId).BedId = ObjectId.GetOrMake(bed);
                table.Save();
            }));
        }

        public static void ChooseChest(CommanderTable table, long settlerId)
        {
            Selections.Start(table, new ObjectSelection<Container>("a chest", chest => InCityProblem(table, chest), chest =>
            {
                table.Record.Find(settlerId).ChestId = ObjectId.GetOrMake(chest);
                table.Save();
            }));
        }

        public static void ChooseGuardPost(CommanderTable table, long settlerId)
        {
            Selections.Start(table, new GuardPostSelection(place => table.Record.Area.Contains(place) ? null : "It must be inside the town", (place, direction) =>
            {
                SettlerRecord settler = table.Record.Find(settlerId);
                settler.GuardPost = place;
                settler.GuardDirection = direction;
                settler.HasGuardPost = true;
                table.Save();
            }));
        }

        public static void ChooseWorkArea(CommanderTable table, long settlerId)
        {
            AreaRectangle before = table.Record.Find(settlerId).WorkArea;
            bool needsWater = table.Record.Find(settlerId).Job == SettlerJob.Fisherman;
            AreaLimits limits = LimitsFor(SettlersPlugin.Options.LargestWorkArea.Value);
            Selections.Start(table, new AreaSelection("Work area", before, table.transform.eulerAngles.y, limits, area => area.Equals(before) ? null : WorkAreaProblem(table, area) ?? (needsWater ? WaterProblem(area) : null), area =>
            {
                table.Record.Find(settlerId).WorkArea = area;
                table.Save();
            }));
        }

        public static void ChoosePatrol(CommanderTable table, long settlerId)
        {
            Selections.Start(table, new PatrolSelection(place => WorkPlaceProblem(table, place), places =>
            {
                SettlerRecord settler = table.Record.Find(settlerId);
                settler.PatrolPlaces.Clear();
                settler.PatrolPlaces.AddRange(places);
                table.Save();
            }));
        }

        /// <summary>For small changes of one settler.</summary>
        public static void Change(CommanderTable table, long settlerId, Action<SettlerRecord> change)
        {
            SettlerRecord settler = table.Record.Find(settlerId);
            if (settler != null)
            {
                change(settler);
                table.Save();
            }
        }

        public static void GiveBook(Player player, CommanderTable table)
        {
            ItemDrop.ItemData book = CommanderBook.Make(ObjectId.GetOrMake(table));
            if (book == null)
            {
                player.Message(MessageHud.MessageType.Center, "The book does not work in this version of the game");
            }
            else if (player.GetInventory().HaveEmptySlot())
            {
                player.GetInventory().AddItem(book);
                player.Message(MessageHud.MessageType.Center, $"You got a {CommanderBook.Title}");
            }
            else
            {
                player.Message(MessageHud.MessageType.Center, "$inventory_full");
            }
        }

        private static AreaLimits LimitsFor(float largestSize) => new AreaLimits(largestSize, SmallestSide, Mathf.Min(LongestSide, Mathf.Sqrt(largestSize) * LongestShape));

        private static string GateProblem(CommanderTable table, Vector3 place)
        {
            if (table.Record.Gates.Count >= MostGates)
            {
                return $"No more than {MostGates} gates";
            }

            return table.Record.Area.DistanceTo(place) <= FarthestGate ? null : $"More than {FarthestGate:0} m from the town";
        }

        private static string WorkPlaceProblem(CommanderTable table, Vector3 place)
        {
            float farthest = SettlersPlugin.Options.FarthestWork.Value;
            return table.Record.Area.DistanceTo(place) <= farthest ? null : $"More than {farthest:0} m from the town";
        }

        private static string CityAreaProblem(CommanderTable table, AreaRectangle area)
        {
            if (!area.Contains(table.transform.position))
            {
                return $"The {CommanderTable.Title} must be inside";
            }

            bool isInOtherCity = Cities.All.Any(other => other != table && (area.Corners().Any(corner => other.Record.Area.Contains(corner)) || other.Record.Area.Corners().Any(corner => area.Contains(corner))));
            return isInOtherCity ? "It overlaps another town" : null;
        }

        private static string WorkAreaProblem(CommanderTable table, AreaRectangle area)
        {
            return area.Corners().Select(corner => WorkPlaceProblem(table, corner)).FirstOrDefault(problem => problem != null);
        }

        private static string WaterProblem(AreaRectangle area) => FishingZone.WaterIn(area) == Heightmap.Biome.None ? "There is no deep water in it" : null;

        private static string InCityProblem(CommanderTable table, Component part) => table.Record.Area.Contains(part.transform.position) ? null : "It must be inside the town";

        private static string BedProblem(CommanderTable table, Bed bed, long settlerId)
        {
            long bedId = ObjectId.Of(bed);
            SettlerRecord user = bedId == 0L ? null : table.Record.Settlers.Find(settler => settler.BedId == bedId && settler.Id != settlerId);
            if (user != null)
            {
                return $"{user.Name} sleeps here";
            }

            bool isOfPlayer = bed.GetComponent<ZNetView>().GetZDO().GetLong(ZDOVars.s_owner) != 0L;
            return isOfPlayer ? "This bed belongs to a player" : InCityProblem(table, bed);
        }

        private static string TablePlaceProblem(CommanderTable table, Vector3 place)
        {
            if (!table.Record.Area.Contains(place))
            {
                return "It must be inside the town";
            }

            Vector3 halfSize = new Vector3(TableSize * 0.5f, TableHeight * 0.5f, TableSize * 0.5f) * 0.9f;
            Vector3 middle = place + Vector3.up * (TableHeight * 0.5f + 0.15f);
            int layers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
            bool isBlocked = Physics.OverlapBox(middle, halfSize, Quaternion.identity, layers).Any(part => part.GetComponentInParent<CommanderTable>() != table);
            return isBlocked ? "Something is in the way" : null;
        }

        private static bool TryPay(Player player, IReadOnlyList<(string Item, int Amount)> cost)
        {
            if (!CanPay(player, cost))
            {
                player.Message(MessageHud.MessageType.Center, $"You need {Describe(cost)}");
                return false;
            }

            if (!player.NoCostCheat())
            {
                cost.ToList().ForEach(part => TakeItem(player, part.Item, part.Amount));
            }

            return true;
        }

        public static void TakeItem(Player player, string prefabName, int amount) => player.GetInventory().RemoveItem(SharedName(prefabName), amount);

        public static int CountItem(Player player, string prefabName) => player.GetInventory().CountItems(SharedName(prefabName));

        private static string SharedName(string prefabName) => ObjectDB.instance.GetItemPrefab(prefabName).GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
    }
}
