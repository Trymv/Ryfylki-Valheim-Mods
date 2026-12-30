using System;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>One built piece that was moved. Undo moves it back.</summary>
    internal sealed class MovedPiece
    {
        /// <summary>Changes every time the piece is moved.</summary>
        public ZDOID Id { get; set; }

        public Pose Before { get; set; }

        public Pose After { get; set; }
    }

    /// <summary>
    /// Moves a built piece with everything that is saved in it, such as what a chest holds. The game never tells other
    /// players that a piece has moved, so a copy is made at the new place and the old one is removed.
    /// </summary>
    internal static class PieceTransfer
    {
        private static readonly Func<ZNetScene, ZDO, GameObject> CreateObject =
            AccessTools.MethodDelegate<Func<ZNetScene, ZDO, GameObject>>(AccessTools.Method(typeof(ZNetScene), "CreateObject"));

        /// <summary>The reason why this piece cannot be moved, or null.</summary>
        public static string FindProblem(Player player, Piece piece)
        {
            ZNetView view = piece.GetComponent<ZNetView>();
            if (view == null || !view.IsValid() || piece.GetComponent<Rigidbody>() != null || piece.GetComponent<Character>() != null
                || piece.GetComponentInChildren<TerrainModifier>() != null)
            {
                return "This cannot be moved";
            }

            if (!piece.m_canBeRemoved || !CanBePickedUp(player, piece) || IsOpen(piece.GetComponentInChildren<Container>(), view))
            {
                return "$msg_cantremovenow";
            }

            if (IsBedOfSomebodyElse(piece.GetComponent<Bed>(), view, player))
            {
                return "Somebody else uses this bed, and would lose their spawn point";
            }

            return BuildRunner.HasStation(player, piece) ? FindPlaceProblem(piece, piece.transform.position) : "$msg_missingstation";
        }

        /// <summary>The reason why the piece cannot stand there, or null. A ward must not reach into the ward of somebody else.</summary>
        public static string FindPlaceProblem(Piece piece, Vector3 position)
        {
            if (Location.IsInsideNoBuildLocation(position))
            {
                return "$msg_nobuildzone";
            }

            return HasAccess(piece, position) ? null : "$msg_privatezone";
        }

        public static bool HasAccess(Piece piece, Vector3 position)
        {
            PrivateArea ward = piece.GetComponent<PrivateArea>();
            return PrivateArea.CheckAccess(position, ward == null ? 0f : ward.m_radius, false, ward != null);
        }

        /// <summary>The game never lets a private chest with content be removed. Moving it is fine for the one who built it.</summary>
        private static bool CanBePickedUp(Player player, Piece piece)
        {
            Container container = piece.GetComponentInChildren<Container>();
            bool isOwnPrivateChest = container != null && container.m_privacy == Container.PrivacySetting.Private && piece.GetCreator() == player.GetPlayerID();
            return isOwnPrivateChest || piece.CanBeRemoved();
        }

        /// <summary>The chest itself only knows when it is open on this computer. For other players it is in the saved data.</summary>
        private static bool IsOpen(Container container, ZNetView view)
        {
            return container != null && (container.IsInUse() || (!view.IsOwner() && view.GetZDO().GetInt(ZDOVars.s_inUse) == 1));
        }

        private static bool IsBedOfSomebodyElse(Bed bed, ZNetView view, Player player)
        {
            long owner = bed == null ? 0L : view.GetZDO().GetLong(ZDOVars.s_owner, 0L);
            return owner != 0L && owner != player.GetPlayerID();
        }

        /// <summary>Returns the new id of the piece, or none when nothing was changed.</summary>
        public static ZDOID Move(Player player, GameObject oldObject, Pose place)
        {
            ZNetView oldView = oldObject.GetComponent<ZNetView>();
            oldView.ClaimOwnership();
            ZDO copy = CopyOf(oldView.GetZDO(), place);
            GameObject newObject = CreateObject(ZNetScene.instance, copy);
            if (newObject == null)
            {
                ZDOMan.instance.DestroyZDO(copy);
                return ZDOID.None;
            }

            MoveSpawnPoint(oldObject.GetComponent<Bed>(), newObject.GetComponent<Bed>());

            // Not the way the hammer removes pieces, because a chest would drop what it holds.
            ZNetScene.instance.Destroy(oldObject);
            WearNTear wear = newObject.GetComponent<WearNTear>();
            if (wear != null)
            {
                wear.OnPlaced();
            }

            newObject.GetComponent<Piece>().m_placeEffect.Create(place.position, place.rotation, newObject.transform, 1f, -1, player.GetZDOID());
            return copy.m_uid;
        }

        private static ZDO CopyOf(ZDO original, Pose place)
        {
            ZPackage savedData = new ZPackage();
            original.Serialize(savedData);
            savedData.SetPos(0);
            ZDO copy = ZDOMan.instance.CreateNewZDO(place.position, original.GetPrefab());
            copy.Deserialize(savedData);
            copy.SetRotation(place.rotation);
            TellServer(copy);
            return copy;
        }

        /// <summary>
        /// Reading saved data into an object does not count as a change, so the server would never hear of the new
        /// piece, only that the old one is gone. The game's own method for this is private.
        /// </summary>
        private static void TellServer(ZDO copy)
        {
            copy.DataRevision++;
            if (!ZNet.instance.IsServer())
            {
                ZDOMan.instance.ClientChanged(copy.m_uid);
            }

            ZDOMan.instance.SetDirtySector(copy);
            ZDOMan.instance.SetDirtyPortals();
        }

        private static void MoveSpawnPoint(Bed oldBed, Bed newBed)
        {
            PlayerProfile profile = Game.instance.GetPlayerProfile();
            if (oldBed != null && newBed != null && profile.HaveCustomSpawnPoint() && oldBed.IsCurrent())
            {
                profile.SetCustomSpawnPoint(newBed.GetSpawnPoint());
            }
        }
    }
}
