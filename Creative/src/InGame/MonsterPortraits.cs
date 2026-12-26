using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiCreative.InGame
{
    /// <summary>Takes a picture of the model of each monster that has no trophy. One per frame, so the game does not stop.</summary>
    internal sealed class MonsterPortraits
    {
        private const int PictureSize = 128;

        // Not used by the game. The studio is also high above the world, where nothing else is.
        private const int StudioLayer = 31;
        private const float FieldOfView = 5f;
        private const float SpaceAround = 1.08f;
        private static readonly Vector3 s_studioPosition = new Vector3(0f, 6000f, 0f);
        private static readonly Quaternion s_viewDirection = Quaternion.Euler(12f, 215f, 0f);
        private static readonly Color s_backgroundColor = new Color(0.2f, 0.17f, 0.14f);

        private readonly Dictionary<string, Sprite> _pictures = new Dictionary<string, Sprite>();
        private readonly Queue<GameObject> _waiting = new Queue<GameObject>();

        /// <returns>Null until the picture is taken, or when it could not be taken.</returns>
        public Sprite Find(GameObject prefab)
        {
            if (!_pictures.TryGetValue(prefab.name, out Sprite picture))
            {
                _pictures[prefab.name] = null;
                _waiting.Enqueue(prefab);
            }

            return picture;
        }

        /// <summary>Not from OnGUI, where a camera would disturb the drawing of the menu.</summary>
        public void Update()
        {
            GameObject prefab = _waiting.Count > 0 ? _waiting.Dequeue() : null;
            if (prefab != null)
            {
                _pictures[prefab.name] = TakePicture(prefab);
            }
        }

        private static Sprite TakePicture(GameObject prefab)
        {
            // Nothing wakes up under an inactive object, so the copy never becomes a real monster.
            GameObject studio = new GameObject("RyfylkiCreativeStudio");
            studio.SetActive(false);
            studio.transform.position = s_studioPosition;
            try
            {
                GameObject model = Object.Instantiate(prefab, studio.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                KeepOnlyModel(model);
                studio.SetActive(true);
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>().Where(renderer => renderer.enabled).ToArray();
                return renderers.Length == 0 ? null : Photograph(studio, MeasureBounds(renderers));
            }
            catch (Exception exception)
            {
                CreativePlugin.Log.LogWarning($"Could not take a picture of {prefab.name}: {exception}");
                return null;
            }
            finally
            {
                Object.DestroyImmediate(studio);
            }
        }

        private static void KeepOnlyModel(GameObject model)
        {
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = StudioLayer;

                // Backwards, because a component usually comes after the ones it needs.
                foreach (Component component in part.GetComponents<Component>().Reverse().Where(component => component != null && !IsPartOfModel(component)))
                {
                    Object.DestroyImmediate(component);
                }
            }

            foreach (LODGroup group in model.GetComponentsInChildren<LODGroup>(true))
            {
                group.ForceLOD(0);
            }
        }

        private static bool IsPartOfModel(Component component)
        {
            return component is Transform || component is MeshFilter || component is MeshRenderer || component is SkinnedMeshRenderer
                || component is LODGroup || component is ParticleSystemRenderer;
        }

        private static Bounds MeasureBounds(Renderer[] renderers)
        {
            Bounds bounds = MeasureBounds(renderers[0]);
            foreach (Renderer renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(MeasureBounds(renderer));
            }

            return bounds;
        }

        /// <summary>Models that move have room for all their movements in their normal bounds, which would make them tiny in the picture.</summary>
        private static Bounds MeasureBounds(Renderer renderer)
        {
            if (!(renderer is SkinnedMeshRenderer skinned) || skinned.sharedMesh == null)
            {
                return renderer.bounds;
            }

            Mesh pose = new Mesh();
            skinned.BakeMesh(pose, true);
            Vector3[] vertices = pose.vertices;
            Object.DestroyImmediate(pose);
            return vertices.Length == 0 ? renderer.bounds : GeometryUtility.CalculateBounds(vertices, renderer.transform.localToWorldMatrix);
        }

        private static Sprite Photograph(GameObject studio, Bounds bounds)
        {
            Camera camera = AddCamera(studio, bounds);
            AddLight(studio);
            bool hadFog = RenderSettings.fog;
            Color normalLight = RenderSettings.ambientLight;
            RenderTexture normalTarget = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(PictureSize, PictureSize, 24, RenderTextureFormat.ARGB32);
            try
            {
                RenderSettings.fog = false;
                RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                return ReadPicture();
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = normalTarget;
                RenderTexture.ReleaseTemporary(target);
                RenderSettings.fog = hadFog;
                RenderSettings.ambientLight = normalLight;
            }
        }

        private static Camera AddCamera(GameObject studio, Bounds bounds)
        {
            GameObject holder = new GameObject("Camera");
            holder.transform.SetParent(studio.transform);
            Camera camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask = 1 << StudioLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = s_backgroundColor;
            camera.fieldOfView = FieldOfView;
            camera.aspect = 1f;
            float distance = HalfSizeInPicture(bounds) * SpaceAround / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float depth = bounds.extents.magnitude;
            holder.transform.rotation = s_viewDirection;
            holder.transform.position = bounds.center - (holder.transform.forward * (distance + depth));
            camera.nearClipPlane = Mathf.Max(0.01f, distance * 0.5f);
            camera.farClipPlane = distance + (depth * 3f) + 1f;
            return camera;
        }

        private static float HalfSizeInPicture(Bounds bounds)
        {
            Vector3 right = s_viewDirection * Vector3.right;
            Vector3 up = s_viewDirection * Vector3.up;
            return Mathf.Max(0.05f, HalfSizeAlong(bounds, right), HalfSizeAlong(bounds, up));
        }

        private static float HalfSizeAlong(Bounds bounds, Vector3 direction)
        {
            Vector3 extents = bounds.extents;
            return (Mathf.Abs(direction.x) * extents.x) + (Mathf.Abs(direction.y) * extents.y) + (Mathf.Abs(direction.z) * extents.z);
        }

        private static void AddLight(GameObject studio)
        {
            GameObject holder = new GameObject("Light");
            holder.transform.SetParent(studio.transform);
            holder.transform.rotation = Quaternion.Euler(35f, 190f, 0f);
            Light light = holder.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.cullingMask = 1 << StudioLayer;
        }

        private static Sprite ReadPicture()
        {
            Rect area = new Rect(0f, 0f, PictureSize, PictureSize);

            // Without transparency, as some of the game's materials would leave holes in the picture.
            Texture2D texture = new Texture2D(PictureSize, PictureSize, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            texture.ReadPixels(area, 0, 0);
            texture.Apply(false, true);
            Sprite picture = Sprite.Create(texture, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            picture.hideFlags = HideFlags.HideAndDontSave;
            return picture;
        }
    }
}
