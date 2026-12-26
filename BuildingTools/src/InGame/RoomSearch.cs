using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Finds the room the player means.</summary>
    internal static class RoomSearch
    {
        private const float LongestLook = 40f;

        /// <summary>First where the player looks, then the held piece, then where the player stands.</summary>
        public static WalledRoom Find(FillRequest request, IEnumerable<StandingWall> walls, FloorFrame frame, StandingWall targetWall)
        {
            List<Vector2> positions = new List<Vector2>();
            Transform camera = GameCamera.instance.transform;
            Plane levelPlane = new Plane(Vector3.up, frame.Origin);
            if (levelPlane.Raycast(new Ray(camera.position, camera.forward), out float distance) && distance < LongestLook)
            {
                positions.Add(frame.ToPlan(camera.position + (camera.forward * distance)));
            }

            positions.Add(frame.ToPlan(request.HeldPiece.position));
            positions.Add(frame.ToPlan(request.Player.transform.position));
            return RoomFinder.FindRoomAround(
                walls.Select(wall => wall.ToSegment(frame)).ToList(),
                positions,
                BuildingToolsPlugin.Instance.WallJoinDistance.Value,
                targetWall == null ? (Vector2?)null : frame.ToPlan(targetWall.Middle));
        }
    }
}
