using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>A live picture of a player or an armour stand with everything it wears, taken by a small camera in front of it.</summary>
    internal sealed class Portrait : MonoBehaviour
    {
        private const int PictureWidth = 256;
        private const float Distance = 3.2f;
        private const float MiddleHeight = 0.95f;
        private const float ViewAngle = 38f;
        private const float SecondsToKeep = 0.2f;

        /// <summary>A layer that the game does not use, so walls, furniture and others nearby are not in the picture.</summary>
        private const int AloneLayer = 31;
        private static readonly Color s_background = new Color(0.07f, 0.06f, 0.05f, 1f);

        private readonly Dictionary<GameObject, int> _movedParts = new Dictionary<GameObject, int>();
        private Camera _camera;
        private Light _light;
        private RawImage _picture;
        private Transform _subject;
        private GameObject _look;
        private float _lastShown;

        public static Portrait Make()
        {
            GameObject holder = new GameObject("RyfylkiPortraitCamera");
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
            Light light = new GameObject("RyfylkiPortraitLight").AddComponent<Light>();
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
        /// <param name="area">Where the picture goes.</param>
        /// <param name="subject">Stands on the ground and looks towards the camera.</param>
        /// <param name="look">Holds everything that is drawn.</param>
        public void ShowIn(RectTransform area, Transform subject, GameObject look)
        {
            _subject = subject;
            _look = look;
            if (_picture == null)
            {
                MakePicture(area);
            }

            _lastShown = Time.unscaledTime;
            gameObject.SetActive(true);
        }

        private void MakePicture(RectTransform area)
        {
            int height = Mathf.RoundToInt(PictureWidth * area.rect.height / Mathf.Max(1f, area.rect.width));
            ReleaseTexture();
            _camera.targetTexture = new RenderTexture(PictureWidth, Mathf.Clamp(height, 64, 1024), 24);
            _picture = area.gameObject.AddComponent<RawImage>();
            _picture.texture = _camera.targetTexture;
            _picture.raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (_subject == null || _look == null || Time.unscaledTime - _lastShown > SecondsToKeep)
            {
                gameObject.SetActive(false);
                return;
            }

            Vector3 middle = _subject.position + (Vector3.up * MiddleHeight);
            transform.position = middle + (_subject.forward * Distance);
            transform.LookAt(middle);
        }

        /// <summary>The light and the layer are only changed for this camera, and not in the world.</summary>
        private void OnPreCull()
        {
            _light.enabled = true;
            if (_look != null)
            {
                MoveToAloneLayer();
            }
        }

        private void OnPostRender() => PutBack();

        private void OnDisable() => PutBack();

        private void OnDestroy()
        {
            PutBack();
            ReleaseTexture();
        }

        private void MoveToAloneLayer()
        {
            PutBack(false);
            foreach (Renderer part in _look.GetComponentsInChildren<Renderer>())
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

        private void PutBack(bool isLightOff = true)
        {
            foreach (KeyValuePair<GameObject, int> part in _movedParts)
            {
                if (part.Key != null)
                {
                    part.Key.layer = part.Value;
                }
            }

            _movedParts.Clear();
            if (isLightOff && _light != null)
            {
                _light.enabled = false;
            }
        }

        private void ReleaseTexture()
        {
            RenderTexture texture = _camera == null ? null : _camera.targetTexture;
            if (texture != null)
            {
                _camera.targetTexture = null;
                texture.Release();
                Destroy(texture);
            }
        }
    }
}
