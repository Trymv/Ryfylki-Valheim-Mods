using System.Collections.Generic;
using System.Linq;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Slots;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>Moves gear between the player and an armour stand.</summary>
    internal static class StandTransfer
    {
        private static readonly StandPlace[] s_hands = StandPlace.All.Where(place => place.IsHand).ToArray();

        /// <summary>What needs both hands goes together with whatever the other hand holds.</summary>
        public static void Swap(ArmorStand stand, Player player, StandPlace place)
        {
            SwapWorn(stand, player, place.IsHand && IsPair(stand, player) ? s_hands : new[] { place });
        }

        /// <summary>Gear that is marked as never put away stays on the player, and the stand keeps what it has in that place.</summary>
        public static void SwapAll(ArmorStand stand, Player player)
        {
            StandPlace[] kept = StandPlace.All.Where(place => IsKept(player, place.WornBy(player))).ToArray();
            bool areHandsKept = kept.Any(place => place.IsHand) && IsPair(stand, player);
            SwapWorn(stand, player, StandPlace.All.Where(place => !kept.Contains(place) && !(areHandsKept && place.IsHand)).ToArray());
        }

        /// <summary>Everything goes to the inventory, or nothing when there is not enough room.</summary>
        public static void RemoveAll(ArmorStand stand, Player player)
        {
            Carry(stand, player, StandPlace.All.Select(place => new Exchange(place, null, ItemOn(stand, place))).Where(exchange => exchange.HasAny), false);
        }

        /// <summary>What was there before goes to the inventory.</summary>
        public static void PutOnStand(ArmorStand stand, Player player, ItemDrop.ItemData item)
        {
            StandPlace place = StandPlace.For(item);
            if (place == null || !player.GetInventory().ContainsItem(item))
            {
                return;
            }

            List<Exchange> exchanges = new List<Exchange> { new Exchange(place, item, ItemOn(stand, place)) };
            if (place.IsHand)
            {
                StandPlace otherHand = StandPlace.All.First(hand => hand.IsHand && hand != place);
                ItemDrop.ItemData other = ItemOn(stand, otherHand);
                if (StandPlace.NeedsBothHands(item) || StandPlace.NeedsBothHands(other))
                {
                    exchanges.Add(new Exchange(otherHand, null, other));
                }
            }

            Carry(stand, player, exchanges, false);
        }

        public static void RemoveFromStand(ArmorStand stand, Player player, StandPlace place)
        {
            if (!CanMoveGear(player))
            {
                return;
            }

            ItemDrop.ItemData item = ItemOn(stand, place);
            if (item == null)
            {
                return;
            }

            if (!TryFindFreePlace(player.GetInventory(), out Vector2i free))
            {
                Say(player, "Your inventory is full");
                return;
            }

            Claim(stand);
            if (player.GetInventory().AddItem(item, free))
            {
                StandLook.Of(stand).Storage.Write(place.Kind, null);
            }
        }

        /// <summary>Takes it off. It stays in the inventory.</summary>
        public static void RemoveFromPlayer(Player player, StandPlace place)
        {
            ItemDrop.ItemData item = place.WornBy(player);
            if (item != null && CanMoveGear(player))
            {
                player.UnequipItem(item);
            }
        }

        public static ItemDrop.ItemData ItemOn(ArmorStand stand, StandPlace place)
        {
            return StandLook.Of(stand).Storage.TryRead(place.Kind, out ItemDrop.ItemData item) ? item : null;
        }

        private static bool IsKept(Player player, ItemDrop.ItemData item) => item != null && ItemMarks.IsNeverPutAway(player, item);

        /// <summary>Whether something needs both hands, so they can only be swapped together.</summary>
        private static bool IsPair(ArmorStand stand, Player player)
        {
            return s_hands.Any(hand => StandPlace.NeedsBothHands(hand.WornBy(player)) || StandPlace.NeedsBothHands(ItemOn(stand, hand)));
        }

        private static void SwapWorn(ArmorStand stand, Player player, IReadOnlyList<StandPlace> places)
        {
            Carry(stand, player, places.Select(place => new Exchange(place, place.WornBy(player), ItemOn(stand, place))), true);
        }

        /// <param name="stand">Gets what comes from the player.</param>
        /// <param name="player">Gets what comes from the stand.</param>
        /// <param name="wanted">One for each place that changes.</param>
        /// <param name="isPuttingOn">Whether the player wears what comes from the stand.</param>
        private static void Carry(ArmorStand stand, Player player, IEnumerable<Exchange> wanted, bool isPuttingOn)
        {
            StandStorage storage = StandLook.Of(stand).Storage;
            Inventory inventory = player.GetInventory();
            int normalRows = ExtraSlots.NormalRowsOf(inventory);
            List<Exchange> exchanges = wanted.ToList();
            if (!exchanges.Any(exchange => exchange.HasAny) || !CanMoveGear(player))
            {
                return;
            }

            if (exchanges.Any(exchange => exchange.FromStand == null && storage.HashIn(exchange.Place.Kind) != 0))
            {
                Say(player, "The stand holds an item that this game does not know");
                return;
            }

            if (exchanges.Count(exchange => exchange.NeedsFreePlace(normalRows, isPuttingOn)) > ExtraSlots.CountFreeNormalPlaces(inventory))
            {
                Say(player, "Not enough room in your inventory");
                return;
            }

            Claim(stand);
            exchanges.ForEach(exchange => GiveToStand(storage, player, exchange));
            List<ItemDrop.ItemData> received = exchanges.Where(exchange => exchange.FromStand != null).Select(exchange => TakeFromStand(inventory, exchange, exchange.NeedsFreePlace(normalRows, isPuttingOn))).ToList();
            foreach (ItemDrop.ItemData item in received.Where(item => isPuttingOn && inventory.ContainsItem(item)))
            {
                player.EquipItem(item);
            }

            stand.m_effects.Create(stand.transform.position, stand.transform.rotation);
        }

        private static void GiveToStand(StandStorage storage, Player player, Exchange exchange)
        {
            if (exchange.FromPlayer != null)
            {
                player.UnequipItem(exchange.FromPlayer, false);
                player.GetInventory().RemoveItem(exchange.FromPlayer, 1);
            }

            storage.Write(exchange.Place.Kind, exchange.FromPlayer);
        }

        /// <summary>The new piece goes where the old one was.</summary>
        private static ItemDrop.ItemData TakeFromStand(Inventory inventory, Exchange exchange, bool needsFreePlace)
        {
            Vector2i place = exchange.FromPlayer?.m_gridPos ?? new Vector2i(-1, -1);
            if (needsFreePlace || inventory.GetItemAt(place.x, place.y) != null)
            {
                TryFindFreePlace(inventory, out place);
            }

            if (place.x < 0 || !inventory.AddItem(exchange.FromStand, place))
            {
                // Should not happen, as the room was counted before. The ground is better than losing it.
                ItemDrop.DropItem(exchange.FromStand, 1, Player.m_localPlayer.transform.position + Vector3.up, Quaternion.identity);
            }

            return exchange.FromStand;
        }

        private static bool TryFindFreePlace(Inventory inventory, out Vector2i place) => ExtraSlots.TryFindFreePlace(inventory, ExtraSlots.NormalRowsOf(inventory), out place);

        private static bool CanMoveGear(Player player)
        {
            bool canMove = !player.InAttack() && !player.InDodge() && !(player.IsSwimming() && !player.IsOnGround());
            if (!canMove)
            {
                Say(player, "Not now");
            }

            return canMove;
        }

        private static void Claim(ArmorStand stand) => GameAccess.ViewOfStand(stand).ClaimOwnership();

        private static void Say(Player player, string text) => player.Message(MessageHud.MessageType.Center, text);

        private sealed class Exchange
        {
            public Exchange(StandPlace place, ItemDrop.ItemData fromPlayer, ItemDrop.ItemData fromStand)
            {
                Place = place;
                FromPlayer = fromPlayer;
                FromStand = fromStand;
            }

            public StandPlace Place { get; }

            public ItemDrop.ItemData FromPlayer { get; }

            public ItemDrop.ItemData FromStand { get; }

            /// <summary>
            /// Otherwise it goes where the player's piece was. That is not possible when more of a stack stays there, or when it is a
            /// place for worn armour and this is not put on.
            /// </summary>
            public bool NeedsFreePlace(int normalRows, bool isPuttingOn)
            {
                return FromStand != null && (FromPlayer == null || FromPlayer.m_stack > 1 || (!isPuttingOn && FromPlayer.m_gridPos.y >= normalRows));
            }

            public bool HasAny => FromPlayer != null || FromStand != null;
        }
    }
}
