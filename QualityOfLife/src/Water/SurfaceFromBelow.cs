using System;
using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>
    /// The water surface as a diver sees it. The game has none from below. The waves are pictures that lie still in the world,
    /// so the graphics card draws them sharp and they stay in place when the camera moves.
    /// </summary>
    internal sealed class SurfaceFromBelow
    {
        private const int LastQueue = 3000;
        private const float LeastDepth = 0.15f;
        private const float SecondsBetweenColors = 1f / 20f;
        private const float SoftLightStrength = 0.45f;
        private const float FirstSquare = 9f;
        private const float SecondSquare = 6.3f;
        private const float Wobble = 0.16f;
        private const float WobbleReach = 6f;
        private const float SecondsInHour = 3600f;

        /// <summary>For each picture of the sky: how steep one must look before it begins to show, and before it is clear.</summary>
        private static readonly Vector2[] s_steepness = { new Vector2(0.66f, 0.8f), new Vector2(0.58f, 0.72f), new Vector2(0.48f, 0.64f), new Vector2(0.36f, 0.56f) };
        private static readonly Vector2 s_onlySky = new Vector2(0.74f, 0.88f);

        private readonly GameObject _holder = new GameObject("RyfylkiWaterFromBelow");
        private readonly SurfaceNet _net = new SurfaceNet();
        private readonly WaterLight _light = new WaterLight();
        private readonly SurfaceLayer _mirror;
        private readonly SurfaceLayer _openSky;
        private readonly List<SurfaceLayer> _softLights = new List<SurfaceLayer>();
        private readonly List<SurfaceLayer> _skies = new List<SurfaceLayer>();
        private readonly Color[] _colors;
        private readonly Vector2[][] _positions;
        private float _nextColors;

        public SurfaceFromBelow()
        {
            _colors = new Color[_net.Looks.Length];
            _positions = new[] { new Vector2[_net.Looks.Length], new Vector2[_net.Looks.Length] };
            int queue = LastQueue - 1 - (SurfaceTextures.Sets * (SurfaceTextures.Levels.Length + 1));
            _mirror = AddLayer(Texture2D.whiteTexture, queue++, look => 1f);
            for (int set = 0; set < SurfaceTextures.Sets; set++)
            {
                _softLights.Add(AddLayer(SurfaceTextures.SoftLight(set), queue++, look => SoftLightStrength));
            }

            for (int level = 0; level < SurfaceTextures.Levels.Length; level++)
            {
                Vector2 steepness = s_steepness[level];
                for (int set = 0; set < SurfaceTextures.Sets; set++)
                {
                    _skies.Add(AddLayer(SurfaceTextures.Sky(set, level), queue++, look => WaterLight.Smooth(steepness.x, steepness.y, look.y)));
                }
            }

            _openSky = AddLayer(Texture2D.whiteTexture, queue, look => WaterLight.Smooth(s_onlySky.x, s_onlySky.y, look.y));
        }

        public bool Exists => _holder != null;

        public void Hide()
        {
            _holder.SetActive(false);
            _nextColors = 0f;
        }

        /// <summary>Unity keeps models and materials that a script has made until they are removed.</summary>
        public void Destroy()
        {
            _mirror.Destroy();
            _openSky.Destroy();
            _softLights.ForEach(layer => layer.Destroy());
            _skies.ForEach(layer => layer.Destroy());
        }

        /// <summary>Water is the colour that everything fades to, and day is 1 at noon and 0 at night.</summary>
        public void Show(Transform camera, float surface, Color water, float day, bool hasWaves)
        {
            Vector3 eye = camera.position;
            float depth = Mathf.Max(LeastDepth, surface - eye.y);
            _holder.SetActive(true);
            _holder.transform.position = new Vector3(eye.x, eye.y + depth, eye.z);
            _holder.transform.localScale = new Vector3(depth, 1f, depth);
            if (hasWaves)
            {
                MoveWaves(eye, depth);
            }

            if (Time.unscaledTime >= _nextColors)
            {
                _nextColors = Time.unscaledTime + SecondsBetweenColors;
                _light.Prepare(water, day, QualityOfLifePlugin.Options.UnderwaterSight.Value);
                UpdateColors(depth, hasWaves);
            }
        }

        private SurfaceLayer AddLayer(Texture2D texture, int queue, Func<Vector3, float> strengthAt)
        {
            return new SurfaceLayer(_holder.transform, _net, texture, queue, Array.ConvertAll(_net.Looks, look => strengthAt(look)));
        }

        private void UpdateColors(float depth, bool hasWaves)
        {
            _openSky.SetActive(hasWaves);
            _softLights.ForEach(layer => layer.SetActive(hasWaves));
            _skies.ForEach(layer => layer.SetActive(hasWaves));
            Paint(depth, hasWaves ? _light.MirrorAt : (Func<Vector3, Color>)(look => _light.Water), _mirror);
            if (hasWaves)
            {
                Paint(depth, look => _light.Reflection, _softLights.ToArray());
                Paint(depth, _light.SkyAt, _skies.ToArray());
                _openSky.SetColors(_colors);
            }
        }

        private void Paint(float depth, Func<Vector3, Color> colorAt, params SurfaceLayer[] layers)
        {
            for (int i = 0; i < _colors.Length; i++)
            {
                Vector3 look = _net.Looks[i];
                _colors[i] = ToLinear(_light.Fade(colorAt(look), look, depth / look.y));
            }

            Array.ForEach(layers, layer => layer.SetColors(_colors));
        }

        /// <summary>The two sets of waves drift different ways, and swing a little so they change their shape.</summary>
        private void MoveWaves(Vector3 eye, float depth)
        {
            // All speeds fit a whole number of times in an hour, or the waves would jump then.
            float time = Mathf.Repeat(Time.time, SecondsInHour);
            float turn = time * 2f * Mathf.PI / SecondsInHour;
            for (int i = 0; i < _net.Places.Length; i++)
            {
                float left = _net.Places[i].x * depth;
                float forward = _net.Places[i].z * depth;
                float x = eye.x + left;
                float z = eye.z + forward;

                // Far away the points are too far apart for this.
                float swing = Wobble / (1f + (((left * left) + (forward * forward)) / (WobbleReach * WobbleReach)));
                if (swing > Wobble * 0.02f)
                {
                    float oldX = x;
                    x += swing * (Mathf.Sin((z * 0.9f) + (turn * 458f)) + (0.6f * Mathf.Sin((x * 1.7f) - (turn * 344f))));
                    z += swing * (Mathf.Sin((oldX * 0.8f) - (turn * 401f)) + (0.6f * Mathf.Sin((z * 1.5f) + (turn * 286f))));
                }

                _positions[0][i] = new Vector2((x / FirstSquare) + (time * 0.03f), (z / FirstSquare) + (time * 0.0125f));
                _positions[1][i] = new Vector2((z / SecondSquare) - (time * 0.025f), (time * 0.03f) - (x / SecondSquare));
            }

            for (int i = 0; i < _softLights.Count; i++)
            {
                _softLights[i].MoveTexture(_positions[i % SurfaceTextures.Sets]);
            }

            for (int i = 0; i < _skies.Count; i++)
            {
                _skies[i].MoveTexture(_positions[i % SurfaceTextures.Sets]);
            }
        }

        /// <summary>
        /// Unlike the colour of a material, Unity does not change the colours of a model to linear ones. This is a well-known
        /// close approximation that is much faster than Color.linear.
        /// </summary>
        private static Color ToLinear(Color color) => new Color(ToLinear(color.r), ToLinear(color.g), ToLinear(color.b), 1f);

        private static float ToLinear(float value) => value * ((value * ((value * 0.305306f) + 0.682171f)) + 0.012523f);
    }
}
