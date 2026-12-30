using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>
    /// Where the merchant and the cart are at this moment. It only depends on the time and the saved way, so all players see the
    /// same without any messages, and nothing on the way can stop the cart.
    /// </summary>
    internal static class MerchantWalk
    {
        /// <summary>In metres each second.</summary>
        public const float Speed = 1.8f;
        private const float SecondsToStart = 1.5f;
        private const float SecondsToTurn = 3f;
        private const float DistanceOfPuller = 2.1f;

        /// <summary>Between the shafts, seen from the middle of the cart.</summary>
        public static readonly Vector3 PullerPlace = new Vector3(0f, 0.05f, DistanceOfPuller);

        private static readonly int s_ground = LayerMask.GetMask("terrain", "static_solid", "Default", "piece");

        public static float SecondsOf(MerchantVisit visit) => visit.Way.IsEmpty ? 0f : visit.Way.Length / Speed + SecondsBefore(visit);

        public static bool IsWalking(MerchantVisit visit)
        {
            double seconds = SecondsSinceStart(visit);
            return visit.WalkStartsAt > 0d && seconds >= 0d && seconds < SecondsOf(visit);
        }

        public static void Move(Transform cart, MerchantVisit visit)
        {
            Quaternion standing = Quaternion.Euler(0f, visit.Yaw, 0f);
            if (!IsWalking(visit))
            {
                // Those who left wait at the end until the owner of the town removes them.
                if (!visit.IsLeaving || visit.WalkStartsAt <= 0d)
                {
                    cart.SetPositionAndRotation(visit.Place, standing);
                }

                return;
            }

            float seconds = (float)SecondsSinceStart(visit) - SecondsBefore(visit);
            if (seconds < 0f)
            {
                float share = Mathf.Clamp01(1f + seconds / SecondsToTurn);
                cart.SetPositionAndRotation(visit.Place, Quaternion.Slerp(standing, Quaternion.LookRotation(visit.Way.FirstDirection), share));
                return;
            }

            Vector3 middle = OnGround(visit.Way.PointAt(seconds * Speed));
            Vector3 front = OnGround(visit.Way.PointAt(seconds * Speed + DistanceOfPuller));
            cart.SetPositionAndRotation(middle, Quaternion.LookRotation(front - middle));
        }

        private static double SecondsSinceStart(MerchantVisit visit) => ZNet.instance.GetTimeSeconds() - visit.WalkStartsAt;

        /// <summary>To step in front of the cart and turn it around.</summary>
        private static float SecondsBefore(MerchantVisit visit) => visit.IsLeaving ? SecondsToStart + SecondsToTurn : 0f;

        /// <summary>Also on bridges and floors, but never on the beam above a gate.</summary>
        public static Vector3 OnGround(Vector3 point)
        {
            const float above = 1.2f;
            const float below = 3f;
            if (Physics.Raycast(point + Vector3.up * above, Vector3.down, out RaycastHit hit, above + below, s_ground, QueryTriggerInteraction.Ignore))
            {
                point.y = hit.point.y;
            }

            return point;
        }
    }
}
