using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>Tilts the body of a diver the way they swim. Only the model is turned, and only on this PC.</summary>
    [HarmonyPatch(typeof(Character), "UpdateGroundTilt")]
    internal static class DivingPose
    {
        private const float SteepestTilt = 60f;
        private const float DegreesPerSecond = 120f;
        private static readonly Vector3 s_middle = new Vector3(0f, 1f, 0f);

        private static Transform s_model;
        private static Vector3 s_normalPlace;
        private static float s_tilt;

        private static void Postfix(Character __instance, float dt)
        {
            if (__instance != Player.m_localPlayer)
            {
                return;
            }

            float wanted = Diving.IsActive ? Mathf.Clamp(-Diving.Pitch, -SteepestTilt, SteepestTilt) : 0f;
            Transform model = __instance.GetVisual().transform;
            if (model != s_model)
            {
                s_model = model;
                s_normalPlace = model.localPosition;
                s_tilt = 0f;
            }

            if (Mathf.Approximately(s_tilt, 0f) && Mathf.Approximately(wanted, 0f))
            {
                return;
            }

            s_tilt = Mathf.MoveTowards(s_tilt, wanted, DegreesPerSecond * dt);
            Quaternion rotation = Quaternion.Euler(s_tilt, 0f, 0f);
            model.localRotation = rotation;
            model.localPosition = s_normalPlace + s_middle - (rotation * s_middle);
        }
    }
}
