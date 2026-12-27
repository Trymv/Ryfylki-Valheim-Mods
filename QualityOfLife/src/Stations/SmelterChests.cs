using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>Smelters and kilns that work with the chests around them.</summary>
    internal static class SmelterChests
    {
        private const int MostAtOnce = 10;

        [HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
        internal static class TakePatch
        {
            private static void Postfix(Smelter __instance)
            {
                if (!QualityOfLifePlugin.Options.SmeltersTake.Value || Player.m_localPlayer == null || !SmelterKind.IsSmelterOrKiln(__instance) || !GameAccess.IsOwner(__instance))
                {
                    return;
                }

                int oreRoom = __instance.m_maxOre - GameAccess.GetQueueSize(__instance);
                int fuelRoom = Mathf.FloorToInt(__instance.m_maxFuel - GameAccess.GetFuel(__instance));
                if (oreRoom <= 0 && fuelRoom <= 0)
                {
                    return;
                }

                List<Container> chests = NearbyChests.Around(__instance.transform.position);
                TakeOre(__instance, chests, Mathf.Min(MostAtOnce, oreRoom));
                TakeFuel(__instance, chests, Mathf.Min(MostAtOnce, fuelRoom));
            }

            private static void TakeOre(Smelter smelter, List<Container> chests, int most)
            {
                ItemDrop ore = SmelterKind.IsKiln(smelter) ? SmelterKind.NormalWoodOf(smelter) : SmelterKind.UsableOres(smelter).Find(item => CountIn(chests, item) > 0);
                int amount = ore == null ? 0 : Mathf.Min(most, SmelterKind.IsKiln(smelter) ? SpareWood(smelter, ore, chests) : CountIn(chests, ore));
                int taken = amount > 0 ? ChestStock.TakeFrom(chests, SmelterKind.NameOf(ore), amount) : 0;
                for (int i = 0; i < taken; i++)
                {
                    GameAccess.QueueOre(smelter, ore.name, false);
                }
            }

            private static int SpareWood(Smelter kiln, ItemDrop wood, List<Container> chests)
            {
                QualityOptions options = QualityOfLifePlugin.Options;
                bool isEnoughCoal = CountIn(chests, SmelterKind.CoalOf(kiln)) >= options.CoalLimit.Value;
                return isEnoughCoal ? 0 : CountIn(chests, wood) - options.WoodToKeep.Value;
            }

            /// <summary>An empty smelter does not need fuel yet.</summary>
            private static void TakeFuel(Smelter smelter, List<Container> chests, int most)
            {
                if (most <= 0 || GameAccess.GetQueueSize(smelter) == 0)
                {
                    return;
                }

                int taken = ChestStock.TakeFrom(chests, SmelterKind.NameOf(smelter.m_fuelItem), most);
                if (taken > 0)
                {
                    GameAccess.SetFuel(smelter, GameAccess.GetFuel(smelter) + taken);
                }
            }

            private static int CountIn(List<Container> chests, ItemDrop item) => chests.Sum(chest => chest.GetInventory().CountItems(SmelterKind.NameOf(item)));
        }

        [HarmonyPatch(typeof(Smelter), "Spawn")]
        internal static class DeliverPatch
        {
            private static bool Prefix(Smelter __instance, string ore, int stack)
            {
                if (!QualityOfLifePlugin.Options.SmeltersDeliver.Value || !SmelterKind.IsSmelterOrKiln(__instance))
                {
                    return true;
                }

                ItemDrop product = __instance.m_conversion.Find(conversion => conversion.m_from != null && conversion.m_from.name == ore)?.m_to;
                if (product == null || !TryDeliver(NearbyChests.Around(__instance.transform.position), product, stack))
                {
                    return true;
                }

                __instance.m_produceEffects.Create(__instance.transform.position, __instance.transform.rotation);
                return false;
            }

            /// <summary>Chests that already hold the item come first.</summary>
            private static bool TryDeliver(List<Container> chests, ItemDrop product, int amount)
            {
                ItemDrop.ItemData item = product.m_itemData.Clone();
                item.m_dropPrefab = product.gameObject;
                item.m_stack = amount;
                item.m_worldLevel = Game.m_worldLevel;
                Container chest = chests.Where(candidate => candidate.GetInventory().CanAddItem(item, amount))
                    .OrderByDescending(candidate => candidate.GetInventory().ContainsItemByName(item.m_shared.m_name)).FirstOrDefault();
                if (chest == null)
                {
                    return false;
                }

                NearbyChests.PrepareToChange(chest);
                return chest.GetInventory().AddItem(item);
            }
        }
    }
}
