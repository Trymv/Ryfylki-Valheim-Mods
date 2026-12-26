using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Copies a room with everything in it, and places it somewhere else.</summary>
    internal sealed class RoomCopier
    {
        private const float DistanceOutsideWalls = 0.6f;
        private const float DistanceOutsideForRoofs = 1.8f;
        private const float DepthBelowWalls = 0.6f;
        private const float HeightAboveFeet = 1f;

        private readonly Adjustment _noAdjustment = new Adjustment();
        private bool _isPlacing;
        private float _height;

        /// <summary>True while the scroll wheel turns the copy.</summary>
        public bool IsPlacing => _isPlacing;

        private static CopyClipboard Clipboard => BuildingToolsPlugin.Instance.Clipboard;

        /// <summary>Goes back to choosing a room. The last copy stays available.</summary>
        public void Reset()
        {
            _isPlacing = false;
            _height = 0f;
        }

        public void ChangeHeight(int steps) => _height += steps * CopyClipboard.MetresPerStep;

        public BuildPlan Plan(FillRequest request) => _isPlacing ? PlanPlacing(request) : PlanCopying(request);

        /// <summary>Uses the last copy again, also from another world or before a restart.</summary>
        public string PlaceLastCopy()
        {
            _isPlacing = Clipboard.HasCopy;
            return _isPlacing ? "Place the last copy" : "Nothing has been copied yet";
        }

        private BuildPlan PlanCopying(FillRequest request)
        {
            BuildingSite site = new BuildingSite(request.TargetPiece != null ? request.TargetPiece.transform.position : request.Player.transform.position);
            StandingWall targetWall = site.TargetWall(request);
            float height = targetWall?.Middle.y + targetWall?.Shape.Bottom + 0.2f ?? request.Player.transform.position.y + HeightAboveFeet;
            FloorFrame frame = new FloorFrame(new Vector3(request.Player.transform.position.x, height, request.Player.transform.position.z), Quaternion.identity);
            WalledRoom room = RoomSearch.Find(request, site.Walls.Where(wall => wall.Bottom <= height && wall.Top >= height), frame, targetWall);
            if (room == null)
            {
                return BuildPlan.Refused("Look at a wall of a closed room to copy the room.");
            }

            List<float> bottoms = FindWallBottoms(site, room, frame, height);
            float lowestBottom = bottoms.Min();
            List<Piece> pieces = site.Pieces
                .Where(piece => IsPartOfRoom(piece, room, frame, lowestBottom) && CopyClipboard.CanCopy(request.Player, piece))
                .ToList();
            int limit = BuildingToolsPlugin.Instance.MaximumCopiedPieceCount.Value;
            List<PreviewFace> faces = pieces.Take(limit).SelectMany(piece => PreviewFaces.ForPiece(
                PieceShapeCatalog.PrefabOf(piece.gameObject), piece.transform.position, piece.transform.rotation)).ToList();
            return pieces.Count > limit
                ? BuildPlan.Refused($"This room has {pieces.Count} pieces. The limit for copies is {limit}.", faces)
                : BuildPlan.Step($"Click to copy this room ({pieces.Count} pieces)", () => Copy(room, frame, bottoms.Max(), pieces), faces);
        }

        private void Copy(WalledRoom room, FloorFrame frame, float floorHeight, List<Piece> pieces)
        {
            Vector2 middle = PolygonMath.Centroid(room.Boundary);
            Vector3 origin = frame.AtHeight(floorHeight).ToWorld(middle);
            Clipboard.Copy(room.Boundary.Select(corner => corner - middle).ToList(), origin, pieces);
            _height = 0f;
            _isPlacing = true;
        }

        private BuildPlan PlanPlacing(FillRequest request)
        {
            return Clipboard.PlanPlacing(request.ScrollSteps * CopyClipboard.DegreesPerStep, _height, _noAdjustment,
                $"Scroll to turn, Shift + scroll to move up and down ({_height:+0.##;-0.##;0} m)");
        }

        /// <summary>
        /// Where the walls of this room begin. On a slope the ones with a foundation begin lower, and the highest
        /// one tells where the ground should be.
        /// </summary>
        private static List<float> FindWallBottoms(BuildingSite site, WalledRoom room, FloorFrame frame, float height)
        {
            return site.Walls
                .Where(wall => wall.IsRectangular && wall.Bottom <= height && wall.Top >= height)
                .Where(wall => DistanceTo(room, frame.ToPlan(wall.Middle)) < DistanceOutsideWalls)
                .Select(wall => site.LowestOfStack(wall).Bottom)
                .DefaultIfEmpty(height)
                .ToList();
        }

        private static bool IsPartOfRoom(Piece piece, WalledRoom room, FloorFrame frame, float floorHeight)
        {
            float largestDistance = PieceShapeCatalog.ShapeOf(piece.gameObject).Roof != null ? DistanceOutsideForRoofs : DistanceOutsideWalls;
            return piece.transform.position.y > floorHeight - DepthBelowWalls
                && DistanceTo(room, frame.ToPlan(piece.transform.position)) < largestDistance;
        }

        /// <summary>Zero for a point inside the room.</summary>
        private static float DistanceTo(WalledRoom room, Vector2 point)
        {
            return PolygonMath.Contains(room.Boundary, point)
                ? 0f
                : Enumerable.Range(0, room.Boundary.Count).Min(i => PolygonMath.DistanceToSegment(
                    room.Boundary[i], room.Boundary[(i + 1) % room.Boundary.Count], point));
        }
    }
}
