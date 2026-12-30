using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Data
{
    /// <summary>When the merchant is in the town, where the cart stands, and what was traded during this visit.</summary>
    internal sealed class MerchantVisit
    {
        /// <summary>In seconds of the world. 0 before the first visit was planned.</summary>
        public double ArrivesAt { get; set; }

        /// <summary>In seconds of the world. 0 while the merchant is not here.</summary>
        public double LeavesAt { get; set; }

        public Vector3 Place { get; set; }

        public float Yaw { get; set; }

        /// <summary>Decides the goods of this visit, so that all players see the same.</summary>
        public int Seed { get; set; }

        /// <summary>The coins that the merchant paid out, less those that players paid. Below 0 when the merchant earned more.</summary>
        public int CoinsPaid { get; set; }

        /// <summary>How many of each prefab were bought from the merchant, and sold to them.</summary>
        public Dictionary<string, int> Bought { get; } = new Dictionary<string, int>();

        public Dictionary<string, int> Sold { get; } = new Dictionary<string, int>();

        /// <summary>In or beside the town, or on the way in.</summary>
        public bool IsHere => LeavesAt > 0d;

        /// <summary>Walks away, or looks for a way out. No trade any more.</summary>
        public bool IsLeaving { get; private set; }

        /// <summary>In seconds of the world. Everybody works out from this where the merchant is now.</summary>
        public double WalkStartsAt { get; private set; }

        /// <summary>The way in, or the way out while leaving. Empty when there is none.</summary>
        public WalkedWay Way { get; private set; } = new WalkedWay(new Vector3[0]);

        /// <summary>For the part of the town record that came later.</summary>
        public void ReadWalk(ZPackage package)
        {
            IsLeaving = package.ReadBool();
            WalkStartsAt = package.ReadDouble();
            int count = package.ReadInt();
            Way = new WalkedWay(Enumerable.Range(0, count).Select(_ => package.ReadVector3()).ToList());
        }

        public void WriteWalk(ZPackage package)
        {
            package.Write(IsLeaving);
            package.Write(WalkStartsAt);
            package.Write(Way.Points.Count);
            foreach (Vector3 point in Way.Points)
            {
                package.Write(point);
            }
        }

        public static MerchantVisit Read(ZPackage package)
        {
            MerchantVisit visit = new MerchantVisit
            {
                ArrivesAt = package.ReadDouble(),
                LeavesAt = package.ReadDouble(),
                Place = package.ReadVector3(),
                Yaw = package.ReadSingle(),
                Seed = package.ReadInt(),
                CoinsPaid = package.ReadInt(),
            };
            ReadAmounts(package, visit.Bought);
            ReadAmounts(package, visit.Sold);
            return visit;
        }

        public void Write(ZPackage package)
        {
            package.Write(ArrivesAt);
            package.Write(LeavesAt);
            package.Write(Place);
            package.Write(Yaw);
            package.Write(Seed);
            package.Write(CoinsPaid);
            WriteAmounts(package, Bought);
            WriteAmounts(package, Sold);
        }

        /// <param name="way">Ends at the place.</param>
        public void Start(double now, double leavesAt, Vector3 place, float yaw, IEnumerable<Vector3> way, int seed)
        {
            WalkStartsAt = now;
            Way = new WalkedWay(way);
            IsLeaving = false;
            LeavesAt = leavesAt;
            Place = place;
            Yaw = yaw;
            Seed = seed;
            CoinsPaid = 0;
            Bought.Clear();
            Sold.Clear();
        }

        public void End(double comesBackAt)
        {
            LeavesAt = 0d;
            ArrivesAt = comesBackAt;
            IsLeaving = true;
            WalkStartsAt = 0d;
            Way = new WalkedWay(new Vector3[0]);
        }

        public void StartWalkOut(double now, IEnumerable<Vector3> way)
        {
            WalkStartsAt = now;
            Way = new WalkedWay(way);
        }

        /// <summary>The merchant is out of sight, or stuck.</summary>
        public void Disappear() => IsLeaving = false;

        private static void ReadAmounts(ZPackage package, Dictionary<string, int> amounts)
        {
            int count = package.ReadInt();
            for (int i = 0; i < count; i++)
            {
                string name = package.ReadString();
                amounts[name] = package.ReadInt();
            }
        }

        private static void WriteAmounts(ZPackage package, Dictionary<string, int> amounts)
        {
            package.Write(amounts.Count);
            foreach (KeyValuePair<string, int> amount in amounts)
            {
                package.Write(amount.Key);
                package.Write(amount.Value);
            }
        }
    }
}
