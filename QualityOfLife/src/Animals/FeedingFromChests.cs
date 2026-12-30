using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using UnityEngine;

namespace RyfylkiQualityOfLife.Animals
{
    /// <summary>Tame animals, and those that are being tamed, eat from chests when no food lies on the ground. Food only makes tame
    /// animals breed, so they leave it alone when the pen is full, unless they are for riding.</summary>
    [HarmonyPatch(typeof(MonsterAI), "UpdateConsumeItem")]
    internal static class FeedingFromChests
    {
        private static void Postfix(MonsterAI __instance, Humanoid humanoid, bool __result, ItemDrop ___m_consumeTarget, float ___m_consumeSearchTimer)
        {
            // The timer is only zero in the moment after the animal has looked for food.
            bool hasLookedInVain = !__result && ___m_consumeSearchTimer <= 0f && ___m_consumeTarget == null;
            if (!hasLookedInVain || !QualityOfLifePlugin.Options.AnimalsEatFromChests.Value || Player.m_localPlayer == null || !IsHungryPet(__instance))
            {
                return;
            }

            ItemDrop food = TakeFood(__instance);
            if (food != null)
            {
                __instance.m_onConsumedItem?.Invoke(food);
                humanoid.m_consumeItemEffects.Create(__instance.transform.position, Quaternion.identity);
                GameAccess.AnimatorOf(__instance).SetTrigger("consume");
            }
        }

        private static bool IsHungryPet(MonsterAI animal)
        {
            Tameable taming = animal.GetComponent<Tameable>();
            if (taming == null || !taming.IsHungry())
            {
                return false;
            }

            return taming.IsTamed() ? !PenSpace.IsFull(taming) || GameAccess.HasSaddle(taming) : GameAccess.TamingTimeLeft(taming) < taming.m_tamingTime;
        }

        private static ItemDrop TakeFood(MonsterAI animal)
        {
            foreach (Container chest in NearbyChests.Around(animal.transform.position))
            {
                ItemDrop food = animal.m_consumeItems.FirstOrDefault(item => chest.GetInventory().HaveItem(item.m_itemData.m_shared.m_name));
                if (food != null)
                {
                    NearbyChests.PrepareToChange(chest);
                    chest.GetInventory().RemoveItem(food.m_itemData.m_shared.m_name, 1);
                    return food;
                }
            }

            return null;
        }
    }
}
