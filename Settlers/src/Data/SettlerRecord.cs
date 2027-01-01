using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Data
{
    /// <summary>
    /// Everything about one settler. It is saved in the commander table and not in the settler, so a settler can never be
    /// doubled or lost: the body in the world is only made from this.
    /// </summary>
    internal sealed class SettlerRecord
    {
        private const int FormatWithTools = 2;
        private const int FormatWithFreeTime = 3;
        private const int FormatWithMoreJobs = 4;
        private const int FormatWithAbsence = 5;
        private const int FormatWithThralls = 6;
        private const int FormatWithDirections = 11;
        private const int FormatWithStyles = 12;
        private const int FormatWithTax = 13;
        private const int FormatWithHealers = 15;
        private const int FormatWithMoves = 18;

        private readonly Dictionary<SettlerJob, JobShares> _shares = new Dictionary<SettlerJob, JobShares>();

        public long Id { get; set; }

        public string Name { get; set; } = "Settler";

        public bool IsFemale { get; set; }

        public string Hair { get; set; } = string.Empty;

        public string Beard { get; set; } = string.Empty;

        public Vector3 SkinColor { get; set; } = Vector3.one;

        public Vector3 HairColor { get; set; } = Vector3.one;

        public bool IsAlive { get; set; } = true;

        /// <summary>Change it with <see cref="ChangeJob"/>.</summary>
        public SettlerJob Job { get; private set; }

        /// <summary>What the settler did before, so the player can go back to it. None when there was nothing.</summary>
        public SettlerJob LastJob { get; private set; }

        /// <summary>The number of the last day in the world that needs no tax any more.</summary>
        public long TaxedDay { get; set; }

        /// <summary>0 while no bed is chosen.</summary>
        public long BedId { get; set; }

        /// <summary>0 while no chest is chosen.</summary>
        public long ChestId { get; set; }

        /// <summary>Where a forester or farmer works. Empty while nothing is chosen.</summary>
        public AreaRectangle WorkArea { get; set; }

        public bool HasGuardPost { get; set; }

        public Vector3 GuardPost { get; set; }

        /// <summary>Which way a guard looks at the post, in degrees. Null for posts from before players could choose it.</summary>
        public float? GuardDirection { get; set; }

        /// <summary>In seconds of the world's clock.</summary>
        public double FedUntil { get; set; }

        public float MealValue { get; set; }

        /// <summary>Weapons and armour, in the format of the game's inventories. Null when there is none.</summary>
        public byte[] Gear { get; set; }

        /// <summary>What the settler has gathered but not yet put in the chest, by prefab name.</summary>
        public Dictionary<string, int> Carried { get; private set; } = new Dictionary<string, int>();

        /// <summary>What the settler works with, in the format of the game's inventories. Null when there is none.</summary>
        public byte[] Tools { get; set; }

        /// <summary>In seconds of the world's clock.</summary>
        public double DiedAt { get; set; }

        /// <summary>Whether the body still lies where the settler died.</summary>
        public bool HasFallenBody { get; set; }

        public Vector3 DeathPlace { get; set; }

        public GuardDuty Duty { get; set; }

        /// <summary>Where a guard on patrol walks, in this order. Empty for a round along the edge of the town.</summary>
        public List<Vector3> PatrolPlaces { get; private set; } = new List<Vector3>();

        /// <summary>In seconds of the world's clock.</summary>
        public double PaidUntil { get; set; }

        /// <summary>The player told the settler to stop working. The job is kept for later.</summary>
        public bool IsOffDuty { get; set; }

        /// <summary>Guards on patrol walk slowly when this is false.</summary>
        public bool DoesRunOnPatrol { get; set; }

        /// <summary>The forester plants trees and takes care of them, but fells none.</summary>
        public bool DoesOnlyPlant { get; set; }

        /// <summary>How many metres more than normal there are between planted trees.</summary>
        public float TreeSpacing { get; set; }

        /// <summary>0 while no mine is chosen.</summary>
        public long MineId { get; set; }

        /// <summary>The settler is outside the world until this time, in seconds of the world's clock. 0 when at home.</summary>
        public double AwayUntil { get; set; }

        /// <summary>The job that the settler left for, as the player can choose another one in the meantime.</summary>
        public SettlerJob TripJob { get; set; }

        /// <summary>Seconds of work, more for efficient settlers.</summary>
        public float TripWork { get; set; }

        /// <summary>Where the settler left, and comes back.</summary>
        public Vector3 TripPlace { get; set; }

        public long TripMineId { get; set; }

        /// <summary>Until when the settler's work was done, in seconds of the world's clock. 0 when nothing is known.</summary>
        public double WorkedUntil { get; set; }

        /// <summary>The guard or thrall shoots with the bow from a tool slot.</summary>
        public bool IsArcher { get; set; }

        public GuardStyle Style { get; set; }

        /// <summary>The computer of the player that the thrall is out with, by the number the game gives it until it is restarted. 0 in the town.</summary>
        public long CompanionOf { get; set; }

        public bool IsAway => AwayUntil > 0d;

        /// <summary>Left with a town that moves, and waits until the player lets the settler appear in the new one.</summary>
        public bool IsPacked { get; set; }

        /// <summary>Forgets everything that belongs to the old place. Mines are far away anyway, so they stay.</summary>
        public void LeavePlace()
        {
            BedId = 0L;
            ChestId = 0L;
            WorkArea = default;
            HasGuardPost = false;
            GuardPost = default;
            GuardDirection = null;
            PatrolPlaces.Clear();
            HasFallenBody = false;
            CompanionOf = 0L;
        }

        /// <param name="today">The number of the day. Somebody without a job pays the first tax on the next one.</param>
        public void ChangeJob(SettlerJob job, long today)
        {
            if (job == Job)
            {
                return;
            }

            LastJob = Job == SettlerJob.None ? LastJob : Job;
            Job = job;
            if (job == SettlerJob.None)
            {
                TaxedDay = System.Math.Max(TaxedDay, today);
                IsOffDuty = false;
            }
        }

        public JobShares SharesOf(SettlerJob job)
        {
            if (!_shares.TryGetValue(job, out JobShares shares))
            {
                shares = new JobShares();
                _shares[job] = shares;
            }

            return shares;
        }

        /// <param name="package">Stands at the start of a settler.</param>
        /// <param name="format">The format of the town that the settler belongs to.</param>
        public static SettlerRecord Read(ZPackage package, int format)
        {
            SettlerRecord settler = ReadFirstFormat(package);
            if (format >= FormatWithTools)
            {
                settler.ReadSecondFormat(package);
            }

            if (format >= FormatWithFreeTime)
            {
                settler.IsOffDuty = package.ReadBool();
                settler.DoesRunOnPatrol = package.ReadBool();
            }

            if (format >= FormatWithMoreJobs)
            {
                settler.ReadMoreJobs(package);
            }

            if (format >= FormatWithAbsence)
            {
                settler.WorkedUntil = package.ReadDouble();
                settler.IsArcher = package.ReadBool();
            }

            if (format >= FormatWithThralls)
            {
                settler.CompanionOf = package.ReadLong();
            }

            if (format >= FormatWithDirections)
            {
                bool hasDirection = package.ReadBool();
                float direction = package.ReadSingle();
                settler.GuardDirection = hasDirection ? direction : (float?)null;
            }

            if (format >= FormatWithStyles)
            {
                settler.Style = package.ReadBool() ? GuardStyle.Defensive : GuardStyle.Aggressive;
            }

            if (format >= FormatWithTax)
            {
                settler.LastJob = (SettlerJob)package.ReadInt();
                settler.TaxedDay = package.ReadLong();
            }

            if (format >= FormatWithHealers)
            {
                settler.Style = package.ReadBool() ? GuardStyle.Healer : settler.Style;
            }

            if (format >= FormatWithMoves)
            {
                settler.IsPacked = package.ReadBool();
            }

            // Those without a job have nothing to stop.
            settler.IsOffDuty &= settler.Job != SettlerJob.None;

            return settler;
        }

        private static SettlerRecord ReadFirstFormat(ZPackage package)
        {
            SettlerRecord settler = new SettlerRecord
            {
                Id = package.ReadLong(),
                Name = package.ReadString(),
                IsFemale = package.ReadBool(),
                Hair = package.ReadString(),
                Beard = package.ReadString(),
                SkinColor = package.ReadVector3(),
                HairColor = package.ReadVector3(),
                IsAlive = package.ReadBool(),
                Job = (SettlerJob)package.ReadInt(),
                BedId = package.ReadLong(),
                ChestId = package.ReadLong(),
                WorkArea = AreaFormat.Read(package),
                HasGuardPost = package.ReadBool(),
                GuardPost = package.ReadVector3(),
                FedUntil = package.ReadDouble(),
                MealValue = package.ReadSingle(),
                Gear = ReadItems(package),
            };
            settler.SharesOf(SettlerJob.Forester).Amounts = PercentShares.Normalized(ReadAmounts(package));
            settler.Carried = ReadAmounts(package);
            return settler;
        }

        public void Write(ZPackage package)
        {
            package.Write(Id);
            package.Write(Name);
            package.Write(IsFemale);
            package.Write(Hair);
            package.Write(Beard);
            package.Write(SkinColor);
            package.Write(HairColor);
            package.Write(IsAlive);
            package.Write((int)Job);
            package.Write(BedId);
            package.Write(ChestId);
            AreaFormat.Write(package, WorkArea);
            package.Write(HasGuardPost);
            package.Write(GuardPost);
            package.Write(FedUntil);
            package.Write(MealValue);
            package.Write(Gear ?? new byte[0]);
            WriteAmounts(package, SharesOf(SettlerJob.Forester).Amounts);
            WriteAmounts(package, Carried);
            WriteSecondFormat(package);
            package.Write(IsOffDuty);
            package.Write(DoesRunOnPatrol);
            WriteMoreJobs(package);
            package.Write(WorkedUntil);
            package.Write(IsArcher);
            package.Write(CompanionOf);
            package.Write(GuardDirection.HasValue);
            package.Write(GuardDirection ?? 0f);
            package.Write(Style == GuardStyle.Defensive);
            package.Write((int)LastJob);
            package.Write(TaxedDay);
            package.Write(Style == GuardStyle.Healer);
            package.Write(IsPacked);
        }

        private void ReadMoreJobs(ZPackage package)
        {
            DoesOnlyPlant = package.ReadBool();
            TreeSpacing = package.ReadSingle();
            MineId = package.ReadLong();
            AwayUntil = package.ReadDouble();
            TripJob = (SettlerJob)package.ReadInt();
            TripWork = package.ReadSingle();
            TripPlace = package.ReadVector3();
            TripMineId = package.ReadLong();
            int count = package.ReadInt();
            for (int i = 0; i < count; i++)
            {
                SettlerJob job = (SettlerJob)package.ReadInt();
                Dictionary<string, int> amounts = ReadAmounts(package);
                _shares[job] = new JobShares(amounts, new HashSet<string>(ReadMany(package, () => package.ReadString())));
            }
        }

        private void WriteMoreJobs(ZPackage package)
        {
            package.Write(DoesOnlyPlant);
            package.Write(TreeSpacing);
            package.Write(MineId);
            package.Write(AwayUntil);
            package.Write((int)TripJob);
            package.Write(TripWork);
            package.Write(TripPlace);
            package.Write(TripMineId);
            List<KeyValuePair<SettlerJob, JobShares>> others = _shares.Where(shares => shares.Key != SettlerJob.Forester).ToList();
            package.Write(others.Count);
            foreach (KeyValuePair<SettlerJob, JobShares> shares in others)
            {
                package.Write((int)shares.Key);
                WriteAmounts(package, shares.Value.Amounts);
                WriteNames(package, shares.Value.Locked);
            }
        }

        private void ReadSecondFormat(ZPackage package)
        {
            SharesOf(SettlerJob.Forester).Locked = new HashSet<string>(ReadMany(package, () => package.ReadString()));
            Tools = ReadItems(package);
            DiedAt = package.ReadDouble();
            HasFallenBody = package.ReadBool();
            DeathPlace = package.ReadVector3();
            Duty = (GuardDuty)package.ReadInt();
            PatrolPlaces = ReadMany(package, () => package.ReadVector3());
            PaidUntil = package.ReadDouble();
        }

        private void WriteSecondFormat(ZPackage package)
        {
            WriteNames(package, SharesOf(SettlerJob.Forester).Locked);
            package.Write(Tools ?? new byte[0]);
            package.Write(DiedAt);
            package.Write(HasFallenBody);
            package.Write(DeathPlace);
            package.Write((int)Duty);
            package.Write(PatrolPlaces.Count);
            PatrolPlaces.ForEach(place => package.Write(place));
            package.Write(PaidUntil);
        }

        private static void WriteNames(ZPackage package, ICollection<string> names)
        {
            package.Write(names.Count);
            names.ToList().ForEach(name => package.Write(name));
        }

        private static List<T> ReadMany<T>(ZPackage package, System.Func<T> read)
        {
            int count = package.ReadInt();
            return Enumerable.Range(0, count).Select(_ => read()).ToList();
        }

        private static byte[] ReadItems(ZPackage package)
        {
            byte[] items = package.ReadByteArray();
            return items.Length == 0 ? null : items;
        }

        private static Dictionary<string, int> ReadAmounts(ZPackage package)
        {
            int count = package.ReadInt();
            return Enumerable.Range(0, count).Select(_ => (Name: package.ReadString(), Amount: package.ReadInt())).ToDictionary(entry => entry.Name, entry => entry.Amount);
        }

        private static void WriteAmounts(ZPackage package, Dictionary<string, int> amounts)
        {
            package.Write(amounts.Count);
            foreach (KeyValuePair<string, int> entry in amounts)
            {
                package.Write(entry.Key);
                package.Write(entry.Value);
            }
        }
    }
}
