using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Keeps settlers on towers and walls from walking over the edge.</summary>
    internal static class EdgeGuard
    {
        private const float LookAhead = 0.45f;

        /// <summary>In degrees from where the settler wants to go.</summary>
        private static readonly float[] s_turns = { 40f, -40f, 80f, -80f };

        public static void Check(SettlerBody body)
        {
            Vector3 place = body.transform.position;
            Vector3 direction = body.GetMoveDir();
            if (direction.sqrMagnitude < 0.01f || !Footing.IsHigh(place) || !Footing.HasFloor(place) || HasFloorAhead(place, direction))
            {
                return;
            }

            body.SetMoveDir(s_turns
                .Select(turn => Quaternion.Euler(0f, turn, 0f) * direction)
                .Where(other => HasFloorAhead(place, other))
                .DefaultIfEmpty(Vector3.zero)
                .First());
        }

        private static bool HasFloorAhead(Vector3 place, Vector3 direction) => Footing.HasFloor(place + new Vector3(direction.x, 0f, direction.z).normalized * LookAhead);
    }
}
