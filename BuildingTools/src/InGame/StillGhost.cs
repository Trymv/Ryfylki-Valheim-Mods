using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Keeps the ghost piece in one place, so that it can be moved a little at a time. The game would move it to
    /// where the player looks, and refuse to place it when the player looks away.
    /// </summary>
    internal sealed class StillGhost
    {
        private const float LongestReach = 15f;
        private const float LargestSnap = 1f;
        private const float AllowedOverlap = 0.2f;

        // These depend on where the piece is, so they are checked again at the new place.
        private static readonly Player.PlacementStatus[] CheckedAgain =
        {
            Player.PlacementStatus.NoBuildZone, Player.PlacementStatus.PrivateZone, Player.PlacementStatus.BlockedbyPlayer
        };

        private static readonly AccessTools.FieldRef<Player, GameObject> GhostField = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
        private static readonly AccessTools.FieldRef<Player, GameObject> MarkerField = AccessTools.FieldRefAccess<Player, GameObject>("m_placementMarkerInstance");

        private static readonly AccessTools.FieldRef<Player, Player.PlacementStatus> StatusField =
            AccessTools.FieldRefAccess<Player, Player.PlacementStatus>("m_placementStatus");

        private static readonly Action<Player, bool> SetGhostValid =
            AccessTools.MethodDelegate<Action<Player, bool>>(AccessTools.Method(typeof(Player), "SetPlacementGhostValid"));

        private static readonly Func<Player, bool> IsBlockedByPlayer =
            AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "CheckPlacementGhostVSPlayers"));

        private static readonly Func<Player, GameObject, float, bool> IsInsideOther =
            AccessTools.MethodDelegate<Func<Player, GameObject, float, bool>>(AccessTools.Method(typeof(Player), "TestGhostClipping"));

        private readonly Adjustment _adjustment;
        private Vector3 _place;
        private Vector3? _snappedPlace;
        private Vector3 _offsetBefore;
        private string _pieceName;
        private Player.PlacementStatus _statusBefore;

        public StillGhost(Adjustment adjustment)
        {
            _adjustment = adjustment;
        }

        public bool IsStill { get; private set; }

        public static GameObject GhostOf(Player player) => GhostField(player);

        /// <summary>Returns false when there is no ghost piece to see now.</summary>
        public bool Hold(Player player)
        {
            GameObject ghost = GhostOf(player);
            if (IsStill || ghost == null || !ghost.activeInHierarchy)
            {
                return IsStill;
            }

            // Shift is also the key that turns off snapping in the game, and must not pull the piece loose here.
            Vector3 position = ghost.transform.position;
            bool isPulledLoose = HeldKeys.IsShiftHeld && _snappedPlace.HasValue && Vector3.Distance(_snappedPlace.Value, position) < LargestSnap;
            _place = (isPulledLoose ? _snappedPlace.Value : position) - _adjustment.Offset;
            _offsetBefore = _adjustment.Offset;
            _pieceName = ghost.name;
            _statusBefore = StatusToKeep(player, ghost);
            IsStill = true;
            return true;
        }

        /// <summary>The next piece follows the aim again.</summary>
        public void Release()
        {
            _adjustment.Offset = IsStill ? _offsetBefore : _adjustment.Offset;
            _snappedPlace = null;
            IsStill = false;
        }

        /// <summary>Call after the game has placed the ghost piece where the player looks.</summary>
        public void Place(Player player, GameObject ghost)
        {
            bool isLost = IsStill && (ghost.name != _pieceName || Vector3.Distance(player.transform.position, _place) > LongestReach);
            if (isLost)
            {
                Release();
            }

            if (IsStill)
            {
                PlaceStill(player, ghost);
            }
            else if (ghost.activeInHierarchy)
            {
                ghost.transform.position += _adjustment.Offset;
                _snappedPlace = HeldKeys.IsShiftHeld ? _snappedPlace : ghost.transform.position;
            }
        }

        private void PlaceStill(Player player, GameObject ghost)
        {
            GameObject marker = MarkerField(player);
            if (marker != null)
            {
                marker.SetActive(false);
            }

            ghost.SetActive(true);
            ghost.transform.SetPositionAndRotation(_place + _adjustment.Offset, _adjustment.Rotation);
            Player.PlacementStatus status = FindStatus(player, ghost);
            StatusField(player) = status;
            SetGhostValid(player, status == Player.PlacementStatus.Valid);
        }

        private Player.PlacementStatus FindStatus(Player player, GameObject ghost)
        {
            Vector3 position = ghost.transform.position;
            if (Location.IsInsideNoBuildLocation(position))
            {
                return Player.PlacementStatus.NoBuildZone;
            }

            PrivateArea ward = ghost.GetComponent<PrivateArea>();
            if (!PrivateArea.CheckAccess(position, ward == null ? 0f : ward.m_radius, false, ward != null))
            {
                return Player.PlacementStatus.PrivateZone;
            }

            if (IsBlockedByPlayer(player))
            {
                return Player.PlacementStatus.BlockedbyPlayer;
            }

            return IsClipping(player, ghost) ? Player.PlacementStatus.Invalid : _statusBefore;
        }

        /// <summary>Rules about what the piece stands on still count, as they were when it was held still.</summary>
        private static Player.PlacementStatus StatusToKeep(Player player, GameObject ghost)
        {
            Player.PlacementStatus status = StatusField(player);
            return CheckedAgain.Contains(status) || IsClipping(player, ghost) ? Player.PlacementStatus.Valid : status;
        }

        private static bool IsClipping(Player player, GameObject ghost) => ghost.GetComponent<Piece>().m_noClipping && IsInsideOther(player, ghost, AllowedOverlap);
    }
}
