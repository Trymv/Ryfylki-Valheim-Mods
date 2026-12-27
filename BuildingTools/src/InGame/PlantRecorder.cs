using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>One plant that the player has put in the ground.</summary>
    internal sealed class PlantedPiece
    {
        public Piece Prefab { get; set; }

        public Vector3 Position { get; set; }

        public Quaternion Rotation { get; set; }

        public bool IsFree { get; set; }

        /// <summary>A plant that is planted again gets a new id.</summary>
        public ZDOID Id { get; set; }

        /// <summary>Null when it is gone. A plant that has grown up is another object, so it is not found either.</summary>
        public GameObject FindObject() => ZNetScene.instance.FindInstance(Id);

        public void Remove()
        {
            GameObject plant = FindObject();
            plant.GetComponent<ZNetView>().ClaimOwnership();
            ZNetScene.instance.Destroy(plant);
        }

        public static MaterialBalance CostOf(IEnumerable<PlantedPiece> plants)
        {
            MaterialBalance cost = new MaterialBalance();
            foreach (PlantedPiece plant in plants.Where(plant => !plant.IsFree))
            {
                cost.AddPieces(plant.Prefab, 1);
            }

            return cost;
        }
    }

    /// <summary>Finds out which object the game makes when something is planted, because the game does not tell.</summary>
    internal static class PlantRecorder
    {
        private static bool _isWaiting;
        private static ZDOID? _newId;

        /// <summary>True during redo, which must not count as something new.</summary>
        public static bool IsPlantingAgain { get; private set; }

        public static void Start()
        {
            _isWaiting = true;
            _newId = null;
        }

        public static void OnPieceCreated(Piece piece)
        {
            ZNetView view = _isWaiting ? piece.GetComponent<ZNetView>() : null;
            if (view != null && view.IsValid())
            {
                _newId = view.GetZDO().m_uid;
            }
        }

        public static ZDOID? Stop()
        {
            _isWaiting = false;
            return _newId;
        }

        /// <summary>Plants something again, exactly where it was.</summary>
        public static void PlantAgain(Player player, PlantedPiece plant, bool isCheated)
        {
            IsPlantingAgain = true;
            try
            {
                player.PlacePiece(plant.Prefab, plant.Position, plant.Rotation, false, isCheated);
                plant.Id = Stop() ?? ZDOID.None;
            }
            finally
            {
                IsPlantingAgain = false;
            }
        }
    }
}
