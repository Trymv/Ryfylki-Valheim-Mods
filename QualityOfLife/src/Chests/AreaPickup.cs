using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>Shift while picking up an item takes all of the same type nearby.</summary>
    internal static class AreaPickup
    {
        private const int MostAtOnce = 100;

        private static bool IsOn => QualityOfLifePlugin.Options.AreaPickup.Value;

        private static bool IsSwimmingFish(ItemDrop item)
        {
            Fish fish = item.GetComponent<Fish>();
            return fish != null && !fish.IsOutOfWater();
        }

        private static void PickUpAround(Player player, string name, Vector3 center)
        {
            float radius = QualityOfLifePlugin.Options.AreaPickupRadius.Value;
            List<ItemDrop> others = GameAccess.LooseItems().Where(item => item != null && !item.IsPiece() && !IsSwimmingFish(item) && item.m_itemData.m_shared.m_name == name && Vector3.Distance(item.transform.position, center) <= radius)
                .OrderBy(item => Vector3.Distance(item.transform.position, center)).Take(MostAtOnce).ToList();
            foreach (ItemDrop other in others.Where(other => !other.InTar() && player.GetInventory().CanAddItem(other.m_itemData)))
            {
                other.Pickup(player);
            }
        }

        [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.Interact))]
        internal static class InteractPatch
        {
            internal struct Picked
            {
                public string Name;
                public Vector3 Place;
            }

            /// <summary>The item is gone afterwards.</summary>
            private static void Prefix(ItemDrop __instance, out Picked __state)
            {
                __state = new Picked { Name = __instance.IsPiece() ? null : __instance.m_itemData.m_shared.m_name, Place = __instance.transform.position };
            }

            private static void Postfix(Humanoid character, bool repeat, bool alt, Picked __state)
            {
                if (IsOn && alt && !repeat && __state.Name != null && character == Player.m_localPlayer)
                {
                    PickUpAround(Player.m_localPlayer, __state.Name, __state.Place);
                }
            }
        }

        [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(ItemDrop __instance, ref string __result)
            {
                if (IsOn && !__instance.IsPiece())
                {
                    __result += Localization.instance.Localize("\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] $inventory_pickup (all nearby)");
                }
            }
        }
    }
}
