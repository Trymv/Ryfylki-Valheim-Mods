using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>What is below and around a place: deep water, a long way down, or a wall in front of the eyes.</summary>
    internal static class Footing
    {
        /// <summary>Settlers swim in water deeper than this, in metres.</summary>
        private const float DeepestWading = 1.1f;
        private const float DeepestGround = 30f;

        /// <summary>A place this far above the natural ground is a tower, a wall or an upper floor.</summary>
        private const float HighPlace = 2.5f;
        private const float EyeHeight = 1.6f;
        private const float FarView = 12f;
        private const float DegreesBetweenViews = 30f;

        private static readonly int s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        /// <summary>Not on bridges and docks above the water.</summary>
        public static bool IsDeepWater(Vector3 place)
        {
            float surface = Floating.GetLiquidLevel(place, 0f);
            if (surface < place.y - DeepestGround)
            {
                return false;
            }

            Vector3 above = new Vector3(place.x, Mathf.Max(place.y, surface) + 0.5f, place.z);
            return Physics.Raycast(above, Vector3.down, out RaycastHit ground, DeepestGround, s_solidLayers, QueryTriggerInteraction.Ignore) && surface - ground.point.y > DeepestWading;
        }

        public static bool IsHigh(Vector3 place) => ZoneSystem.instance.GetGroundHeight(place, out float ground) && place.y - ground > HighPlace;

        /// <summary>Neither in a house nor on a tower.</summary>
        public static bool IsInTheOpen(Vector3 place)
        {
            const float roofHeight = 12f;
            return !IsHigh(place) && !Physics.Raycast(place + Vector3.up, Vector3.up, roofHeight, LayerMask.GetMask("piece"), QueryTriggerInteraction.Ignore);
        }

        public static bool HasFloor(Vector3 place) => Physics.Raycast(place + Vector3.up, Vector3.down, HighPlace, s_solidLayers, QueryTriggerInteraction.Ignore);

        public static bool IsBlocked(Vector3 from, Vector3 to) => Physics.Linecast(from, to, s_solidLayers, QueryTriggerInteraction.Ignore);

        /// <param name="ignored">What the line may end in.</param>
        public static bool IsBlocked(Vector3 from, Vector3 to, Component ignored)
        {
            return Physics.Linecast(from, to, out RaycastHit hit, s_solidLayers, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(ignored.transform);
        }

        /// <param name="wanted">The best direction, in degrees around the upright axis.</param>
        /// <returns>The direction nearest to the wanted one that does not look into a wall, or the one with the farthest view.</returns>
        public static float FindView(Vector3 place, float wanted)
        {
            float best = wanted;
            float farthest = 0f;
            for (int i = 0; i < 360f / DegreesBetweenViews && farthest < FarView; i++)
            {
                // First straight on, and then a bit more to the left and to the right each time.
                float turn = (i + 1) / 2 * DegreesBetweenViews * (i % 2 == 0 ? 1f : -1f);
                float view = ViewDistance(place, wanted + turn);
                if (view > farthest)
                {
                    farthest = view;
                    best = wanted + turn;
                }
            }

            return best;
        }

        private static float ViewDistance(Vector3 place, float yaw)
        {
            Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            return Physics.Raycast(place + Vector3.up * EyeHeight, direction, out RaycastHit hit, FarView, s_solidLayers, QueryTriggerInteraction.Ignore) ? hit.distance : FarView;
        }
    }
}
