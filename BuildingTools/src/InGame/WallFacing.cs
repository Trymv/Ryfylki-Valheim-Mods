using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Many walls have a nice side and a back with beams. New walls turn the same side towards the player as the ghost
    /// piece does. A row faces out along the direction from the start to the end of its wall shape, so swapping those
    /// two turns every piece around.
    /// </summary>
    internal static class WallFacing
    {
        /// <summary>Below this the ghost piece stands so much across the wall that it does not show a direction itself.</summary>
        private const float SmallestAgreement = 0.5f;

        /// <summary>The held wall for a row along these lines, facing like the ghost piece does at the wall the player looks at.</summary>
        public static WallShape AlongLines(FillRequest request, IEnumerable<WallSegment> lines, FloorFrame frame, StandingWall targetWall)
        {
            WallShape wall = request.HeldShape.Wall;
            Vector3 place = targetWall == null ? request.Position : targetWall.Middle;
            Vector2 point = frame.ToPlan(place);
            WallSegment closest = lines.OrderBy(line => PolygonMath.DistanceToSegment(line.Start, line.End, point)).First();
            Vector3 outward = OutwardOf(frame.ToWorld(closest.End) - frame.ToWorld(closest.Start));
            return IsTurned(request.HeldRotation * OutwardOf(wall.End - wall.Start), outward, place) ? Turned(wall) : wall;
        }

        public static WallShape AlongRoom(FillRequest request, WalledRoom room, FloorFrame frame, StandingWall targetWall)
        {
            return AlongLines(request, SidesOf(room.Boundary), frame, targetWall);
        }

        /// <summary>True when a wall that faces one way must be turned around to look like the held one from where the player stands.</summary>
        public static bool IsTurned(Vector3 heldFacing, Vector3 facing, Vector3 place)
        {
            float agreement = Vector3.Dot(heldFacing.normalized, facing.normalized);
            if (Mathf.Abs(agreement) > SmallestAgreement)
            {
                return agreement < 0f;
            }

            Vector3 toCamera = GameCamera.instance.transform.position - place;
            return Vector3.Dot(heldFacing, toCamera) > 0f != Vector3.Dot(facing, toCamera) > 0f;
        }

        public static List<WallSegment> SidesOf(IReadOnlyList<Vector2> boundary)
        {
            return boundary.Select((corner, i) => new WallSegment(corner, boundary[(i + 1) % boundary.Count])).ToList();
        }

        public static Vector3 OutwardOf(Vector3 direction) => Vector3.Cross(Vector3.up, direction).normalized;

        public static WallShape Turned(WallShape wall)
        {
            return new WallShape
            {
                Start = wall.End,
                End = wall.Start,
                Bottom = wall.Bottom,
                Top = wall.Top,
                Thickness = wall.Thickness,
                IsRectangular = wall.IsRectangular,
                IsDoor = wall.IsDoor,
                IsWindow = wall.IsWindow
            };
        }
    }

    /// <summary>
    /// For drawn rooms and chimneys: the side of the ghost piece that the player saw when the tool was chosen becomes the
    /// outside. It is decided once, because the ghost piece is hidden and the player walks around while drawing.
    /// </summary>
    internal sealed class SeenSide
    {
        private WallShape _heldWall;
        private WallShape _facingWall;

        public WallShape OutsideOf(FillRequest request)
        {
            WallShape wall = request.HeldShape.Wall;
            if (_heldWall != wall)
            {
                _heldWall = wall;
                Vector3 facing = request.HeldRotation * WallFacing.OutwardOf(wall.End - wall.Start);
                _facingWall = Vector3.Dot(facing, GameCamera.instance.transform.forward) > 0f ? WallFacing.Turned(wall) : wall;
            }

            return _facingWall;
        }

        public void Forget() => _heldWall = null;
    }
}
