using System.Collections.Generic;
using HarmonyLib;
using RyfylkiSettlers.Logic;
using UnityEngine;
using UnityEngine.AI;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Lets settlers prefer paths and paved roads. The ground of roads is marked in the maps that only settlers walk by, and all
    /// other ground counts as longer than it is.
    /// </summary>
    internal static class RoadPaths
    {
        /// <summary>The game uses 0 to 3.</summary>
        private const int RoadArea = 20;

        /// <summary>Floors that players built under the open sky. Only guards on their round prefer them.</summary>
        private const int FloorArea = 21;
        private const int WaterArea = 3;

        /// <summary>Settlers walk this many metres around deep water rather than swim one metre. When nothing else leads there, they swim.</summary>
        private const float CostOfSwimming = 12f;

        /// <summary>A settler walks this many metres on a road rather than one metre beside it.</summary>
        private const float CostBesideRoads = 2.5f;

        /// <summary>And a guard on patrol this many.</summary>
        private const float CostBesideRoadsOnPatrol = 5f;

        /// <summary>
        /// In metres. The maps keep 0.4 m to walls, because doors are narrow, but a settler needs 0.49 m. Without more room they
        /// walk against each corner.
        /// </summary>
        private const float RoomAtCorners = 0.4f;
        private const float LeastPaint = 0.5f;
        private const float HeightReserve = 1.5f;

        /// <summary>Shorter ways are not worth a detour.</summary>
        private const float ShortestDistance = 5f;

        /// <summary>The colours of the ground are moved by this much in the game.</summary>
        private static readonly Vector3 s_paintShift = new Vector3(0.5f, 0f, 0.5f);

        private static readonly NavMeshPath s_path = new NavMeshPath();

        /// <summary>False for somebody in a hurry.</summary>
        public static bool AreUsed { get; set; } = true;

        /// <summary>For guards on their round, who stay on roads and floors also when that is a long way around.</summary>
        public static bool IsPatrol { get; set; }

        /// <summary>Marks the roads in one square of the map. The square is 32 m wide, so this is never more than about a thousand checks.</summary>
        public static void Mark(Bounds square, List<NavMeshBuildSource> sources)
        {
            int left = Mathf.RoundToInt(square.min.x);
            int right = Mathf.RoundToInt(square.max.x);
            for (int z = Mathf.RoundToInt(square.min.z); z < Mathf.RoundToInt(square.max.z); z++)
            {
                MarkRow(left, right, z, sources);
            }
        }

        /// <summary>Replaces a way that was found by one that follows roads and goes around deep water.</summary>
        public static void Improve(List<Vector3> way, int agentTypeId)
        {
            if (way.Count < 2)
            {
                return;
            }

            bool usesRoads = AreUsed && Vector3.Distance(way[0], way[way.Count - 1]) >= ShortestDistance;
            float costToPrefer = IsPatrol ? CostBesideRoadsOnPatrol : CostBesideRoads;
            float costBesideRoads = usesRoads ? costToPrefer : 1f;
            NavMeshQueryFilter filter = FilterFor(agentTypeId);
            filter.SetAreaCost(FloorArea, IsPatrol ? 1f : costBesideRoads);
            filter.SetAreaCost(0, costBesideRoads);
            filter.SetAreaCost(WaterArea, costBesideRoads * CostOfSwimming);
            if (NavMesh.CalculatePath(way[0], way[way.Count - 1], filter, s_path) && s_path.status == NavMeshPathStatus.PathComplete)
            {
                way.Clear();
                way.AddRange(s_path.corners);
            }
        }

        /// <summary>Marks the floors among what the game found for one square of the map.</summary>
        public static void MarkFloors(List<NavMeshBuildSource> sources)
        {
            for (int i = 0; i < sources.Count; i++)
            {
                NavMeshBuildSource source = sources[i];
                if (source.component is Collider part && RoadSearch.IsOpenFloor(part))
                {
                    source.area = FloorArea;
                    sources[i] = source;
                }
            }
        }

        /// <summary>Moves each bend away from the wall that it goes around, as far as there is room.</summary>
        public static void WidenCorners(List<Vector3> way, int agentTypeId)
        {
            for (int i = 1; i < way.Count - 1; i++)
            {
                Vector3 outwards = WayCorner.Outwards(way[i - 1], way[i], way[i + 1]);
                Vector3 wider = way[i] + outwards * RoomAt(way[i], outwards, agentTypeId);
                if (outwards != Vector3.zero && CanWalkStraight(way[i - 1], wider, agentTypeId) && CanWalkStraight(wider, way[i + 1], agentTypeId))
                {
                    way[i] = wider;
                }
            }
        }

        public static bool CanWalkStraight(Vector3 from, Vector3 to, int agentTypeId)
        {
            // A corner lies exactly on the edge of the map, so the edge there is not in the way.
            const float edge = 0.1f;
            return !NavMesh.Raycast(from, to, out NavMeshHit wall, FilterFor(agentTypeId)) || Utils.DistanceXZ(wall.position, to) < edge;
        }

        /// <summary>For a step aside. Both places may be a little beside the map, as people do not stand exactly on it.</summary>
        public static bool HasRoom(Vector3 from, Vector3 to, int agentTypeId)
        {
            const float tolerance = 0.6f;
            const float toleranceAtEnd = 0.25f;
            NavMeshQueryFilter filter = FilterFor(agentTypeId);
            return NavMesh.SamplePosition(from, out NavMeshHit start, tolerance, filter)
                && NavMesh.SamplePosition(to, out NavMeshHit end, tolerance, filter)
                && Utils.DistanceXZ(end.position, to) < toleranceAtEnd
                && !NavMesh.Raycast(start.position, end.position, out NavMeshHit _, filter);
        }

        private static NavMeshQueryFilter FilterFor(int agentTypeId) => new NavMeshQueryFilter { agentTypeID = agentTypeId, areaMask = NavMesh.AllAreas };

        /// <summary>In the middle of a narrow passage when there is not enough room for more.</summary>
        private static float RoomAt(Vector3 corner, Vector3 outwards, int agentTypeId)
        {
            const float step = 0.05f;
            const float bothSides = 2f;
            Vector3 start = corner + outwards * step;
            bool isNarrow = NavMesh.Raycast(start, corner + outwards * RoomAtCorners * bothSides, out NavMeshHit wall, FilterFor(agentTypeId));
            return isNarrow ? Mathf.Min(RoomAtCorners, wall.distance / bothSides) : RoomAtCorners;
        }

        /// <summary>Neighbouring squares of road become one box, which is much faster than one box each.</summary>
        private static void MarkRow(int left, int right, int z, List<NavMeshBuildSource> sources)
        {
            int start = left;
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            for (int x = left; x <= right; x++)
            {
                float height = 0f;
                bool isRoad = x < right && IsRoad(new Vector3(x + 0.5f, 0f, z + 0.5f), out height);
                if (isRoad)
                {
                    lowest = Mathf.Min(lowest, height);
                    highest = Mathf.Max(highest, height);
                }
                else
                {
                    if (x > start)
                    {
                        sources.Add(MakeBox(new Vector3(start, lowest - HeightReserve, z), new Vector3(x, highest + HeightReserve, z + 1f)));
                    }

                    start = x + 1;
                    lowest = float.MaxValue;
                    highest = float.MinValue;
                }
            }
        }

        private static bool IsRoad(Vector3 point, out float height)
        {
            height = 0f;
            Heightmap ground = Heightmap.FindHeightmap(point);
            if (ground == null || !ground.GetWorldHeight(point, out height))
            {
                return false;
            }

            GroundKind kind = KindOf(ground, point);
            return kind == GroundKind.Path || kind == GroundKind.Paved;
        }

        public static GroundKind KindOf(Vector3 point)
        {
            Heightmap ground = Heightmap.FindHeightmap(point);
            return ground == null ? GroundKind.Plain : KindOf(ground, point);
        }

        private static GroundKind KindOf(Heightmap ground, Vector3 point)
        {
            // Red is a path, blue is paved, and green is a field. Deep snow has all three.
            Color paint = ground.GetPaintMask(point - s_paintShift);
            if (paint.g >= LeastPaint)
            {
                return paint.r > LeastPaint && paint.b > LeastPaint ? GroundKind.Plain : GroundKind.Field;
            }

            if (paint.b > LeastPaint)
            {
                return GroundKind.Paved;
            }

            return paint.r > LeastPaint ? GroundKind.Path : GroundKind.Plain;
        }

        private static NavMeshBuildSource MakeBox(Vector3 lowest, Vector3 highest)
        {
            return new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                transform = Matrix4x4.TRS((lowest + highest) * 0.5f, Quaternion.identity, Vector3.one),
                size = highest - lowest,
                area = RoadArea,
            };
        }
    }

    internal enum GroundKind
    {
        Plain,
        Path,
        Paved,
        Field,
    }

    /// <summary>Knows whether the game is working on a map for settlers.</summary>
    [HarmonyPatch(typeof(Pathfinding), "BuildTile")]
    internal static class SettlerMapPatch
    {
        private static readonly System.Reflection.FieldInfo s_place = AccessTools.Field(AccessTools.Inner(typeof(Pathfinding), "NavMeshTile"), "m_tile");

        public static bool IsForSettlers { get; private set; }

        private static void Prefix(object __0) => IsForSettlers = GentlePaths.IsOwn((Pathfinding.AgentType)((Vector3Int)s_place.GetValue(__0)).z);

        private static void Finalizer() => IsForSettlers = false;
    }

    [HarmonyPatch(typeof(NavMeshBuilder), nameof(NavMeshBuilder.CollectSources), typeof(Bounds), typeof(int), typeof(NavMeshCollectGeometry), typeof(int), typeof(List<NavMeshBuildMarkup>), typeof(List<NavMeshBuildSource>))]
    internal static class MarkRoadsPatch
    {
        private static readonly int s_water = LayerMask.GetMask("Water");

        /// <summary>The game asks a second time for the water only.</summary>
        private static void Postfix(Bounds __0, int __1, List<NavMeshBuildSource> __5)
        {
            if (SettlerMapPatch.IsForSettlers && (__1 & s_water) == 0)
            {
                RoadPaths.MarkFloors(__5);
                LadderSlopes.AddTo(__5);
                RoadPaths.Mark(__0, __5);
            }
        }
    }

    [HarmonyPatch(typeof(Pathfinding), nameof(Pathfinding.GetPath))]
    internal static class FollowRoadsPatch
    {
        private static void Postfix(List<Vector3> path, Pathfinding.AgentType agentType, bool __result)
        {
            if (__result && path != null && GentlePaths.IsOwn(agentType))
            {
                RoadPaths.Improve(path, GentlePaths.IdOf(agentType));
                if (agentType == GentlePaths.Walker)
                {
                    RoadPaths.WidenCorners(path, GentlePaths.IdOf(agentType));
                }
            }
        }
    }
}
