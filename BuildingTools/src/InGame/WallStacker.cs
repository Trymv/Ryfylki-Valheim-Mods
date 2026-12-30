using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans a new row of walls on top of a closed loop of walls, or closes the gap up to a roof or around a door.</summary>
    internal static class WallStacker
    {
        public static BuildPlan Plan(FillRequest request)
        {
            WallShape wall = request.HeldShape.Wall;
            BuildingSite site = new BuildingSite(request.Position);
            StandingWall targetWall = site.TargetWall(request);
            BuildPlan aroundDoor = targetWall != null && targetWall.Shape.IsDoor ? DoorGapFiller.Plan(request, site, targetWall) : null;
            if (aroundDoor != null)
            {
                return aroundDoor;
            }

            float? wallTop = site.FindWallTop(targetWall, request.Position.y + wall.Bottom);
            if (!wallTop.HasValue)
            {
                return BuildPlan.Refused("Look at a wall to build a new row on top of it.");
            }

            Vector3 origin = request.Position;
            origin.y = wallTop.Value;
            FloorFrame frame = new FloorFrame(origin, Quaternion.identity);
            WalledRoom room = RoomSearch.Find(request, site.WallsWithTopAt(wallTop.Value), frame, targetWall);
            if (room == null)
            {
                return BuildPlan.Refused("The walls must connect all the way around at the same height.");
            }

            wall = WallFacing.AlongRoom(request, room, frame, targetWall);
            BuildPlan gable = BuildingToolsPlugin.Instance.HasGableWalls.Value ? GableFiller.Plan(site, wall, room, frame) : null;
            if (gable != null)
            {
                return gable;
            }

            List<CoursePiece> row = WallCoursePlanner.Plan(room.Boundary, WallRowLayout.SettingsFor(wall, wallTop.Value, request.ScrollSteps))
                .Where(piece => !site.IsWallAt(frame.ToWorld(piece.Centre), WallRowLayout.ToWorldDirection(piece), wall.Height))
                .ToList();
            if (row.Count == 0 || row.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value)
            {
                string problem = row.Count == 0 ? "There is already a row of walls here." : BuildPlan.TooLargeMessage();
                return BuildPlan.Refused(problem, PreviewFaces.ForOutline(room, point => frame.ToWorld(point)));
            }

            return BuildPlan.Ready(
                row.ConvertAll(piece => WallRowLayout.ToPiece(piece, wall, frame)),
                row.SelectMany(piece => WallRowLayout.FacesOf(piece, wall, frame)).ToList());
        }
    }
}
