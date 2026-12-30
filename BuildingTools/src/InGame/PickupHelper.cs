using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Picks up everything close by, or picks something up in a way that it never comes back. Works with the
    /// components of the game that all things on the ground have, so things from other mods are included.
    /// </summary>
    internal static class PickupHelper
    {
        private const float ExtraReachForDrops = 1.5f;

        // Things that have just fallen out cannot be picked up for half a second. The second time catches bouncing ones.
        private static readonly float[] SecondsBetweenCollections = { 0.7f, 0.9f };

        /// <summary>Returns false when the game should handle the key as normal.</summary>
        public static bool TryPickUp(Player player, GameObject target, bool isKeyHeldDown)
        {
            bool isForever = HeldKeys.IsRemoveSpawnKeyHeld;
            bool isArea = HeldKeys.IsShiftHeld;
            if (player != Player.m_localPlayer || !BuildingToolsPlugin.Instance.HasPickupTools.Value || !(isForever || isArea))
            {
                return false;
            }

            Component thing = FindThing(target);
            if (thing == null)
            {
                return false;
            }

            if (!isKeyHeldDown && !player.InAttack() && !player.InDodge())
            {
                PickUp(player, isArea ? ThingsAround(player, 0f).Append(thing).Distinct().ToList() : new List<Component> { thing }, isForever);
                if (isArea)
                {
                    BuildingToolsPlugin.Instance.StartCoroutine(CollectDrops(player));
                }
            }

            return true;
        }

        /// <summary>Tells what the held keys do, right where the game tells which key picks something up.</summary>
        public static string DescribeKeys(Component thing, string hoverText)
        {
            bool isForever = HeldKeys.IsRemoveSpawnKeyHeld && thing is Pickable;
            bool isArea = HeldKeys.IsShiftHeld;
            bool isUsed = (isForever || isArea) && BuildingToolsPlugin.Instance.HasPickupTools.Value && !string.IsNullOrEmpty(hoverText);
            if (!isUsed || FindThing(thing.gameObject) != thing)
            {
                return hoverText;
            }

            string effects = string.Join(", ", new[] { isArea ? "all nearby" : null, isForever ? "remove spawn" : null }.Where(effect => effect != null));
            string pickUp = Localization.instance.Localize("$inventory_pickup");
            return hoverText.Replace(pickUp, $"{pickUp} <color=orange>({effects})</color>");
        }

        private static void PickUp(Player player, List<Component> things, bool isForever)
        {
            int removedCount = 0;
            foreach (Component thing in things)
            {
                bool isRemoved = PickUp(player, thing, isForever);
                removedCount += isRemoved ? 1 : 0;
            }

            if (removedCount > 0)
            {
                player.Message(MessageHud.MessageType.TopLeft, removedCount == 1 ? "This will not grow back" : $"{removedCount} things will not grow back");
            }
        }

        /// <summary>Returns true when a place where things grow back was removed.</summary>
        private static bool PickUp(Player player, Component thing, bool isForever)
        {
            Pickable pickable = thing as Pickable;
            if (pickable == null)
            {
                ((Interactable)thing).Interact(player, false, false);
                return false;
            }

            ZNetView view = pickable.GetComponent<ZNetView>();
            if (isForever)
            {
                // The owner decides what is dropped. As the owner it happens now, before the place is removed.
                view.ClaimOwnership();
            }

            pickable.Interact(player, false, false);
            bool isRemoved = isForever && pickable.GetPicked() && view.IsValid();
            if (isRemoved)
            {
                view.Destroy();
            }

            return isRemoved;
        }

        private static IEnumerator CollectDrops(Player player)
        {
            foreach (float seconds in SecondsBetweenCollections)
            {
                yield return new WaitForSeconds(seconds);
                if (player != null && !player.IsDead())
                {
                    PickUp(player, ThingsAround(player, ExtraReachForDrops).Where(thing => thing is ItemDrop).ToList(), false);
                }
            }
        }

        private static IEnumerable<Component> ThingsAround(Player player, float extraReach)
        {
            float reach = BuildingToolsPlugin.Instance.PickupRadius.Value + extraReach;
            return Physics.OverlapSphere(player.transform.position, reach, Physics.AllLayers, QueryTriggerInteraction.Collide)
                .Select(collider => FindThing(collider.gameObject))
                .Where(thing => thing != null)
                .Distinct();
        }

        /// <summary>Null for anything that cannot be picked up now, and for things that somebody has placed as decoration.</summary>
        private static Component FindThing(GameObject target)
        {
            ZNetView view = target.GetComponentInParent<ZNetView>();
            if (view == null || !view.IsValid())
            {
                return null;
            }

            Pickable pickable = target.GetComponentInParent<Pickable>();
            if (pickable != null)
            {
                return !pickable.GetPicked() && pickable.CanBePicked() ? pickable : null;
            }

            PickableItem pickableItem = target.GetComponentInParent<PickableItem>();
            if (pickableItem != null)
            {
                return pickableItem;
            }

            ItemDrop item = target.GetComponentInParent<ItemDrop>();
            return item != null && !item.IsPiece() ? item : null;
        }
    }
}
