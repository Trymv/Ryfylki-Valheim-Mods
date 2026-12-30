using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>Makes the underground veins from the copper deposit of the game, a bit smaller and in other colours.</summary>
    internal static class VeinPrefabs
    {
        /// <summary>Saved in worlds: never change these names, or the game deletes the veins.</summary>
        public const string Copper = "ryfylki_vein_copper";
        public const string Tin = "ryfylki_vein_tin";
        public const string Iron = "ryfylki_vein_iron";
        public const string Flametal = "ryfylki_vein_flametal";
        public const string Gold = "ryfylki_vein_gold";

        /// <summary>Marks a place that got a vein, so it does not get a new one when the first is used up.</summary>
        public const string Marker = "ryfylki_vein_marker";

        /// <summary>Of the half width of a vein, in metres.</summary>
        public const float Radius = 8f;

        private const string Source = "rock4_copper_frac";
        private const float Size = 0.6f;

        /// <summary>As the silver of the game.</summary>
        private const float WishboneRange = 50f;

        /// <summary>How far the rock reaches above its middle, in metres.</summary>
        public static float Top { get; private set; } = 2.5f;

        /// <summary>Whether veins can be made in the world.</summary>
        public static bool AreReady { get; private set; }

        /// <summary>The game loads its rocks later than its building pieces, so this can need a second attempt in the world.</summary>
        public static void Add()
        {
            if (AreReady || PrefabManager.Instance.GetPrefab(Source) == null)
            {
                return;
            }

            AddMarker();
            AddVein(Copper, "Copper vein", 0, new Color(1f, 1f, 1f), ("CopperOre", 0.5f));
            AddVein(Tin, "Tin vein", 0, new Color(0.75f, 0.85f, 0.95f), ("TinOre", 0.5f));
            AddVein(Iron, "Iron vein", 1, new Color(0.85f, 0.55f, 0.45f), ("IronOre", 0.35f));
            AddVein(Flametal, "Flametal vein", 3, new Color(1f, 0.45f, 0.3f), ("FlametalOreNew", 0.25f));
            AddVein(Gold, "Gold vein", 3, new Color(1f, 0.8f, 0.3f), ("GoldOre", 0.25f));
            AreReady = true;
            SettlersPlugin.Log.LogInfo($"Underground veins: added, {Top:0.0} m high above their middle.");
        }

        private static void AddMarker()
        {
            GameObject marker = PrefabManager.Instance.CreateEmptyPrefab(Marker);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            Object.DestroyImmediate(marker.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(marker.GetComponent<MeshFilter>());
            AddToGame(marker);
        }

        private static void AddToGame(GameObject prefab)
        {
            PrefabManager.Instance.AddPrefab(prefab);
            if (ZNetScene.instance != null)
            {
                PrefabManager.Instance.RegisterToZNetScene(prefab);
            }
        }

        /// <param name="tier">The tool tier of the pickaxe: 0 antler, 1 bronze, 2 iron, 3 black metal.</param>
        /// <param name="ore">The item, and how often it comes compared with stone.</param>
        private static void AddVein(string name, string title, int tier, Color color, (string Item, float Weight) ore)
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, Source);
            prefab.transform.localScale = Vector3.one * Size;
            MineRock5 rock = prefab.GetComponent<MineRock5>();
            rock.m_name = title;
            rock.m_minToolTier = tier;

            // The game breaks all parts that do not touch the surface of the ground, and here none do.
            rock.m_supportCheck = false;
            rock.m_dropItems = new DropTable
            {
                m_dropMin = 1,
                m_dropMax = 3,
                m_dropChance = 1f,
                m_drops = new List<DropTable.DropData> { MakeDrop("Stone", 1f), MakeDrop(ore.Item, ore.Weight) },
            };
            prefab.AddComponent<Beacon>().m_range = WishboneRange;
            Paint(prefab, color);
            Top = FindTop(prefab);
            AddToGame(prefab);
        }

        private static DropTable.DropData MakeDrop(string item, float weight)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(item);
            if (prefab == null)
            {
                throw new MissingReferenceException($"The game has no {item}");
            }

            return new DropTable.DropData { m_item = prefab, m_stackMin = 1, m_stackMax = 1, m_weight = weight };
        }

        /// <summary>All parts must keep sharing the same material, because the game joins them to one model.</summary>
        private static void Paint(GameObject prefab, Color color)
        {
            Dictionary<Material, Material> painted = new Dictionary<Material, Material>();
            foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material => PaintedCopy(painted, material, color)).ToArray();
            }
        }

        private static Material PaintedCopy(Dictionary<Material, Material> painted, Material material, Color color)
        {
            if (material == null)
            {
                return null;
            }

            if (!painted.TryGetValue(material, out Material copy))
            {
                copy = new Material(material);
                if (copy.HasProperty("_Color"))
                {
                    copy.color = material.color * color;
                }

                painted[material] = copy;
            }

            return copy;
        }

        private static float FindTop(GameObject prefab)
        {
            Transform root = prefab.transform;
            float highest = prefab.GetComponentsInChildren<MeshFilter>(true)
                .Where(part => part.sharedMesh != null)
                .SelectMany(part => CornersOf(part.sharedMesh.bounds).Select(corner => root.InverseTransformPoint(part.transform.TransformPoint(corner)).y))
                .DefaultIfEmpty(0f)
                .Max();
            return highest * Size;
        }

        private static IEnumerable<Vector3> CornersOf(Bounds bounds)
        {
            return Enumerable.Range(0, 8).Select(index => new Vector3(
                (index & 1) == 0 ? bounds.min.x : bounds.max.x,
                (index & 2) == 0 ? bounds.min.y : bounds.max.y,
                (index & 4) == 0 ? bounds.min.z : bounds.max.z));
        }
    }
}
