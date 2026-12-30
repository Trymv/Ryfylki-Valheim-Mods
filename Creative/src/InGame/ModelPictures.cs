using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiCreative.InGame
{
    /// <summary>Takes a picture of the model of monsters without a trophy, and of items that share their icon with others. One per frame, so the game does not stop.</summary>
    internal sealed class ModelPictures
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
            // Nothing wakes up under an inactive object, so the copy never becomes a real monster or item.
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
                bool isItem = prefab.GetComponent<ItemDrop>() != null;
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>()
                    .Where(renderer => renderer.enabled && !(isItem && renderer is ParticleSystemRenderer)).ToArray();
                if (renderers.Length == 0)
                {
                    return null;
                }

                bool isLongItem = isItem && TryTurnLikeIcon(model.transform, MeasureBounds(renderers));
                return Photograph(studio, MeasureBounds(renderers), isLongItem ? Quaternion.identity : s_viewDirection);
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

        /// <summary>Weapons lie in any direction. In the picture they stand diagonally with the flat side to the camera, like the icons of the game.</summary>
        private static bool TryTurnLikeIcon(Transform model, Bounds bounds)
        {
            const float LongItem = 2f;
            Vector3 size = bounds.size;
            (Vector3 Direction, float Length)[] sides = new[] { (Vector3.right, size.x), (Vector3.up, size.y), (Vector3.forward, size.z) }
                .OrderBy(side => side.Item2).ToArray();
            if (sides[2].Length < sides[0].Length * LongItem)
            {
                return false;
            }

            Quaternion flatSideAndTip = Quaternion.LookRotation(sides[0].Direction, sides[2].Direction);
            model.rotation = Quaternion.LookRotation(Vector3.forward, new Vector3(1f, 1f, 0f)) * Quaternion.Inverse(flatSideAndTip);
            return true;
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

        private static Sprite Photograph(GameObject studio, Bounds bounds, Quaternion viewDirection)
        {
            Camera camera = AddCamera(studio, bounds, viewDirection);
            AddLight(studio, viewDirection);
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

        private static Camera AddCamera(GameObject studio, Bounds bounds, Quaternion viewDirection)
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
            float distance = HalfSizeInPicture(bounds, viewDirection) * SpaceAround / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float depth = bounds.extents.magnitude;
            holder.transform.rotation = viewDirection;
            holder.transform.position = bounds.center - (holder.transform.forward * (distance + depth));
            camera.nearClipPlane = Mathf.Max(0.01f, distance * 0.5f);
            camera.farClipPlane = distance + (depth * 3f) + 1f;
            return camera;
        }

        private static float HalfSizeInPicture(Bounds bounds, Quaternion viewDirection)
        {
            Vector3 right = viewDirection * Vector3.right;
            Vector3 up = viewDirection * Vector3.up;
            return Mathf.Max(0.05f, HalfSizeAlong(bounds, right), HalfSizeAlong(bounds, up));
        }

        private static float HalfSizeAlong(Bounds bounds, Vector3 direction)
        {
            Vector3 extents = bounds.extents;
            return (Mathf.Abs(direction.x) * extents.x) + (Mathf.Abs(direction.y) * extents.y) + (Mathf.Abs(direction.z) * extents.z);
        }

        private static void AddLight(GameObject studio, Quaternion viewDirection)
        {
            GameObject holder = new GameObject("Light");
            holder.transform.SetParent(studio.transform);
            holder.transform.rotation = Quaternion.Euler(35f, viewDirection.eulerAngles.y - 25f, 0f);
            Light light = holder.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.cullingMask = 1 << StudioLayer;
        }

        /// <summary>Some materials of the game show nothing outside the world.</summary>
        private static bool IsEmpty(Texture2D texture)
        {
            const int VisibleDifference = 6;
            Color32[] pixels = texture.GetPixels32();
            Color32 background = pixels[0];
            return pixels.All(pixel => Mathf.Abs(pixel.r - background.r) + Mathf.Abs(pixel.g - background.g) + Mathf.Abs(pixel.b - background.b) < VisibleDifference);
        }

        private static Sprite ReadPicture()
        {
            Rect area = new Rect(0f, 0f, PictureSize, PictureSize);

            // Without transparency, as some of the game's materials would leave holes in the picture.
            Texture2D texture = new Texture2D(PictureSize, PictureSize, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            texture.ReadPixels(area, 0, 0);
            if (IsEmpty(texture))
            {
                Object.DestroyImmediate(texture);
                return null;
            }

            texture.Apply(false, true);
            Sprite picture = Sprite.Create(texture, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            picture.hideFlags = HideFlags.HideAndDontSave;
            return picture;
        }
    }
}
