using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Data
{
    /// <summary>Everything the commander table saves. A newer format gets a new number, and old ones must still be read.</summary>
    internal sealed class CityRecord
    {
        private const int Format = 18;
        private const int FormatWithResearch = 5;
        private const int FormatWithEfficiency = 6;
        private const int FormatWithUpgrades = 7;
        private const int FormatWithArms = 8;
        private const int FormatWithTactics = 9;
        private const int FormatWithWalks = 10;
        private const int FormatWithTrolls = 12;
        private const int FormatWithDoors = 13;
        private const int FormatWithSmith = 14;
        private const int FormatWithHealers = 15;
        private const int FormatWithDefensiveMeasures = 16;
        private const int FormatWithGrowth = 17;
        private const int FormatWithMoves = 18;
        private const int FirstResearchLevel = 1;

        private readonly Dictionary<SettlerJob, int> _research = new Dictionary<SettlerJob, int>();
        private readonly Dictionary<SettlerJob, int> _efficiency = new Dictionary<SettlerJob, int>();

        public string Name { get; set; } = "Town";

        /// <summary>The player may have left the name empty.</summary>
        public string Title => string.IsNullOrWhiteSpace(Name) ? "Town" : Name;

        public int Level { get; set; } = 1;

        public AreaRectangle Area { get; set; }

        /// <summary>0 while no chest is chosen.</summary>
        public long FoodChestId { get; set; }

        public List<SettlerRecord> Settlers { get; private set; } = new List<SettlerRecord>();

        /// <summary>0 without any upgrade.</summary>
        public int TravelLevel { get; set; }

        /// <summary>Whether guards and thralls may fight with a bow.</summary>
        public bool HasGuardBows { get; set; }

        /// <summary>Warns before a raid, and allows the warning bell.</summary>
        public bool HasScout { get; set; }

        /// <summary>Everybody can be told to fight during a raid.</summary>
        public bool HasCallToArms { get; set; }

        /// <summary>The time of the world when everybody was told to fight.</summary>
        public double CalledToArmsAt { get; set; } = ArmsRules.Never;

        /// <summary>Whether settlers know how to fight Fuling Berserkers.</summary>
        public bool HasBruteTactics { get; set; }

        /// <summary>Whether settlers know how to fight trolls.</summary>
        public bool HasTrollTactics { get; set; }

        /// <summary>Whether ballistas leave players and settlers alone.</summary>
        public bool HasBallistaDefence { get; set; }

        /// <summary>Only of old towns: now the whole world shares it, see <c>DefensiveMeasures</c>.</summary>
        public int DoorLevel { get; set; }

        /// <summary>Only of old towns: now the whole world shares it, see <c>DefensiveMeasures</c>.</summary>
        public int DefensiveLevel { get; set; }

        /// <summary>How well everybody uses their armour. 0 without any upgrade.</summary>
        public int ArmourLevel { get; set; }

        /// <summary>How much harder everybody hits. 0 without any upgrade.</summary>
        public int DamageLevel { get; set; }

        /// <summary>How much more stamina guards and thralls have. 0 without any upgrade.</summary>
        public int StaminaLevel { get; set; }

        /// <summary>Whether guards can be told to revive dead settlers.</summary>
        public bool HasHealer { get; set; }

        /// <summary>Raiders come from outside of these, when there are any.</summary>
        public List<Vector3> Gates { get; private set; } = new List<Vector3>();

        public MerchantVisit Merchant { get; private set; } = new MerchantVisit();

        /// <summary>Whether the town may be twice as large.</summary>
        public bool HasLandnam { get; set; }

        /// <summary>Whether the great feast brought room for more settlers.</summary>
        public bool HasVeizla { get; set; }

        /// <summary>The time of the world when the player told everybody to move to another place. 0 normally.</summary>
        public double LeavingSince { get; set; }

        /// <summary>The player who gets the town with the next table.</summary>
        public long MovedBy { get; set; }

        public bool IsLeaving => LeavingSince > 0d;

        public CityLevel Limits => CityLevels.At(Level).With(HasLandnam, HasVeizla);

        /// <summary>Only the area, which is at the same place in all formats.</summary>
        /// <param name="saved">Can be null for a new table.</param>
        public static AreaRectangle ReadArea(byte[] saved)
        {
            if (saved == null || saved.Length == 0)
            {
                return default;
            }

            ZPackage package = new ZPackage(saved);
            package.ReadInt();
            package.ReadInt();
            return AreaFormat.Read(package);
        }

        public static CityRecord Read(byte[] saved)
        {
            ZPackage package = new ZPackage(saved);
            int format = package.ReadInt();
            if (format > Format)
            {
                throw new System.IO.InvalidDataException($"The town was saved by a newer version of the mod (format {format}).");
            }

            CityRecord city = new CityRecord { Level = package.ReadInt(), Area = AreaFormat.Read(package), FoodChestId = package.ReadLong() };
            int count = package.ReadInt();
            city.Settlers = Enumerable.Range(0, count).Select(_ => SettlerRecord.Read(package, format)).ToList();
            if (format >= FormatWithResearch)
            {
                city.ReadResearch(package);
            }

            if (format >= FormatWithEfficiency)
            {
                city.TravelLevel = package.ReadInt();
                ReadLevels(package, city._efficiency);
            }
            else
            {
                city.TurnOldLevelsIntoRanks();
            }

            if (format >= FormatWithUpgrades)
            {
                city.ReadUpgrades(package);
            }
            else
            {
                // Those who already had archers keep them.
                city.HasGuardBows = city.Settlers.Any(settler => settler.IsArcher);
            }

            if (format >= FormatWithArms)
            {
                city.HasCallToArms = package.ReadBool();
                city.CalledToArmsAt = package.ReadDouble();
            }

            if (format >= FormatWithTactics)
            {
                city.HasBruteTactics = package.ReadBool();
            }

            if (format >= FormatWithWalks)
            {
                city.Merchant.ReadWalk(package);
            }

            if (format >= FormatWithTrolls)
            {
                city.HasTrollTactics = package.ReadBool();
            }

            if (format >= FormatWithDoors)
            {
                city.HasBallistaDefence = package.ReadBool();
                city.DoorLevel = package.ReadInt();
            }

            if (format >= FormatWithSmith)
            {
                city.ArmourLevel = package.ReadInt();
                city.DamageLevel = package.ReadInt();
            }
            else
            {
                city.TurnFighterRanksIntoLevels();
            }

            if (format >= FormatWithHealers)
            {
                city.HasHealer = package.ReadBool();
            }

            if (format >= FormatWithDefensiveMeasures)
            {
                city.DefensiveLevel = package.ReadInt();
            }

            if (format >= FormatWithGrowth)
            {
                city.HasLandnam = package.ReadBool();
                city.HasVeizla = package.ReadBool();
            }

            if (format >= FormatWithMoves)
            {
                city.LeavingSince = package.ReadDouble();
                city.MovedBy = package.ReadLong();
            }

            return city;
        }

        public byte[] ToBytes()
        {
            ZPackage package = new ZPackage();
            package.Write(Format);
            package.Write(Level);
            AreaFormat.Write(package, Area);
            package.Write(FoodChestId);
            package.Write(Settlers.Count);
            Settlers.ForEach(settler => settler.Write(package));
            package.Write(Name);
            WriteLevels(package, _research);
            package.Write(TravelLevel);
            WriteLevels(package, _efficiency);
            WriteUpgrades(package);
            package.Write(HasCallToArms);
            package.Write(CalledToArmsAt);
            package.Write(HasBruteTactics);
            Merchant.WriteWalk(package);
            package.Write(HasTrollTactics);
            package.Write(HasBallistaDefence);
            package.Write(DoorLevel);
            package.Write(ArmourLevel);
            package.Write(DamageLevel);
            package.Write(HasHealer);
            package.Write(DefensiveLevel);
            package.Write(HasLandnam);
            package.Write(HasVeizla);
            package.Write(LeavingSince);
            package.Write(MovedBy);
            return package.GetArray();
        }

        public SettlerRecord Find(long settlerId) => Settlers.Find(settler => settler.Id == settlerId);

        /// <returns>From 1.</returns>
        public int LevelOf(SettlerJob job) => _research.TryGetValue(job, out int level) ? level : FirstResearchLevel;

        public void RaiseLevel(SettlerJob job) => _research[job] = LevelOf(job) + 1;

        /// <summary>How often the work of a profession was made better.</summary>
        /// <returns>0 without any upgrade.</returns>
        public int EfficiencyOf(SettlerJob job) => _efficiency.TryGetValue(job, out int rank) ? rank : 0;

        public void RaiseEfficiency(SettlerJob job) => _efficiency[job] = EfficiencyOf(job) + 1;

        /// <summary>Forgets everything that belongs to the old place.</summary>
        public void LeavePlace()
        {
            LeavingSince = 0d;
            Area = default;
            FoodChestId = 0L;
            CalledToArmsAt = ArmsRules.Never;
            Gates.Clear();
            Merchant = new MerchantVisit();
            Settlers.ForEach(settler => settler.LeavePlace());
        }

        /// <summary>As a new town. The settlers and the area stay, also when they are more than the first level allows.</summary>
        public void RemoveUpgrades()
        {
            Level = 1;
            TravelLevel = 0;
            _research.Clear();
            _efficiency.Clear();
            StaminaLevel = 0;
            HasHealer = false;
            HasGuardBows = false;
            HasScout = false;
            HasCallToArms = false;
            HasBruteTactics = false;
            HasTrollTactics = false;
            HasBallistaDefence = false;
            DoorLevel = 0;
            DefensiveLevel = 0;
            HasLandnam = false;
            HasVeizla = false;
            ArmourLevel = 0;
            DamageLevel = 0;
            CalledToArmsAt = ArmsRules.Never;
            Settlers.ForEach(settler =>
            {
                settler.IsArcher = false;
                settler.Style = settler.Style == GuardStyle.Healer ? GuardStyle.Defensive : settler.Style;
            });
        }

        private void ReadUpgrades(ZPackage package)
        {
            // Until format 14 guards and thralls each had an own upgrade. The better one counts for both.
            Dictionary<SettlerJob, int> stamina = new Dictionary<SettlerJob, int>();
            ReadLevels(package, stamina);
            StaminaLevel = stamina.Values.DefaultIfEmpty(0).Max();
            HasGuardBows = package.ReadBool();
            HasScout = package.ReadBool();
            int gates = package.ReadInt();
            Gates = Enumerable.Range(0, gates).Select(_ => package.ReadVector3()).ToList();
            Merchant = MerchantVisit.Read(package);
        }

        private void WriteUpgrades(ZPackage package)
        {
            WriteLevels(package, new Dictionary<SettlerJob, int> { [SettlerJob.Guard] = StaminaLevel });
            package.Write(HasGuardBows);
            package.Write(HasScout);
            package.Write(Gates.Count);
            Gates.ForEach(gate => package.Write(gate));
            Merchant.Write(package);
        }

        private void ReadResearch(ZPackage package)
        {
            Name = package.ReadString();
            ReadLevels(package, _research);
        }

        private void TurnOldLevelsIntoRanks()
        {
            foreach (SettlerJob job in _research.Keys.Where(job => !ProfessionCosts.HasLevels(job.ToString())).ToList())
            {
                _efficiency[job] = ProfessionCosts.RankForOldLevel(job.ToString(), _research[job]);
                _research.Remove(job);
            }
        }

        /// <summary>Until format 13 guards and thralls each had one upgrade for damage and health. The better one counts for both new ones.</summary>
        private void TurnFighterRanksIntoLevels()
        {
            int best = System.Math.Min(UpgradeCosts.HighestSmith, System.Math.Max(EfficiencyOf(SettlerJob.Guard), EfficiencyOf(SettlerJob.Thrall)));
            ArmourLevel = best;
            DamageLevel = best;
            _efficiency.Remove(SettlerJob.Guard);
            _efficiency.Remove(SettlerJob.Thrall);
        }

        private static void ReadLevels(ZPackage package, Dictionary<SettlerJob, int> levels)
        {
            int count = package.ReadInt();
            for (int i = 0; i < count; i++)
            {
                SettlerJob job = (SettlerJob)package.ReadInt();
                levels[job] = package.ReadInt();
            }
        }

        private static void WriteLevels(ZPackage package, Dictionary<SettlerJob, int> levels)
        {
            package.Write(levels.Count);
            foreach (KeyValuePair<SettlerJob, int> level in levels)
            {
                package.Write((int)level.Key);
                package.Write(level.Value);
            }
        }
    }
}
