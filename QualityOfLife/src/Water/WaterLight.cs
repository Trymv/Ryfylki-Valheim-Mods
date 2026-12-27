using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>
    /// The colours of the water surface seen from below. Right above, light comes through from the sky. At a flat angle the
    /// surface works as a mirror and shows the dark water. The pictures of the waves mix the two, as in real water.
    /// </summary>
    internal sealed class WaterLight
    {
        private const float Refraction = 1.333f;
        private const float FadeStrength = 2.2f;
        private const float LeastLight = 0.3f;
        private const float WidestLight = 1.6f;
        private static readonly Color s_daySky = new Color(0.42f, 0.72f, 0.86f);
        private static readonly Color s_dayHorizon = new Color(0.72f, 0.88f, 0.92f);
        private static readonly Color s_nightSky = new Color(0.06f, 0.12f, 0.2f);
        private static readonly Color s_nightHorizon = new Color(0.11f, 0.19f, 0.27f);
        private static readonly Color s_sunlight = new Color(1f, 0.95f, 0.8f);

        private Color _sky;
        private Color _horizon;
        private Vector3 _sun;
        private float _sunStrength;
        private float _sight;

        public Color Water { get; private set; }

        /// <summary>The light that waves catch outside the bright window.</summary>
        public Color Reflection { get; private set; }

        /// <summary>Day is 1 at noon and 0 at night.</summary>
        public void Prepare(Color water, float day, float sight)
        {
            Light sun = EnvMan.instance.m_dirLight;
            Water = water;
            _sky = Color.Lerp(s_nightSky, s_daySky, day);
            _horizon = Color.Lerp(s_nightHorizon, s_dayHorizon, day);
            Reflection = Color.Lerp(_sky, _horizon, 0.3f) * 0.75f;
            _sun = -sun.transform.forward;
            _sunStrength = Mathf.Clamp01(sun.intensity) * Mathf.Lerp(0.3f, 1f, day);
            _sight = sight;
        }

        public Color MirrorAt(Vector3 look) => Color.Lerp(Water * 1.15f, Reflection, 0.12f + (0.12f * look.y));

        /// <summary>The surface bends the light, so the whole sky is seen in a circle right above.</summary>
        public Color SkyAt(Vector3 look)
        {
            float outside = Mathf.Sqrt(Mathf.Max(0f, 1f - (Refraction * Refraction * (1f - (look.y * look.y)))));
            Vector3 bent = new Vector3(look.x * Refraction, outside, look.z * Refraction).normalized;
            float sun = Mathf.Max(0f, Vector3.Dot(bent, _sun));
            float glow = sun <= 0f ? 0f : ((0.3f * Mathf.Pow(sun, 10f)) + (0.9f * Mathf.Pow(sun, 120f))) * _sunStrength;
            return Color.Lerp(_horizon, _sky, Smooth(0f, 0.9f, bent.y)) + (s_sunlight * glow);
        }

        /// <summary>What is far away disappears in the water. The distance is how far away the surface is that way.</summary>
        public Color Fade(Color color, Vector3 look, float distance)
        {
            float far = distance / _sight;
            float sideways = distance * Mathf.Sqrt(Mathf.Max(0f, 1f - (look.y * look.y)));

            // A little light always stays right above, so the way up can be found from any depth.
            float seen = Mathf.Max(Mathf.Exp(-FadeStrength * far * far), LeastLight * (1f - (sideways / (_sight * WidestLight))));
            return Color.Lerp(Water, color, seen);
        }

        public static float Smooth(float from, float to, float value)
        {
            float part = Mathf.Clamp01((value - from) / (to - from));
            return part * part * (3f - (2f * part));
        }
    }
}
