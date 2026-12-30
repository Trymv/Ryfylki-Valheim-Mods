using System.Linq;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>A bell that hangs below a roof or beam, made from a hanging brazier and the model of a bell of the game.</summary>
    internal static class BellPiece
    {
        /// <summary>Never change this: the game deletes built pieces whose name it does not know.</summary>
        private const string Name = "ryfylki_warningbell";

        private const string SolidName = "collider (4)";
        private const string HangerName = "collider (5)";

        /// <summary>The model is 1.04 m wide and 1.18 m high. This one is about three times as large as a real one.</summary>
        private const float BellScale = 1.56f;
        private const float BellHeight = 1.18f * BellScale;
        private const float BellWidth = 1.5f;

        /// <summary>Where it hangs. Bells that were built before would come loose from their roof with another height.</summary>
        private const float Top = 1.05f;
        private const float RodLength = 0.4f;
        private const float BellBottom = Top - RodLength - BellHeight;
        private const float RodWidth = 0.12f;

        public static void Add()
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(Name, "piece_brazierceiling01");
            Object.DestroyImmediate(prefab.GetComponent<Fireplace>());
            foreach (Transform part in prefab.transform.Cast<Transform>().Where(part => part.name != SolidName && part.name != HangerName).ToList())
            {
                Object.DestroyImmediate(part.gameObject);
            }

            GameObject look = MakeLook(prefab.transform);
            SetBox(prefab.transform.Find(SolidName), BellBottom + BellHeight * 0.5f, new Vector3(BellWidth, BellHeight, BellWidth));
            SetBox(prefab.transform.Find(HangerName), Top - RodLength * 0.5f, new Vector3(RodWidth, RodLength, RodWidth));
            WearNTear wear = prefab.GetComponent<WearNTear>();
            wear.m_new = look;
            wear.m_worn = look;
            wear.m_broken = look;

            // These were parts that were removed, and breaking the bell would fail.
            wear.m_fragmentRoots = new GameObject[0];
            prefab.GetComponent<Piece>().m_comfort = 0;
            prefab.AddComponent<WarningBell>();
            PieceConfig config = new PieceConfig
            {
                Name = WarningBell.Title,
                Description = $"Hang it below a roof in the town. It rings when a raid is on the way, and when the raid begins. Also needed for a call to arms. Needs the upgrade Scout at the {CommanderTable.Title}.",
                PieceTable = "Hammer",
                Category = "Settlers",
                CraftingStation = "forge",
                Icon = RenderManager.Instance.Render(prefab, RenderManager.IsometricRotation),
                Requirements = new[] { new RequirementConfig("Iron", 20, 0, true) },
            };
            bool isAdded = PieceManager.Instance.AddPiece(new CustomPiece(prefab, true, config));
            SettlersPlugin.Log.LogInfo($"{WarningBell.Title}: {(isAdded ? "added" : "could not be added")}.");
        }

        private static GameObject MakeLook(Transform parent)
        {
            GameObject look = new GameObject("New");
            look.transform.SetParent(parent, false);
            Transform swing = new GameObject(WarningBell.SwingName).transform;
            swing.SetParent(look.transform, false);
            swing.localPosition = Vector3.up * Top;
            MeshRenderer model = PrefabManager.Instance.GetPrefab("Bell").GetComponentInChildren<MeshRenderer>(true);
            AddPart(swing, "bell", model.GetComponent<MeshFilter>().sharedMesh, model.sharedMaterials, new Vector3(0f, BellBottom - Top, 0f), Vector3.one * BellScale);

            // A cube of the game's own engine, as thin as an iron rod.
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            AddPart(swing, "rod", cube.GetComponent<MeshFilter>().sharedMesh, model.sharedMaterials, Vector3.down * RodLength * 0.5f, new Vector3(RodWidth, RodLength + RodWidth, RodWidth));
            Object.DestroyImmediate(cube);
            return look;
        }

        private static void AddPart(Transform parent, string name, Mesh mesh, Material[] materials, Vector3 place, Vector3 scale)
        {
            GameObject part = new GameObject(name) { layer = parent.root.gameObject.layer };
            part.transform.SetParent(parent, false);
            part.transform.localPosition = place;
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        private static void SetBox(Transform part, float height, Vector3 size)
        {
            part.localPosition = Vector3.up * height;
            BoxCollider box = part.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = size;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
    internal static class BellNeedsScoutPatch
    {
        private static bool Prefix(Player __instance, Piece piece, ref bool __result)
        {
            const float nearTown = 5f;
            if (piece.GetComponent<WarningBell>() == null)
            {
                return true;
            }

            CommanderTable table = Cities.At(__instance.transform.position, nearTown);
            bool isAllowed = table != null && table.Record.HasScout;
            if (!isAllowed)
            {
                __result = false;
                __instance.Message(MessageHud.MessageType.Center, table == null ? "The bell must hang in a town" : $"Needs the upgrade Scout at the {CommanderTable.Title}");
            }

            return isAllowed;
        }
    }
}
