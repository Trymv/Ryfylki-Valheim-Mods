using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>
    /// Lets the camera follow a diver, and limits how far they see. The game has no water seen from below, so
    /// <see cref="SurfaceFromBelow"/> hides the sky.
    /// </summary>
    internal static class UnderwaterView
    {
        private const float AnyDepth = -10000f;
        private const float SheetHeight = 0.3f;
        private const float VisibleAtLimit = 0.05f;
        private static readonly int s_sunFogColor = Shader.PropertyToID("_SunFogColor");
        private static readonly Color s_dayColor = new Color(0.03f, 0.2f, 0.26f);
        private static readonly Color s_nightColor = new Color(0.01f, 0.04f, 0.06f);

        private static SurfaceFromBelow s_surface;
        private static float s_day = 1f;
        private static Color s_color = s_dayColor;

        private static bool IsCameraUnder
        {
            get
            {
                Camera camera = Utils.GetMainCamera();
                return Diving.IsActive && Player.m_localPlayer != null && camera != null && camera.transform.position.y < Player.m_localPlayer.GetLiquidLevel();
            }
        }

        public static void Update(Player player)
        {
            if (!IsCameraUnder)
            {
                Hide();
                return;
            }

            if (s_surface == null || !s_surface.Exists)
            {
                s_surface?.Destroy();
                s_surface = new SurfaceFromBelow();
            }

            s_surface.Show(Utils.GetMainCamera().transform, player.GetLiquidLevel() + SheetHeight, s_color, s_day, QualityOfLifePlugin.Options.WaterSurface.Value);
        }

        public static void Hide()
        {
            if (s_surface != null && s_surface.Exists)
            {
                s_surface.Hide();
            }
        }

        public static void Draw()
        {
            if (IsCameraUnder)
            {
                GuiTools.Fill(new Rect(0f, 0f, GuiTools.Width, GuiTools.DesignHeight), new Color(s_color.r, s_color.g, s_color.b, 0.25f));
            }
        }

        /// <summary>How thick the fog must be to hide almost everything at a distance.</summary>
        private static float FogDensityFor(float distance)
        {
            float thickness = -Mathf.Log(VisibleAtLimit);
            return (RenderSettings.fogMode == FogMode.ExponentialSquared ? Mathf.Sqrt(thickness) : thickness) / distance;
        }

        /// <summary>The game sets the fog again every time, so nothing has to be put back.</summary>
        [HarmonyPatch(typeof(EnvMan), "SetEnv")]
        internal static class FogPatch
        {
            private static void Postfix(float dayInt)
            {
                if (!IsCameraUnder)
                {
                    return;
                }

                s_day = dayInt;
                s_color = Color.Lerp(s_nightColor, s_dayColor, dayInt);
                RenderSettings.fogColor = s_color;
                RenderSettings.fogDensity = Mathf.Max(RenderSettings.fogDensity, FogDensityFor(QualityOfLifePlugin.Options.UnderwaterSight.Value));
                Shader.SetGlobalColor(s_sunFogColor, s_color);
            }
        }

        /// <summary>The game keeps the camera above the water.</summary>
        [HarmonyPatch(typeof(GameCamera), "GetCameraPosition")]
        internal static class CameraPatch
        {
            private static void Prefix(GameCamera __instance, out float __state)
            {
                __state = __instance.m_minWaterDistance;
                if (Diving.IsUnder)
                {
                    __instance.m_minWaterDistance = AnyDepth;
                }
            }

            private static void Finalizer(GameCamera __instance, float __state) => __instance.m_minWaterDistance = __state;
        }
    }
}
