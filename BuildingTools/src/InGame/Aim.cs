using System;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What the player looks at, and how high things are.</summary>
    internal static class Aim
    {
        private const float LongestLook = 40f;
        private const float LongestFall = 60f;
        private const float SameHeight = 0.05f;

        // Starts above a floor that the point lies on or in, because a ray does not see what it starts inside.
        private const float RayStart = 0.2f;

        public static readonly int SolidLayers =
            LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        private static readonly int GroundLayer = LayerMask.GetMask("terrain");

        /// <summary>Reaches further than the hammer, so large rooms can be drawn from one place.</summary>
        public static RaycastHit? FindPoint()
        {
            Transform camera = GameCamera.instance.transform;
            bool isHit = Physics.Raycast(
                camera.position, camera.forward, out RaycastHit hit, LongestLook, SolidLayers, QueryTriggerInteraction.Ignore);
            return isHit ? hit : (RaycastHit?)null;
        }

        /// <summary>The ground that the player looks at, straight through everything that is built on it.</summary>
        public static Vector3? FindGround()
        {
            Transform camera = GameCamera.instance.transform;
            bool isHit = Physics.Raycast(
                camera.position, camera.forward, out RaycastHit hit, LongestLook, GroundLayer, QueryTriggerInteraction.Ignore);
            return isHit ? hit.point : (Vector3?)null;
        }

        /// <summary>
        /// The ground that the player looks at, through plants, trees and stones, but not through anything that is built.
        /// Null when it is out of reach.
        /// </summary>
        public static RaycastHit? FindGroundBehindPlants(Player player, float reach)
        {
            Transform camera = GameCamera.instance.transform;
            bool isGround = Physics.Raycast(
                camera.position, camera.forward, out RaycastHit ground, LongestLook, GroundLayer, QueryTriggerInteraction.Ignore);
            if (!isGround || Vector3.Distance(player.m_eye.position, ground.point) >= reach)
            {
                return null;
            }

            RaycastHit[] hitsBefore = Physics.RaycastAll(
                camera.position, camera.forward, ground.distance, SolidLayers, QueryTriggerInteraction.Ignore);
            bool isBehindBuilding = Array.Exists(hitsBefore, hit => hit.collider.GetComponentInParent<WearNTear>() != null);
            return isBehindBuilding ? (RaycastHit?)null : ground;
        }

        /// <summary>The ground, or whatever stands on it, below a point. A point inside the ground gives the surface.</summary>
        public static float SolidHeightBelow(Vector3 point)
        {
            bool hasGround = ZoneSystem.instance.GetGroundHeight(point, out float ground);
            if (hasGround && ground >= point.y - SameHeight)
            {
                return ground;
            }

            bool isHit = Physics.Raycast(
                point + (Vector3.up * RayStart), Vector3.down, out RaycastHit hit, LongestFall, SolidLayers, QueryTriggerInteraction.Ignore);
            return isHit ? hit.point.y : ground;
        }

        /// <summary>The building piece that a point stands on, or null for the ground.</summary>
        public static Piece PieceBelow(Vector3 point, float distance)
        {
            bool isHit = Physics.Raycast(point, Vector3.down, out RaycastHit hit, distance, SolidLayers, QueryTriggerInteraction.Ignore);
            return isHit ? hit.collider.GetComponentInParent<Piece>() : null;
        }

        public static RaycastHit? CeilingAbove(Vector3 point)
        {
            bool isHit = Physics.Raycast(
                point, Vector3.up, out RaycastHit hit, LongestFall, SolidLayers, QueryTriggerInteraction.Ignore);
            return isHit && hit.collider.GetComponentInParent<Piece>() != null ? hit : (RaycastHit?)null;
        }
    }
}
