using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans poles where a roof or ceiling is too far from the walls to stay up.</summary>
    internal static class SupportPlanner
    {
        private const float DepthBelowCeiling = 0.05f;
        private const float StrongEnough = 0.4f;
        private const float HeightAboveFeet = 1f;
        private const float SearchHeight = 0.3f;

        /// <summary>Poles of the held kind under a roof or ceiling that is already built.</summary>
        public static BuildPlan Plan(FillRequest request)
        {
            BuildingSite site = new BuildingSite(request.Player.transform.position);
            float height = request.Player.transform.position.y + HeightAboveFeet;
            FloorFrame frame = new FloorFrame(new Vector3(request.HeldPiece.position.x, height, request.HeldPiece.position.z), Quaternion.identity);
            IEnumerable<StandingWall> walls = site.Walls.Where(wall => wall.Bottom <= height && wall.Top >= height);
            WalledRoom room = RoomSearch.Find(request, walls, frame, null);
            if (room == null)
            {
                return BuildPlan.Refused("No closed room here. Stand inside the room that needs support.");
            }

            List<(Vector2 Spot, RaycastHit? Ceiling)> spots = FindSpots(site, room.Boundary, frame)
                .Select(spot => (Spot: spot, Ceiling: Aim.CeilingAbove(frame.ToWorld(spot, SearchHeight))))
                .ToList();
            if (spots.Count == 0 || spots.TrueForAll(spot => !spot.Ceiling.HasValue))
            {
                return BuildPlan.Refused(spots.Count == 0
                    ? "The walls are close enough to carry everything here."
                    : "There is no roof or ceiling above this room.");
            }

            List<(Vector2 Spot, RaycastHit? Ceiling)> weakSpots = spots.Where(spot => spot.Ceiling.HasValue && IsWeak(spot.Ceiling.Value)).ToList();
            if (weakSpots.Count == 0)
            {
                return BuildPlan.Refused("The roof or ceiling is strong enough here. New roofs get poles by themselves when they need them.");
            }

            List<BuildPlan> columns = weakSpots
                .Select(spot => PlanColumn(request.HeldShape.Pole, frame.AtHeight(spot.Ceiling.Value.point.y - DepthBelowCeiling).ToWorld(spot.Spot)))
                .ToList();
            List<PlannedPiece> pieces = columns.SelectMany(column => column.Pieces).ToList();
            List<PreviewFace> faces = columns.SelectMany(column => column.Faces).ToList();
            if (pieces.Count == 0)
            {
                return BuildPlan.Refused("There is no space for more poles here.");
            }

            return pieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage(), faces)
                : BuildPlan.Ready(pieces, faces, $"{columns.Count} supports");
        }

        /// <summary>Half red in the game's own colours: it stands, but nothing more can be built on it.</summary>
        private static bool IsWeak(RaycastHit ceiling)
        {
            Piece piece = ceiling.collider.GetComponentInParent<Piece>();
            return piece != null && SupportReader.StrengthOf(piece) < StrongEnough;
        }

        /// <summary>Poles that end in the storey below do not carry this roof.</summary>
        private static bool IsPoleAtHeight(Piece piece, float height)
        {
            const float HeightTolerance = 0.5f;
            PoleShape pole = PieceShapeCatalog.ShapeOf(piece.gameObject).Pole;
            return pole != null && piece.transform.position.y + pole.Top > height - HeightTolerance;
        }

        private static BuildPlan PlanColumn(PoleShape pole, Vector3 top) => PoleExtender.PlanColumn(pole, top, Quaternion.identity);

        private static List<Vector2> FindSpots(BuildingSite site, IReadOnlyList<Vector2> boundary, FloorFrame frame)
        {
            IEnumerable<Vector2> existingPoles = site.Pieces
                .Where(piece => IsPoleAtHeight(piece, frame.Origin.y))
                .Select(piece => frame.ToPlan(piece.transform.position))
                .Where(pole => PolygonMath.Contains(boundary, pole));
            return SupportSpots.Find(boundary, existingPoles, BuildingToolsPlugin.Instance.SupportReach.Value);
        }
    }
}
