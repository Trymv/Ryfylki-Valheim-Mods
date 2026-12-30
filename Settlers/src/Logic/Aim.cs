using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Where to aim so that an arrow, which falls on its way, hits.</summary>
    public static class Aim
    {
        /// <param name="speed">In metres each second.</param>
        /// <param name="gravity">In metres each second, each second.</param>
        public static Vector3 Direction(Vector3 from, Vector3 target, float speed, float gravity)
        {
            const int refinements = 4;
            Vector3 aimed = target;
            for (int i = 0; i < refinements; i++)
            {
                float seconds = (aimed - from).magnitude / Mathf.Max(1f, speed);
                aimed = target + new Vector3(0f, 0.5f * gravity * seconds * seconds, 0f);
            }

            return (aimed - from).normalized;
        }
    }
}
