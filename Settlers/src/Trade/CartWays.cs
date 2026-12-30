using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;
using UnityEngine.AI;

namespace RyfylkiSettlers.Trade
{
    /// <summary>Finds ways that are wide enough for the cart, through a gate and along roads.</summary>
    internal static class CartWays
    {
        private const float SquareSize = 60f;
        private const float RoomAroundTown = 30f;
        private const float GateSearch = 4f;

        /// <summary>The game only makes the maps for walking around the ends of a way, and forgets them. This asks for the whole town.</summary>
        public static void AskForMaps(AreaRectangle town)
        {
            int columns = Mathf.CeilToInt((town.Width + 2f * RoomAroundTown) / SquareSize);
            int rows = Mathf.CeilToInt((town.Length + 2f * RoomAroundTown) / SquareSize);
            AreaRectangle all = new AreaRectangle(town.Center, town.Width + 2f * RoomAroundTown, town.Length + 2f * RoomAroundTown, town.Yaw);
            for (int i = 0; i < columns * rows; i++)
            {
                Vector3 place = all.PointAt((i % columns + 0.5f) / columns, (i / columns + 0.5f) / rows);
                Pathfinding.instance.GetPath(place, place, null, GentlePaths.CartWalker);
            }
        }

        /// <returns>From the first place through the gate to the last one, or null.</returns>
        public static List<Vector3> Find(Vector3 from, Entrance entrance, Vector3 to)
        {
            NavMeshQueryFilter cart = new NavMeshQueryFilter { agentTypeID = GentlePaths.CartTypeId, areaMask = NavMesh.AllAreas };
            Vector3 gate = entrance.Gate;
            gate.y = ZoneSystem.instance.GetGroundHeight(gate, out float height) ? Mathf.Max(gate.y, height) : gate.y;
            if (!NavMesh.SamplePosition(gate, out NavMeshHit middle, GateSearch, cart))
            {
                return null;
            }

            List<Vector3> first = FindDirect(from, middle.position);
            List<Vector3> second = first == null ? null : FindDirect(middle.position, to);
            return second == null ? null : first.Concat(second).ToList();
        }

        /// <returns>Null when there is no way.</returns>
        public static List<Vector3> FindDirect(Vector3 from, Vector3 to)
        {
            List<Vector3> way = new List<Vector3>();
            bool wereRoadsUsed = RoadPaths.AreUsed;
            RoadPaths.AreUsed = true;
            bool isFound = Pathfinding.instance.GetPath(from, to, way, GentlePaths.CartWalker, true);
            RoadPaths.AreUsed = wereRoadsUsed;

            // The game takes the nearest place that it can reach, up to 12 m away.
            const float nearEnough = 3f;
            return isFound && way.Count > 0 && Utils.DistanceXZ(way[way.Count - 1], to) < nearEnough && Utils.DistanceXZ(way[0], from) < nearEnough * 2f ? way : null;
        }
    }
}
