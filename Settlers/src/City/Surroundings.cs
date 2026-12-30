using System.Collections.Generic;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>The kinds of land around a town, from the generator of the world, so nothing needs to be loaded.</summary>
    internal sealed class Surroundings
    {
        private const int Rings = 12;
        private const int PlacesInRing = 24;
        private const float WaterLevel = 30f;

        private static readonly Dictionary<long, Surroundings> s_known = new Dictionary<long, Surroundings>();

        private readonly Vector3 _middle;
        private readonly float _distance;

        private Surroundings(Vector3 middle, float distance)
        {
            _middle = middle;
            _distance = distance;
            for (int ring = 0; ring <= Rings; ring++)
            {
                for (int i = 0; i < PlacesInRing; i++)
                {
                    float angle = i * Mathf.PI * 2f / PlacesInRing;
                    float radius = distance * ring / Rings;
                    AddPlace(middle.x + Mathf.Cos(angle) * radius, middle.z + Mathf.Sin(angle) * radius);
                }
            }
        }

        public Heightmap.Biome Land { get; private set; }

        public static Surroundings Of(CommanderTable table)
        {
            long tableId = ObjectId.Of(table);
            Vector3 middle = table.Record.Area.Center;
            float distance = SettlersPlugin.Options.TripDistance.Value;
            if (!s_known.TryGetValue(tableId, out Surroundings known) || known._middle != middle || !Mathf.Approximately(known._distance, distance))
            {
                known = new Surroundings(middle, distance);
                s_known[tableId] = known;
            }

            return known;
        }

        private void AddPlace(float x, float z)
        {
            if (WorldGenerator.instance.GetHeight(x, z) > WaterLevel)
            {
                Land |= WorldGenerator.instance.GetBiome(x, z);
            }
        }
    }
}
