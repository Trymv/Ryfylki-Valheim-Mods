using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>An item in the hand that gives all thralls of the player the same order. See <see cref="HornMenu"/>.</summary>
    internal static class ThrallHorn
    {
        public const float AnimationSpeed = 1.5f;

        private const string Title = "Thrall Horn";
        private const float SecondsBetweenBlows = 1.6f;
        private const float SecondsOfAnimation = 1.4f;

        /// <summary>Never change this: it is saved with the item.</summary>
        private const string Name = "ryfylki_thrallhorn";

        private static float s_lastBlow = -SecondsBetweenBlows;

        public static bool IsReady => Time.time > s_lastBlow + SecondsBetweenBlows;

        public static bool IsAnimated => Time.time < s_lastBlow + SecondsOfAnimation;

        /// <summary>The tankard that it is made from can already be held, and lifted to the mouth.</summary>
        public static void Add()
        {
            ItemConfig config = new ItemConfig
            {
                Name = Title,
                Description = "Equip it. Hold Left Alt (F7 to change it) and scroll to choose an order for the thralls who are with you: Aggressive, Defensive, Passive or Stay, and near a boat also Choose boat and Leave boat. Attack blows the horn and gives the same order again.",
                CraftingStation = CraftingStations.Forge,
                Requirements = new[] { new RequirementConfig("Bronze", 3) },
            };
            CustomItem item = new CustomItem(Name, "TankardAnniversary", config);
            ItemDrop.ItemData.SharedData shared = item.ItemDrop.m_itemData.m_shared;
            shared.m_itemType = ItemDrop.ItemData.ItemType.OneHandedWeapon;
            shared.m_maxStackSize = 1;
            shared.m_maxQuality = 1;
            shared.m_useDurability = false;
            shared.m_teleportable = true;
            shared.m_dlc = string.Empty;

            // Tankards need mead, and are carried like a torch, with the arm stretched out.
            shared.m_ammoType = string.Empty;
            shared.m_animationState = ItemDrop.ItemData.AnimationState.OneHanded;

            // The splash of mead and the burp.
            shared.m_startEffect = new EffectList();
            TurnAround(item.ItemDrop.transform.Find("attach"));
            bool isAdded = ItemManager.Instance.AddItem(item);
            SettlersPlugin.Log.LogInfo($"{Title}: {(isAdded ? "added" : "could not be added")}.");
        }

        /// <summary>
        /// A tankard is held with its wide opening at the mouth. This puts the thin end there, with the wide one forward and up.
        /// All places are seen from the hand and were measured in the model of the game.
        /// </summary>
        private static void TurnAround(Transform hand)
        {
            if (hand == null || hand.childCount == 0)
            {
                SettlersPlugin.Log.LogWarning($"{Title}: the model of the game has changed, so the horn is held the wrong way around.");
                return;
            }

            Vector3 thinEnd = new Vector3(0.297f, 0.336f, -0.303f);
            Vector3 wideEnd = new Vector3(0.119f, -0.06f, 0.11f);
            Vector3 bend = new Vector3(0.145f, -0.046f, -0.228f);
            Vector3 mouth = new Vector3(0.1f, -0.07f, 0.12f);
            Vector3 forward = new Vector3(-0.25f, 0.4f, -0.88f);
            Vector3 down = new Vector3(0f, -0.9f, -0.4f);
            Quaternion turn = Quaternion.LookRotation(forward, down) * Quaternion.Inverse(Quaternion.LookRotation(wideEnd - thinEnd, bend - thinEnd));
            Transform model = hand.GetChild(0);
            model.localPosition = turn * (model.localPosition - thinEnd) + mouth;
            model.localRotation = turn * model.localRotation;
        }

        public static bool IsHeldBy(Humanoid holder)
        {
            ItemDrop.ItemData item = holder == null ? null : holder.GetCurrentWeapon();
            return item?.m_dropPrefab != null && item.m_dropPrefab.name == Name;
        }

        /// <summary>Called when the animation starts.</summary>
        public static void Blow(Player player)
        {
            s_lastBlow = Time.time;
            GiveOrder(player, HornMenu.Chosen);
        }

        public static void GiveOrder(Player player, ThrallOrder order)
        {
            HornSound.Play(player, order == ThrallOrder.Passive || order == ThrallOrder.Stay);
            IReadOnlyList<Companion> thralls = Companions.All;
            foreach (Companion companion in thralls)
            {
                companion.Obey(order);
            }

            player.Message(MessageHud.MessageType.Center, thralls.Count == 0 ? "No thrall is with you" : HornMenu.Describe(order));
        }
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
    internal static class BlowHornPatch
    {
        private static bool Prefix(Humanoid __instance, ref bool __result)
        {
            bool mustWait = __instance == Player.m_localPlayer && ThrallHorn.IsHeldBy(__instance) && !ThrallHorn.IsReady;
            __result = __result && !mustWait;
            return !mustWait;
        }

        private static void Postfix(Humanoid __instance, bool __result)
        {
            if (__result && __instance == Player.m_localPlayer && ThrallHorn.IsHeldBy(__instance))
            {
                ThrallHorn.Blow(Player.m_localPlayer);
            }
        }
    }

    /// <summary>The animation is made for drinking, which is slow.</summary>
    [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.CustomFixedUpdate))]
    internal static class HornAnimationPatch
    {
        private static bool s_isFast;

        private static void Postfix(Character ___m_character, Animator ___m_animator)
        {
            if (___m_character == null || ___m_character != Player.m_localPlayer || (!s_isFast && !ThrallHorn.IsAnimated))
            {
                return;
            }

            s_isFast = ThrallHorn.IsAnimated;
            ___m_animator.speed = s_isFast ? ThrallHorn.AnimationSpeed : 1f;
        }
    }
}
