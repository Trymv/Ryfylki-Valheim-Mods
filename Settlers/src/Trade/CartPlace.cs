using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>Finds flat and free ground for the cart of the merchant: best on a paved road, then on a path, and never on a field.</summary>
    internal static class CartPlace
    {
        private const float DistanceBetweenChecks = 2f;

        /// <summary>For very large towns the checks are further apart, so there are never many more than this.</summary>
        private const float MostChecks = 4000f;
        private const float DistanceBetweenPlaces = 5f;
        private const float NearestToTable = 5f;
        private const float NearestToGate = 6f;
        private const float LargestDifference = 0.7f;
        private const float RoomAboveGround = 0.5f;
        private const float RoadCheck = 1.2f;

        /// <summary>Of the nine points around the cart.</summary>
        private const int FewestOnRoad = 5;
        private const int MostOnPaved = 10;
        private const int MostOnPath = 5;
        private const int MostOnGround = 6;

        /// <summary>Half of the room for the cart, and the merchant in front of it.</summary>
        private static readonly Vector3 s_room = new Vector3(1.8f, 1f, 2.6f);
        private static readonly int s_blockingLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle", "character", "character_net");
        private static readonly float[] s_directions = { 0f, 45f, 90f, 135f };

        /// <returns>The best ones first.</returns>
        public static List<Vector3> FindInside(CommanderTable table)
        {
            List<(Vector3 Place, GroundKind Kind)> checks = Checks(table).Select(place => (place, KindAround(place))).Where(check => check.Item2 != GroundKind.Field).ToList();
            return ChooseBest(table, checks, GroundKind.Paved, MostOnPaved)
                .Concat(ChooseBest(table, checks, GroundKind.Path, MostOnPath))
                .Concat(ChooseBest(table, checks, GroundKind.Plain, MostOnGround))
                .ToList();
        }

        /// <summary>For a merchant who cannot come in.</summary>
        public static bool TryFindOutside(CommanderTable table, Entrance entrance, out Vector3 place, out float yaw)
        {
            const int attempts = 60;
            const float farthest = 30f;
            place = Vector3.zero;
            yaw = 0f;
            bool isFound = false;
            for (int i = 0; !isFound && i < attempts; i++)
            {
                yaw = Random.Range(0f, 360f);
                float distance = Mathf.Lerp(NearestToGate, farthest, (float)i / attempts);
                place = entrance.Border + Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * entrance.DirectionOut * distance;
                isFound = !table.Record.Area.Contains(place) && IsFree(ref place, yaw);
            }

            return isFound;
        }

        public static bool IsFree(ref Vector3 place, float yaw)
        {
            if (!ZoneSystem.instance.GetGroundHeight(place, out float height) || height < ZoneSystem.instance.m_waterLevel)
            {
                return false;
            }

            place.y = height;
            Vector3 middle = place;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3[] corners = { new Vector3(-s_room.x, 0f, -s_room.z), new Vector3(s_room.x, 0f, -s_room.z), new Vector3(-s_room.x, 0f, s_room.z), new Vector3(s_room.x, 0f, s_room.z) };
            bool isFlat = corners.All(corner => ZoneSystem.instance.GetGroundHeight(middle + turn * corner, out float cornerHeight) && Mathf.Abs(cornerHeight - middle.y) < LargestDifference);
            return isFlat && !Physics.CheckBox(middle + Vector3.up * (s_room.y + RoomAboveGround), s_room, turn, s_blockingLayers);
        }

        private static IEnumerable<Vector3> Checks(CommanderTable table)
        {
            AreaRectangle area = table.Record.Area;
            float distance = Mathf.Max(DistanceBetweenChecks, Mathf.Sqrt(area.Size / MostChecks));
            int columns = Mathf.Max(1, Mathf.FloorToInt(area.Width / distance));
            int rows = Mathf.Max(1, Mathf.FloorToInt(area.Length / distance));
            return Enumerable.Range(0, columns * rows)
                .Select(i => area.PointAt((i % columns + 0.5f) / columns, (i / columns + 0.5f) / rows))
                .Where(place => Utils.DistanceXZ(place, table.transform.position) > NearestToTable && table.Record.Gates.TrueForAll(gate => Utils.DistanceXZ(place, gate) > NearestToGate));
        }

        /// <summary>A field if any of it is one, and a road if most of it is one.</summary>
        private static GroundKind KindAround(Vector3 place)
        {
            List<GroundKind> kinds = Enumerable.Range(0, 9).Select(i => RoadPaths.KindOf(place + new Vector3(i % 3 - 1, 0f, i / 3 - 1) * RoadCheck)).ToList();
            if (kinds.Contains(GroundKind.Field))
            {
                return GroundKind.Field;
            }

            int paved = kinds.Count(kind => kind == GroundKind.Paved);
            int path = kinds.Count(kind => kind == GroundKind.Path);
            if (paved >= FewestOnRoad)
            {
                return GroundKind.Paved;
            }

            return paved + path >= FewestOnRoad ? GroundKind.Path : GroundKind.Plain;
        }

        /// <summary>Near the table first, and not all beside each other.</summary>
        private static List<Vector3> ChooseBest(CommanderTable table, List<(Vector3 Place, GroundKind Kind)> checks, GroundKind kind, int most)
        {
            List<Vector3> chosen = new List<Vector3>();
            List<Vector3> sorted = checks.Where(check => check.Kind == kind).Select(check => check.Place).OrderBy(place => Utils.DistanceXZ(place, table.transform.position)).ToList();
            for (int i = 0; i < sorted.Count && chosen.Count < most; i++)
            {
                Vector3 place = sorted[i];
                if (chosen.TrueForAll(other => Utils.DistanceXZ(other, place) > DistanceBetweenPlaces) && s_directions.Any(yaw => IsFree(ref place, yaw)))
                {
                    chosen.Add(place);
                }
            }

            return chosen;
        }
    }
}
