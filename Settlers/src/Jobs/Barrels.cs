using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>The fermenters, beehives, birds' nests and sap extractors of a town, used in the same way as players use them, but with a chest.</summary>
    internal static class Barrels
    {
        private const float NeededCover = 0.7f;
        private const double ShortestBrewing = 60d;

        /// <returns>The mash in it, as a number, or 0.</returns>
        public static int ContentOf(Fermenter fermenter) => DataOf(fermenter).GetInt(ZDOVars.s_content);

        public static bool IsReady(Fermenter fermenter) => ContentOf(fermenter) != 0 && ReadyAt(fermenter) < ZNet.instance.GetTimeSeconds();

        /// <summary>The game starts all over again without a roof, or in the wind.</summary>
        public static bool IsSheltered(Fermenter fermenter)
        {
            Cover.GetCoverForPoint(fermenter.m_roofCheckPoint.position, out float cover, out bool isUnderRoof);
            return isUnderRoof && cover >= NeededCover;
        }

        /// <returns>In seconds of the world's clock. The brewing takes as long as for players.</returns>
        public static double ReadyAt(Fermenter fermenter) => new System.TimeSpan(DataOf(fermenter).GetLong(ZDOVars.s_startTime)).TotalSeconds + System.Math.Max(ShortestBrewing, fermenter.m_fermentationDuration);

        /// <param name="time">When it was filled, in seconds of the world's clock.</param>
        public static void Fill(Fermenter fermenter, Mead mead, double time)
        {
            ZDO data = OwnedDataOf(fermenter);
            data.Set(ZDOVars.s_content, mead.Mash.Name.GetStableHashCode());
            data.Set(ZDOVars.s_startTime, System.TimeSpan.FromSeconds(time).Ticks);
            data.Set(ZDOVars.s_cheatedQueued, false);
            fermenter.m_addedEffects.Create(fermenter.transform.position, fermenter.transform.rotation);
        }

        /// <summary>Takes out what is ready.</summary>
        /// <param name="yield">1 for the normal amount.</param>
        public static void Empty(Fermenter fermenter, Dictionary<string, int> carried, float yield)
        {
            Mead mead = Meads.FromMash(ContentOf(fermenter));
            ZDO data = OwnedDataOf(fermenter);
            data.Set(ZDOVars.s_content, 0);
            data.Set(ZDOVars.s_startTime, 0L);
            fermenter.m_tapEffects.Create(fermenter.transform.position, fermenter.transform.rotation);
            if (mead != null)
            {
                Goods.Add(carried, mead.Name, WorkMath.WholeAmount(mead.Amount * yield, Random.value));
            }
        }

        public static int HoneyIn(Beehive hive) => DataOf(hive).GetInt(ZDOVars.s_level);

        public static void TakeHoney(Beehive hive, Dictionary<string, int> carried, float yield)
        {
            AddHoney(hive, carried, HoneyIn(hive) * yield);
            OwnedDataOf(hive).Set(ZDOVars.s_level, 0);
            hive.m_spawnEffect.Create(hive.m_spawnPoint.position, Quaternion.identity);
        }

        /// <summary>What the bees made in a time without anybody near, when the hive was emptied often enough.</summary>
        public static void TakeHoneyOf(Beehive hive, float seconds, Dictionary<string, int> carried, float yield)
        {
            bool isHappy = (Heightmap.FindBiome(hive.transform.position) & hive.m_biome) != 0 && IsOpenAir(hive);
            if (isHappy)
            {
                // What is in the hive now was made in the same time, or was there before.
                AddHoney(hive, carried, Mathf.Max(HoneyIn(hive), seconds / Mathf.Max(1f, hive.m_secPerUnit)) * yield);
                ZDO data = OwnedDataOf(hive);
                data.Set(ZDOVars.s_level, 0);
                data.Set(ZDOVars.s_lastTime, ZNet.instance.GetTime().Ticks);
            }
        }

        public static int SapIn(SapCollector extractor) => DataOf(extractor).GetInt(ZDOVars.s_level);

        public static void TakeSap(SapCollector extractor, Dictionary<string, int> carried, float yield)
        {
            AddSap(extractor, carried, SapIn(extractor) * yield);
            OwnedDataOf(extractor).Set(ZDOVars.s_level, 0);
            extractor.m_spawnEffect.Create(extractor.m_spawnPoint.position, Quaternion.identity);
        }

        /// <summary>What came out in a time without anybody near, when the extractor was emptied often enough. The root must also fill up again.</summary>
        public static void TakeSapOf(SapCollector extractor, float seconds, Dictionary<string, int> carried, float yield)
        {
            const float reach = 0.2f;
            ResourceRoot root = Physics.OverlapSphere(extractor.transform.position, reach).Select(part => part.GetComponentInParent<ResourceRoot>()).FirstOrDefault(found => found != null);
            if (root != null)
            {
                float each = Mathf.Min(1f / Mathf.Max(1f, extractor.m_secPerUnit), root.m_regenPerSec);
                AddSap(extractor, carried, Mathf.Max(SapIn(extractor), seconds * each) * yield);
                ZDO data = OwnedDataOf(extractor);
                data.Set(ZDOVars.s_level, 0);
                data.Set(ZDOVars.s_lastTime, ZNet.instance.GetTime().Ticks);
            }
        }

        private static bool IsOpenAir(Beehive hive)
        {
            if (hive.m_maxCover <= 0f)
            {
                return true;
            }

            Cover.GetCoverForPoint(hive.m_coverPoint.position, out float cover, out bool _);
            return cover < hive.m_maxCover;
        }

        private static void AddHoney(Beehive hive, Dictionary<string, int> carried, float amount) => Add(hive.m_honeyItem, carried, amount);

        private static void AddSap(SapCollector extractor, Dictionary<string, int> carried, float amount) => Add(extractor.m_spawnItem, carried, amount);

        private static void Add(ItemDrop item, Dictionary<string, int> carried, float amount)
        {
            int each = Game.instance.ScaleDrops(item.m_itemData, 1);
            Goods.Add(carried, item.name, WorkMath.WholeAmount(amount * each, Random.value));
        }

        private static ZDO DataOf(Component part) => part.GetComponent<ZNetView>().GetZDO();

        private static ZDO OwnedDataOf(Component part)
        {
            part.GetComponent<ZNetView>().ClaimOwnership();
            return DataOf(part);
        }
    }
}
