using System.Collections.Generic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>A live picture of a settler, taken by a small camera in front of them.</summary>
    internal sealed class Portrait : MonoBehaviour
    {
        private const int PictureHeight = 512;
        private const float Distance = 3.2f;
        private const float MiddleHeight = 0.95f;
        private const float ViewAngle = 38f;
        private const float SecondsToKeep = 0.2f;

        /// <summary>A layer that the game does not use, so walls and others nearby are not in the picture.</summary>
        private const int AloneLayer = 31;

        private static readonly Color s_background = new Color(0.07f, 0.06f, 0.05f, 1f);

        private readonly Dictionary<GameObject, int> _movedParts = new Dictionary<GameObject, int>();
        private Camera _camera;
        private Light _light;
        private SettlerBody _subject;
        private float _lastShown;

        /// <param name="shape">The width of the picture divided by its height.</param>
        public static Portrait Make(float shape)
        {
            GameObject holder = new GameObject("RyfylkiSettlerCamera");
            Camera camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = s_background;
            camera.fieldOfView = ViewAngle;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = Distance + 1.5f;
            camera.cullingMask = 1 << AloneLayer;
            camera.renderingPath = RenderingPath.Forward;
            camera.allowHDR = false;
            camera.depth = -50f;
            camera.targetTexture = new RenderTexture(Mathf.RoundToInt(PictureHeight * shape), PictureHeight, 24);
            Light light = new GameObject("RyfylkiSettlerLight").AddComponent<Light>();
            light.transform.SetParent(holder.transform, false);
            light.type = LightType.Directional;
            light.intensity = 0.9f;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << AloneLayer;
            light.enabled = false;
            Portrait portrait = holder.AddComponent<Portrait>();
            portrait._camera = camera;
            portrait._light = light;
            return portrait;
        }

        /// <summary>Must be called for every frame in which the picture is shown.</summary>
        public Texture Show(SettlerBody subject)
        {
            _subject = subject;
            _lastShown = Time.unscaledTime;
            gameObject.SetActive(true);
            return _camera.targetTexture;
        }

        private void LateUpdate()
        {
            if (_subject == null || Time.unscaledTime - _lastShown > SecondsToKeep)
            {
                gameObject.SetActive(false);
                return;
            }

            Vector3 middle = _subject.transform.position + Vector3.up * MiddleHeight;
            transform.position = middle + _subject.transform.forward * Distance;
            transform.LookAt(middle);
        }

        /// <summary>The light and the layer are only changed for this camera, and not in the world.</summary>
        private void OnPreCull()
        {
            _light.enabled = true;
            if (_subject != null)
            {
                MoveToAloneLayer();
            }
        }

        private void OnPostRender() => PutBack();

        private void OnDisable() => PutBack();

        private void OnDestroy()
        {
            PutBack();
            RenderTexture texture = _camera == null ? null : _camera.targetTexture;
            if (texture != null)
            {
                _camera.targetTexture = null;
                texture.Release();
                Destroy(texture);
            }
        }

        private void MoveToAloneLayer()
        {
            foreach (Renderer part in _subject.GetComponentsInChildren<Renderer>())
            {
                // Changing the layer of a working collider costs the physics time. Held items have colliders that are switched off.
                if (part.enabled && !HasWorkingCollider(part) && !_movedParts.ContainsKey(part.gameObject))
                {
                    _movedParts.Add(part.gameObject, part.gameObject.layer);
                    part.gameObject.layer = AloneLayer;
                }
            }
        }

        private static bool HasWorkingCollider(Renderer part) => part.TryGetComponent(out Collider collider) && collider.enabled;

        private void PutBack()
        {
            foreach (KeyValuePair<GameObject, int> part in _movedParts)
            {
                if (part.Key != null)
                {
                    part.Key.layer = part.Value;
                }
            }

            _movedParts.Clear();
            if (_light != null)
            {
                _light.enabled = false;
            }
        }
    }
}
