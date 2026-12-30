using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiSettlers.Mining
{
    /// <summary>Puts the mine in the menu of the hammer: a low opening of logs with a plank roof, made from parts of the game.</summary>
    internal static class MinePiece
    {
        /// <summary>Never change this: the game deletes built pieces whose name it does not know.</summary>
        public const string Name = "ryfylki_mine";
        public const string Title = "Mine";

        private const float LogLength = 4f;
        private const float PostLength = 2f;
        private const float RoofSlope = 32f;

        public static int Hash { get; } = Name.GetStableHashCode();

        public static void Add()
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(Name, "stone_pile");
            for (int i = prefab.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(prefab.transform.GetChild(i).gameObject);
            }

            GameObject look = MakeEmpty("New", prefab.transform);
            BuildLook(look.transform);
            AddColliders(prefab.transform);
            SetUpWear(prefab.GetComponent<WearNTear>(), look);
            Piece piece = prefab.GetComponent<Piece>();
            piece.m_groundOnly = true;
            piece.m_groundPiece = false;
            prefab.AddComponent<MineBuilding>();
            PieceConfig config = new PieceConfig
            {
                Name = Title,
                Description = "Miners work here. On plain ground it gives stone. At a vein that was dug free it gives the metal of the vein, and uses the vein up. Beside a giant brain in the Mistlands it gives soft tissue. A mine that was used gives nothing back.",
                PieceTable = "Hammer",
                Category = "Settlers",
                CraftingStation = "piece_workbench",
                Icon = RenderManager.Instance.Render(prefab, RenderManager.IsometricRotation),
                Requirements = new[] { new RequirementConfig("RoundLog", 25, 0, true), new RequirementConfig("Wood", 25, 0, true), new RequirementConfig("Stone", 10, 0, true) },
            };
            bool isAdded = PieceManager.Instance.AddPiece(new CustomPiece(prefab, true, config));
            SettlersPlugin.Log.LogInfo($"{Title}: {(isAdded ? "added" : "could not be added")}.");
        }

        private static void SetUpWear(WearNTear wear, GameObject look)
        {
            wear.m_new = look;
            wear.m_worn = look;
            wear.m_broken = look;
            wear.m_materialType = WearNTear.MaterialType.HardWood;

            // These were the stones that were removed. With them, breaking the mine fails after its materials were given back.
            wear.m_fragmentRoots = new GameObject[0];

            // Despite the names, these mean that rain and missing support damage the piece.
            wear.m_noRoofWear = false;
            wear.m_noSupportWear = false;
        }

        private static void BuildLook(Transform parent)
        {
            GameObject post = PartOf("wood_pole_log", "New");
            GameObject log = PartOf("wood_wall_log_4x0.5", "New");
            GameObject floor = PartOf("wood_floor", "New");
            GameObject stones = PartOf("stone_pile", "New");
            foreach (float side in new[] { -1f, 1f })
            {
                Place(post, parent, new Vector3(side * 1.15f, 0.95f, 0.95f), Quaternion.identity, new Vector3(1f, 2.5f / PostLength, 1f));
                PlaceSideWall(log, parent, side * 1.15f);
            }

            Place(log, parent, new Vector3(0f, 2.15f, 0.95f), Quaternion.identity, new Vector3(3f / LogLength, 1f, 1f));
            Place(log, parent, new Vector3(0f, 0.25f, -1.3f), Quaternion.identity, new Vector3(2.4f / LogLength, 1f, 1f));
            Place(floor, parent, new Vector3(0f, 1.55f, -0.25f), Quaternion.Euler(-RoofSlope, 0f, 0f), new Vector3(1.4f, 1f, 1.45f));
            PlaceDark(floor, parent);
            Place(stones, parent, new Vector3(1.9f, -0.05f, 0.5f), Quaternion.Euler(0f, 40f, 0f), Vector3.one * 0.6f);
            Place(stones, parent, new Vector3(-1.85f, -0.05f, -0.4f), Quaternion.Euler(0f, 200f, 0f), Vector3.one * 0.5f);
        }

        /// <summary>Logs on top of each other, shorter towards the roof.</summary>
        private static void PlaceSideWall(GameObject log, Transform parent, float x)
        {
            (float Height, float Back)[] rows = { (0.25f, -1.25f), (0.75f, -1.1f), (1.2f, -0.45f), (1.6f, 0.2f) };
            const float front = 0.85f;
            foreach ((float Height, float Back) row in rows)
            {
                Place(log, parent, new Vector3(x, row.Height, (front + row.Back) * 0.5f), Quaternion.Euler(0f, 90f, 0f), new Vector3((front - row.Back) / LogLength, 1f, 1f));
            }
        }

        /// <summary>Black boxes under the roof, so the opening looks deep.</summary>
        private static void PlaceDark(GameObject source, Transform parent)
        {
            Material black = new Material(source.GetComponentInChildren<MeshRenderer>(true).sharedMaterial) { color = Color.black };
            (float Height, float Back)[] boxes = { (0.75f, -1.15f), (1.15f, -0.55f), (1.55f, 0.05f) };
            const float front = 0.4f;
            foreach ((float Height, float Back) box in boxes)
            {
                GameObject dark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(dark.GetComponent<Collider>());
                dark.name = "dark";
                dark.layer = parent.gameObject.layer;
                dark.transform.SetParent(parent, false);
                dark.transform.localPosition = new Vector3(0f, box.Height * 0.5f, (front + box.Back) * 0.5f);
                dark.transform.localScale = new Vector3(2.2f, box.Height, front - box.Back);
                dark.GetComponent<MeshRenderer>().sharedMaterial = black;
            }
        }

        private static void AddColliders(Transform parent)
        {
            AddBox(parent, new Vector3(0f, 0.55f, -0.4f), Quaternion.identity, new Vector3(2.6f, 1.1f, 1.6f));
            AddBox(parent, new Vector3(-1.15f, 1.1f, 0.6f), Quaternion.identity, new Vector3(0.5f, 2.2f, 0.9f));
            AddBox(parent, new Vector3(1.15f, 1.1f, 0.6f), Quaternion.identity, new Vector3(0.5f, 2.2f, 0.9f));
            AddBox(parent, new Vector3(0f, 1.6f, -0.25f), Quaternion.Euler(-RoofSlope, 0f, 0f), new Vector3(2.8f, 0.25f, 2.9f));
        }

        private static void AddBox(Transform parent, Vector3 center, Quaternion turn, Vector3 size)
        {
            GameObject part = MakeEmpty("collider", parent);
            part.transform.localPosition = center;
            part.transform.localRotation = turn;
            part.AddComponent<BoxCollider>().size = size;
        }

        private static GameObject MakeEmpty(string name, Transform parent)
        {
            GameObject made = new GameObject(name) { layer = parent.gameObject.layer };
            made.transform.SetParent(parent, false);
            return made;
        }

        private static GameObject PartOf(string prefabName, string path)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(prefabName);
            Transform part = prefab == null ? null : prefab.transform.Find(path);
            return part != null ? part.gameObject : throw new MissingReferenceException($"{prefabName} has no part {path}");
        }

        private static void Place(GameObject source, Transform parent, Vector3 center, Quaternion turn, Vector3 scale)
        {
            GameObject part = Object.Instantiate(source, parent, false);
            part.SetActive(true);
            part.transform.localPosition = center;
            part.transform.localRotation = turn;
            part.transform.localScale = scale;

            // The groups choose between detailed and simple models by the size of the whole piece they came from.
            foreach (LODGroup group in part.GetComponentsInChildren<LODGroup>(true))
            {
                Object.DestroyImmediate(group);
            }

            foreach (Transform simple in FindSimpleModels(part.transform))
            {
                Object.DestroyImmediate(simple.gameObject);
            }
        }

        private static Transform[] FindSimpleModels(Transform part)
        {
            return System.Array.FindAll(part.GetComponentsInChildren<Transform>(true), child => child != part && (child.name.StartsWith("low") || child.name == "large_lod"));
        }
    }
}
