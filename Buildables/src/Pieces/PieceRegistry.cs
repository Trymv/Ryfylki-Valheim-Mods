using System;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>
    /// Makes the new pieces from pieces of the game and puts them in the menu of the hammer. Never change the prefab names:
    /// the game deletes built pieces whose name it does not know.
    /// </summary>
    internal static class PieceRegistry
    {
        private const string ScaffoldPrefab = "ryfylki_scaffolding";

        /// <summary>Not called ladder, because Quality of Life+ treats pieces with that word in their name as stairs.</summary>
        private const string LadderPrefab = "ryfylki_rungs";

        private const string PlatformPrefab = "ryfylki_platform";
        private const string TallDoorPrefab = "ryfylki_door_wood_tall";
        private const string Hammer = "Hammer";
        private const string AnimatedDoorPart = "door";
        private const float IconHeight = 2f;
        private const Piece.UsageTagFlags NormalUsage = Piece.UsageTagFlags.Stairs | Piece.UsageTagFlags.Building;

        /// <summary>It is 3 m high, and the door of the game 2 m.</summary>
        private const float TallDoorShare = 1.5f;

        private const float ThinStoneShare = 0.5f;
        private const float StepStoneShare = 0.75f;

        public static PartSources Sources { get; private set; }

        public static void AddAll()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= AddAll;
            try
            {
                Sources = new PartSources(FindPrefab);
                AddAdjustable(ScaffoldPrefab, AdjustableKind.Scaffold, "Scaffolding", "A light tower with a floor and a ladder. Shift + scroll changes the height, and Alt shows more choices.");
                AddAdjustable(LadderPrefab, AdjustableKind.Ladder, "Ladder", "For climbing straight up. Shift + scroll changes the height.");
                AddPlatform();
                AddTrapdoor("ryfylki_trapdoor_wood", "wood_door", TrapdoorMaterial.Wood, "Trapdoor");
                AddTrapdoor("ryfylki_trapdoor_ashwood", "ashwood_door", TrapdoorMaterial.Ashwood, "Ashwood trapdoor");
                AddTrapdoor("ryfylki_trapdoor_iron", "iron_grate", TrapdoorMaterial.Iron, "Iron trapdoor");
                AddTallDoor();
                AddStoneBlock("ryfylki_stone_thin_1x1", "stone_wall_1x1", StoneShape.Thin, "Stone block 1x0.5", "A stone block of 1x1, half as thick.");
                AddStoneBlock("ryfylki_stone_thin_2x1", "stone_wall_2x1", StoneShape.Thin, "Stone block 2x0.5", "A stone block of 2x1, half as thick.");
                AddStoneBlock("ryfylki_stone_step_1x1", "stone_wall_1x1", StoneShape.Step, "L stone block 1x1", "A stone block of 1x1 with a foot of two low steps. You can walk onto the foot, but not onto the top.");
                AddStoneBlock("ryfylki_stone_step_2x1", "stone_wall_2x1", StoneShape.Step, "L stone block 2x1", "A stone block of 2x1 with a foot of two low steps. You can walk onto the foot, but not onto the top.");
            }
            catch (Exception exception)
            {
                BuildablesPlugin.Log.LogError($"The pieces do not fit this version of the game: {exception}");
            }
        }

        /// <summary>The menu shows the cost of the prefab, so it must follow the chosen height.</summary>
        public static void UpdateCost(AdjustableKind kind)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(kind == AdjustableKind.Scaffold ? ScaffoldPrefab : LadderPrefab);
            if (prefab != null)
            {
                prefab.GetComponent<Piece>().m_resources[0].m_amount = PieceHeights.CostOf(kind, PieceHeights.Chosen(kind));
            }
        }

        private static GameObject FindPrefab(string name) => PrefabManager.Instance.GetPrefab(name) ?? throw new MissingReferenceException($"The game has no {name}");

        private static void AddAdjustable(string name, AdjustableKind kind, string title, string description)
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, "wood_pole2");
            RemoveParts(prefab, null);
            prefab.AddComponent<AdjustablePiece>().Kind = kind;
            if (kind == AdjustableKind.Scaffold)
            {
                AirSupport support = prefab.AddComponent<AirSupport>();
                support.LengthOfPiece = ScaffoldModel.HalfLength * 2f;
                support.IsScaffold = true;
            }

            Piece piece = prefab.GetComponent<Piece>();
            piece.m_resources = piece.m_resources.Take(1).ToArray();
            piece.m_resources[0].m_recover = true;
            GameObject example = new GameObject(name);
            AdjustablePiece.AddLook(example.transform, kind, IconHeight, false);
            Register(prefab, title, description, example);
            UpdateCost(kind);
        }

        private static void AddPlatform()
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(PlatformPrefab, "wood_floor");
            RemoveParts(prefab, null);
            Object.DestroyImmediate(prefab.GetComponent<Collider>());
            Transform normal = PieceParts.AddChild(prefab.transform, "New");
            Transform worn = PieceParts.AddChild(prefab.transform, "Worn");
            PlatformModel.AddLook(normal, Sources, false);
            PlatformModel.AddLook(worn, Sources, true);
            PieceParts.UseLooks(prefab.GetComponent<WearNTear>(), normal, worn);
            PlatformModel.AddCollider(prefab.transform);
            PlatformModel.AddSnapPoints(prefab.transform);
            prefab.AddComponent<HangingPlatform>();
            prefab.AddComponent<AirSupport>().LengthOfPiece = PlatformModel.HalfSize * 2f;
            Piece piece = prefab.GetComponent<Piece>();
            piece.m_resources = piece.m_resources.Take(1).ToArray();
            piece.m_resources[0].m_amount = HangingPlatform.Cost;
            GameObject example = new GameObject(PlatformPrefab);
            PlatformModel.AddLook(example.transform, Sources, false);
            Register(prefab, "Hanging platform", "A floor on its own frame. It reaches far out in the air with nothing below it.", example);
        }

        private static void AddTrapdoor(string name, string doorName, TrapdoorMaterial material, string title)
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, doorName);
            RemoveParts(prefab, AnimatedDoorPart);
            Transform normal = PieceParts.AddChild(prefab.transform, "New");
            Transform worn = PieceParts.AddChild(prefab.transform, "Worn");
            TrapdoorModel.AddFrameLook(normal, Sources, material, false);
            TrapdoorModel.AddFrameLook(worn, Sources, material, true);
            PieceParts.UseLooks(prefab.GetComponent<WearNTear>(), normal, worn);
            TrapdoorModel.AddFrameColliders(prefab.transform);
            TrapdoorModel.AddSnapPoints(prefab.transform);
            prefab.AddComponent<TrapdoorLid>().Lid = AddLid(prefab.transform, material);
            prefab.GetComponent<Door>().m_name = title;

            // Nothing that the game animates is visible, and it would stop the animation that tells when a door can be used.
            prefab.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            MultiplyCost(prefab.GetComponent<Piece>(), 0.5f);

            GameObject example = new GameObject(name);
            TrapdoorModel.AddFrameLook(example.transform, Sources, material, false);
            Transform lid = PieceParts.AddChild(example.transform, "Lid", TrapdoorModel.Hinge);
            TrapdoorModel.AddLidLook(lid, Sources, material);
            lid.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Register(prefab, title, "A door in the floor, for ladders. It opens upwards, also while you are on the ladder.", example);
        }

        private static void AddTallDoor()
        {
            const string Title = "Tall wooden door";
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(TallDoorPrefab, "wood_door");
            TallDoorModel.Raise(prefab);
            prefab.GetComponent<Door>().m_name = Title;
            Piece piece = prefab.GetComponent<Piece>();
            MultiplyCost(piece, TallDoorShare);

            // Still tagged as a door, so that other mods place it like one.
            Register(prefab, Title, "A door of 2.5 m with a beam on top, 3 m in all.", TallDoorModel.CreateExample(prefab), piece.m_usage);
        }

        private static void AddStoneBlock(string name, string blockName, StoneShape shape, string title, string description)
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, blockName);
            StoneBlockModel.Shape(prefab, shape);
            Piece piece = prefab.GetComponent<Piece>();
            MultiplyCost(piece, shape == StoneShape.Thin ? ThinStoneShare : StepStoneShare);
            Register(prefab, title, description, StoneBlockModel.CreateExample(prefab), piece.m_usage);
        }

        private static void MultiplyCost(Piece piece, float share)
        {
            foreach (Piece.Requirement requirement in piece.m_resources)
            {
                requirement.m_amount = Mathf.CeilToInt(requirement.m_amount * share);
            }
        }

        /// <summary>The body keeps the lid from holding up other pieces, as with the doors of the game.</summary>
        private static Transform AddLid(Transform piece, TrapdoorMaterial material)
        {
            Transform lid = PieceParts.AddChild(piece, "Lid", TrapdoorModel.Hinge);
            Rigidbody body = lid.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            TrapdoorModel.AddLidLook(lid, Sources, material);
            TrapdoorModel.AddLidCollider(lid);
            return lid;
        }

        /// <param name="animatedPart">Kept as an empty part, because the animation of a door looks for it.</param>
        private static void RemoveParts(GameObject prefab, string animatedPart)
        {
            foreach (Transform child in prefab.transform.Cast<Transform>().ToList())
            {
                if (child.name == animatedPart)
                {
                    Empty(child);
                }
                else
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            // The new parts and colliders take the layer of the piece.
            prefab.layer = LayerMask.NameToLayer("piece");
            Object.DestroyImmediate(prefab.GetComponent<LODGroup>());
            WearNTear wear = prefab.GetComponent<WearNTear>();
            wear.m_fragmentRoots = new GameObject[0];
            wear.m_comOffset = Vector3.zero;

            // A falling tower would otherwise fill the world with thousands of loose parts.
            wear.m_autoCreateFragments = false;
        }

        private static void Empty(Transform part)
        {
            part.Cast<Transform>().ToList().ForEach(child => Object.DestroyImmediate(child.gameObject));
            part.GetComponents<Component>().Where(component => !(component is Transform)).ToList().ForEach(Object.DestroyImmediate);
        }

        private static void Register(GameObject prefab, string title, string description, GameObject example, Piece.UsageTagFlags usage = NormalUsage)
        {
            Piece piece = prefab.GetComponent<Piece>();
            piece.m_name = title;
            piece.m_description = description;
            piece.m_usage = usage;
            Sprite icon = RenderManager.Instance.Render(example, RenderManager.IsometricRotation);
            piece.m_icon = icon != null ? icon : piece.m_icon;
            Object.DestroyImmediate(example);
            bool isAdded = PieceManager.Instance.AddPiece(new CustomPiece(prefab, Hammer, false));
            BuildablesPlugin.Log.LogInfo($"{title}: {(isAdded ? "added" : "could not be added")}.");
        }
    }
}
