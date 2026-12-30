using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    public static class Compass
    {
        private static readonly string[] s_names = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

        /// <summary>The direction on the map, where north is up.</summary>
        public static string DirectionOf(Vector3 from, Vector3 to)
        {
            float degrees = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
            return s_names[(Mathf.RoundToInt(degrees / 45f) + s_names.Length) % s_names.Length];
        }
    }
}
