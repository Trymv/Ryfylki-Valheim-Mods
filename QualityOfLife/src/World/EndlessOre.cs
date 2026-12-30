using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>
    /// Copper and silver rocks as one supply. In the game a rock has many parts that each break and give ore. Here every
    /// hit takes from the sum of all parts, wherever it lands, and the rock breaks when nothing is left. The amount of
    /// ore is the same.
    /// </summary>
    internal static class EndlessOre
    {
        private const float DropDistance = 1f;
        private const string LeftData = "ryfylki.oreLeft";
        private static readonly HashSet<string> s_ores = new HashSet<string> { "CopperOre", "SilverOre" };

        private static bool IsOreRock(MineRock5 rock)
        {
            return QualityOfLifePlugin.Options.EndlessOre.Value && rock.m_dropItems.m_drops.Exists(drop => drop.m_item != null && s_ores.Contains(drop.m_item.name));
        }

        private static float PartHealth(MineRock5 rock) => rock.m_health + (Game.m_worldLevel * rock.m_health * Game.instance.m_worldLevelMineHPMultiplier);

        /// <summary>A rock that was mined in the normal way before counts only the parts that are left.</summary>
        private static float ReadLeft(MineRock5 rock, ZDO data, List<float> parts)
        {
            float left = data.GetFloat(LeftData, -1f);
            return left >= 0f ? left : parts.Sum(health => Mathf.Clamp(health, 0f, PartHealth(rock)));
        }

        private static void Mine(MineRock5 rock, ZDO data, List<float> parts, HitData hit, float damage, Vector3 point)
        {
            float before = ReadLeft(rock, data, parts);
            float after = Mathf.Max(0f, before - damage);
            data.Set(LeftData, after);
            rock.m_hitEffect.Create(point, Quaternion.identity);
            Player.GetClosestPlayer(point, 10f)?.AddNoise(100f);
            int partsMined = Mathf.CeilToInt(before / PartHealth(rock)) - Mathf.CeilToInt(after / PartHealth(rock));
            Player miner = hit.GetAttacker() as Player;
            bool isCheated = miner != null && miner.GetInventory().CheatedDamagingItemEquipped();
            CountStatistics(rock, miner, partsMined, isCheated);
            for (int i = 0; i < partsMined; i++)
            {
                DropOre(rock, FindDropPlace(miner, hit, point), isCheated);
            }

            if (after <= 0f)
            {
                rock.m_destroyedEffect.Create(point, Quaternion.identity);
                rock.GetComponent<ZNetView>().Destroy();
            }
        }

        private static void CountStatistics(MineRock5 rock, Player miner, int partsMined, bool isCheated)
        {
            if (miner == null || miner != Player.m_localPlayer)
            {
                return;
            }

            Game.instance.IncrementPlayerStat(PlayerStatType.MineHits, 1f, isCheated);
            if (partsMined <= 0)
            {
                return;
            }

            Game.instance.IncrementPlayerStat(PlayerStatType.Mines, partsMined, isCheated);
            if (Enum.TryParse($"MineTier{rock.m_minToolTier}", out PlayerStatType tier))
            {
                Game.instance.IncrementPlayerStat(tier, partsMined, isCheated);
            }
        }

        /// <summary>The rock stays whole, so ore inside it would be stuck. It lands at the miner instead.</summary>
        private static Vector3 FindDropPlace(Player miner, HitData hit, Vector3 point)
        {
            return miner != null ? miner.GetCenterPoint() : point - (hit.m_dir.normalized * DropDistance) + Vector3.up;
        }

        private static void DropOre(MineRock5 rock, Vector3 point, bool isCheated)
        {
            foreach (GameObject drop in rock.m_dropItems.GetDropList())
            {
                GameObject item = Object.Instantiate(drop, point + (Random.insideUnitSphere * 0.3f), Quaternion.identity);
                ItemDrop.OnCreateNew(item, isCheated);
            }
        }

        [HarmonyPatch(typeof(MineRock5), "DamageArea")]
        internal static class DamagePatch
        {
            private static bool Prefix(MineRock5 __instance, int hitAreaIndex, HitData hit, ref bool __result)
            {
                ZDO data = GameAccess.SavedData(__instance);
                if (data == null || !IsOreRock(__instance))
                {
                    return true;
                }

                __result = false;
                GameAccess.LoadRockHealth(__instance);
                List<float> parts = GameAccess.RockParts(__instance);
                bool isPart = hitAreaIndex >= 0 && hitAreaIndex < parts.Count;
                if (!isPart || hit.m_hitType == HitData.HitType.Structural)
                {
                    return false;
                }

                hit.ApplyResistance(__instance.m_damageModifiers, out HitData.DamageModifier modifier);
                float damage = hit.GetTotalDamage();
                Vector3 point = hit.m_point;
                bool isTooHard = !hit.CheckToolTier(__instance.m_minToolTier);
                DamageText.instance.ShowText(isTooHard ? DamageText.TextType.TooHard : TextFor(modifier), point, isTooHard ? 0f : damage);
                if (!isTooHard && damage > 0f)
                {
                    Mine(__instance, data, parts, hit, damage, point);
                }

                return false;
            }

            private static DamageText.TextType TextFor(HitData.DamageModifier modifier)
            {
                switch (modifier)
                {
                    case HitData.DamageModifier.Resistant:
                    case HitData.DamageModifier.VeryResistant:
                        return DamageText.TextType.Resistant;
                    case HitData.DamageModifier.Weak:
                    case HitData.DamageModifier.VeryWeak:
                        return DamageText.TextType.Weak;
                    case HitData.DamageModifier.Immune:
                        return DamageText.TextType.Immune;
                    default:
                        return DamageText.TextType.Normal;
                }
            }
        }

        [HarmonyPatch(typeof(MineRock5), nameof(MineRock5.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(MineRock5 __instance, ref string __result)
            {
                ZDO data = GameAccess.SavedData(__instance);
                List<float> parts = data != null && IsOreRock(__instance) ? GameAccess.RockParts(__instance) : new List<float>();
                if (parts.Count > 0)
                {
                    float part = ReadLeft(__instance, data, parts) / (parts.Count * PartHealth(__instance));
                    __result += $"\n~{Mathf.CeilToInt(part * 100f)} % left";
                }
            }
        }
    }
}
