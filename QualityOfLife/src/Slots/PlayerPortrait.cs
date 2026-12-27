using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>A live picture of the player with everything they wear, taken by a small camera in front of them.</summary>
    internal sealed class PlayerPortrait : MonoBehaviour
    {
        private const int PictureWidth = 256;
        private const float Distance = 3.2f;
        private const float MiddleHeight = 0.95f;
        private const float ViewAngle = 38f;
        private const float SecondsToKeep = 0.2f;
        private static readonly Color s_background = new Color(0.07f, 0.06f, 0.05f, 1f);

        private static PlayerPortrait s_portrait;

        private Camera _camera;
        private Light _light;
        private RawImage _picture;
        private float _lastShown;

        /// <summary>Called for every frame in which the inventory is drawn.</summary>
        public static void ShowIn(RectTransform area)
        {
            bool isWanted = QualityOfLifePlugin.Options.PlayerPicture.Value;
            area.gameObject.SetActive(isWanted);
            if (!isWanted)
            {
                return;
            }

            if (s_portrait == null)
            {
                s_portrait = Make();
            }

            if (s_portrait._picture == null)
            {
                s_portrait.MakePicture(area);
            }

            s_portrait._lastShown = Time.unscaledTime;
            s_portrait.gameObject.SetActive(true);
        }

        private static PlayerPortrait Make()
        {
            GameObject holder = new GameObject("RyfylkiPortraitCamera");
            Camera camera = holder.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = s_background;
            camera.fieldOfView = ViewAngle;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = Distance + 1.5f;
            camera.renderingPath = RenderingPath.Forward;
            camera.allowHDR = false;
            camera.depth = -50f;
            Light light = new GameObject("RyfylkiPortraitLight").AddComponent<Light>();
            light.transform.SetParent(holder.transform, false);
            light.type = LightType.Directional;
            light.intensity = 0.9f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            PlayerPortrait portrait = holder.AddComponent<PlayerPortrait>();
            portrait._camera = camera;
            portrait._light = light;
            return portrait;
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
            Player player = Player.m_localPlayer;
            if (player == null || Time.unscaledTime - _lastShown > SecondsToKeep)
            {
                gameObject.SetActive(false);
                return;
            }

            Vector3 middle = player.transform.position + (Vector3.up * MiddleHeight);
            transform.position = middle + (player.transform.forward * Distance);
            transform.LookAt(middle);
            int layers = LayersOf(player);
            _camera.cullingMask = layers;
            _light.cullingMask = layers;
        }

        private static int LayersOf(Player player)
        {
            int layers = 0;
            foreach (Renderer part in player.GetVisual().GetComponentsInChildren<Renderer>())
            {
                layers |= 1 << part.gameObject.layer;
            }

            return layers;
        }

        /// <summary>The light is only on for this camera, and not in the world.</summary>
        private void OnPreCull() => _light.enabled = true;

        private void OnPostRender() => _light.enabled = false;

        private void OnDisable() => _light.enabled = false;

        private void OnDestroy() => ReleaseTexture();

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
