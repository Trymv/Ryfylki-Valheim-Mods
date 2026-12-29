using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>A built piece that the player has picked up to turn or move. Nothing happens to it before the click.</summary>
    internal sealed class PlacedPieceMover
    {
        private const float LongestReach = 20f;
        private const float SamePlace = 0.0005f;
        private const float SameAngle = 0.01f;

        private readonly BuildRunner _runner;
        private Piece _piece;
        private PieceModelCopy _copy;
        private Pose _start;

        public PlacedPieceMover(BuildRunner runner)
        {
            _runner = runner;
        }

        public Adjustment Adjustment { get; } = new Adjustment();

        public GameObject Model => _copy?.Model;

        private Pose Place => new Pose(_start.position + Adjustment.Offset, Adjustment.Rotation);

        /// <summary>Returns the reason why the piece cannot be picked up, or null.</summary>
        public string PickUp(Player player, Piece piece)
        {
            if (piece == null)
            {
                return "Look at the piece you want to turn or move";
            }

            string problem = _runner.IsBuilding ? "Wait until everything is built" : PieceTransfer.FindProblem(player, piece);
            if (problem == null)
            {
                _piece = piece;
                _start = new Pose(piece.transform.position, piece.transform.rotation);
                Adjustment.Reset();
                Adjustment.SetAngles(piece.transform.eulerAngles);
                _copy = new PieceModelCopy(piece.gameObject);
            }

            return problem;
        }

        /// <summary>False when somebody has removed the piece, or the player has walked away from it.</summary>
        public bool CanGoOn(Player player) => _piece != null && Vector3.Distance(player.transform.position, _start.position) <= LongestReach;

        public void Show()
        {
            Model.transform.SetPositionAndRotation(Place.position, Place.rotation);
        }

        /// <summary>Shows the piece where it is built again.</summary>
        public void LetGo()
        {
            _copy?.Dispose();
            _copy = null;
            _piece = null;
        }

        /// <summary>Returns the reason why the piece cannot stand here, or null when it does now.</summary>
        public string PutDown(Player player)
        {
            Pose place = Place;
            if (Vector3.Distance(place.position, _start.position) < SamePlace && Quaternion.Angle(place.rotation, _start.rotation) < SameAngle)
            {
                return null;
            }

            string problem = _runner.IsBuilding ? "Wait until everything is built" : PieceTransfer.FindProblem(player, _piece) ?? BuildRunner.FindPlaceProblem(place.position);
            return problem ?? _runner.Move(player, _piece, place);
        }
    }
}
