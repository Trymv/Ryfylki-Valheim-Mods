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

            Container container = piece.GetComponentInChildren<Container>();
            if (!piece.m_canBeRemoved || !piece.CanBeRemoved() || (container != null && container.IsInUse()))
            {
                return "$msg_cantremovenow";
            }

            return BuildRunner.HasStation(player, piece) ? BuildRunner.FindPlaceProblem(piece.transform.position) : "$msg_missingstation";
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
            return copy;
        }

        private static void MoveSpawnPoint(Bed oldBed, Bed newBed)
        {
            PlayerProfile profile = Game.instance.GetPlayerProfile();
            if (oldBed != null && newBed != null && profile.HaveCustomSpawnPoint() && oldBed.GetSpawnPoint() == profile.GetCustomSpawnPoint())
            {
                profile.SetCustomSpawnPoint(newBed.GetSpawnPoint());
            }
        }
    }
}
