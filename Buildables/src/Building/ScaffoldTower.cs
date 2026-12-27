using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildables.Climbing;
using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Building
{
    /// <summary>Finds the scaffolding or hanging platform that the player means, and those connected to it.</summary>
    internal static class ScaffoldTower
    {
        private const float AimDistance = 30f;
        private const float NearDistance = 2.5f;
        private const float SameCorner = 0.3f;

        /// <summary>A scaffolding that is turned upside down would lead back to the one below, without end.</summary>
        private const float SameDirection = 0.95f;

        /// <summary>Two scaffoldings whose bottoms are further apart sideways cannot share a corner.</summary>
        private const float LongestDiagonal = 4.8f;

        /// <summary>The aimed one, otherwise the climbed one, otherwise the nearest. Null when there is none.</summary>
        /// <typeparam name="T">AdjustablePiece for only scaffoldings, or TowerPart for hanging platforms too.</typeparam>
        public static T FindCurrent<T>(Player player)
            where T : TowerPart
        {
            return FindAimed<T>() ?? FindClimbed<T>() ?? FindNearest<T>(player.transform.position);
        }

        public static AdjustablePiece FindTop(AdjustablePiece scaffold)
        {
            AdjustablePiece top = scaffold;
            AdjustablePiece above = FindAbove(top);
            while (above != null)
            {
                top = above;
                above = FindAbove(top);
            }

            return top;
        }

        /// <summary>Everything that is connected, directly or through others. The highest one is first.</summary>
        public static List<TowerPart> FindConnected(TowerPart start, int limit)
        {
            List<TowerPart> unvisited = Parts().Where(part => part != start).ToList();
            List<TowerPart> connected = new List<TowerPart> { start };
            for (int i = 0; i < connected.Count && connected.Count < limit; i++)
            {
                TowerPart current = connected[i];
                List<TowerPart> neighbours = unvisited.Where(other => IsConnected(current, other)).Take(limit - connected.Count).ToList();
                connected.AddRange(neighbours);
                unvisited.RemoveAll(neighbours.Contains);
            }

            return connected.OrderByDescending(part => part.Top.y).ToList();
        }

        private static IEnumerable<AdjustablePiece> Scaffolds() => AdjustablePiece.Built.Where(piece => piece != null && piece.IsScaffold && piece.IsBuilt);

        private static IEnumerable<TowerPart> Parts() => Scaffolds().Concat<TowerPart>(HangingPlatform.Built.Where(platform => platform != null && platform.IsBuilt));

        private static T FindAimed<T>()
            where T : TowerPart
        {
            Transform camera = GameCamera.instance.transform;
            bool isHit = Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, AimDistance, ClimbSpace.SolidLayers, QueryTriggerInteraction.Ignore);
            return isHit ? AsPart<T>(hit.collider) : null;
        }

        private static T FindClimbed<T>()
            where T : TowerPart
        {
            return Climber.Ladder == null ? null : AsPart<T>(Climber.Ladder);
        }

        /// <summary>A real null, so that the caller can use ??.</summary>
        private static T AsPart<T>(Component component)
            where T : TowerPart
        {
            T part = component.GetComponentInParent<T>();
            return part != null && part.IsInTower && part.IsBuilt ? part : null;
        }

        private static T FindNearest<T>(Vector3 position)
            where T : TowerPart
        {
            return Parts().OfType<T>().Where(part => DistanceTo(part, position) < NearDistance).OrderBy(part => DistanceTo(part, position)).FirstOrDefault();
        }

        private static float DistanceTo(TowerPart part, Vector3 position)
        {
            Vector3 local = part.transform.InverseTransformPoint(position);
            float x = Mathf.Clamp(local.x, -part.HalfSize.x, part.HalfSize.x);
            float z = Mathf.Clamp(local.z, -part.HalfSize.y, part.HalfSize.y);
            return Vector3.Distance(local, new Vector3(x, Mathf.Clamp(local.y, 0f, part.Height), z));
        }

        private static AdjustablePiece FindAbove(AdjustablePiece scaffold)
        {
            return Scaffolds().FirstOrDefault(other => other != scaffold && Vector3.Dot(other.transform.up, scaffold.transform.up) > SameDirection && Vector3.Distance(other.transform.position, scaffold.Top) < SameCorner);
        }

        private static bool IsConnected(TowerPart first, TowerPart second)
        {
            Vector3 distance = second.transform.position - first.transform.position;
            float highest = Mathf.Max(first.Height, second.Height) + SameCorner;
            if (Mathf.Abs(distance.x) > LongestDiagonal || Mathf.Abs(distance.z) > LongestDiagonal || Mathf.Abs(distance.y) > highest)
            {
                return false;
            }

            if (first is HangingPlatform || second is HangingPlatform)
            {
                return CornersOf(first).Exists(corner => IsAtFloor(second, corner)) || CornersOf(second).Exists(corner => IsAtFloor(first, corner));
            }

            List<Vector3> corners = CornersOf(second);
            return CornersOf(first).Exists(corner => corners.Exists(other => (other - corner).sqrMagnitude < SameCorner * SameCorner));
        }

        /// <summary>A platform can also stand along the side of another piece, where they share no corner.</summary>
        private static bool IsAtFloor(TowerPart part, Vector3 corner)
        {
            Vector3 local = part.transform.InverseTransformPoint(corner);
            bool isInside = Mathf.Abs(local.x) < part.HalfSize.x + SameCorner && Mathf.Abs(local.z) < part.HalfSize.y + SameCorner;
            return isInside && (Mathf.Abs(local.y) < SameCorner || Mathf.Abs(local.y - part.Height) < SameCorner);
        }

        private static List<Vector3> CornersOf(TowerPart part)
        {
            List<Vector3> corners = new List<Vector3>();
            foreach (Vector2 corner in ScaffoldModel.Corners(part.HalfSize.x, part.HalfSize.y))
            {
                corners.Add(part.transform.TransformPoint(new Vector3(corner.x, 0f, corner.y)));
                corners.Add(part.transform.TransformPoint(new Vector3(corner.x, part.Height, corner.y)));
            }

            return corners;
        }
    }
}
