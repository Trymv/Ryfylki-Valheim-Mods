using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>Plants a whole field with one click. <see cref="PlantMenu"/> chooses between one plant and an area.</summary>
    internal static class PlantGrid
    {
        private const float SameSpot = 0.1f;
        private static readonly List<GameObject> s_copies = new List<GameObject>();
        private static List<Vector3> s_cells = new List<Vector3>();
        private static GameObject s_copiedPiece;
        private static string s_directedPlant;

        public static bool IsAreaChosen { get; set; }

        public static bool IsHoldingPlant => Player.m_localPlayer != null && QualityOfLifePlugin.Options.PlantGrid.Value && HeldPlant(Player.m_localPlayer) != null;

        public static void Update()
        {
            if (!IsActive)
            {
                RemoveCopies();
                s_directedPlant = null;
            }
        }

        private static bool IsActive => IsAreaChosen && IsHoldingPlant;

        /// <summary>Vines climb on walls, so they cannot stand in rows.</summary>
        private static Plant HeldPlant(Player player)
        {
            GameObject held = player.InPlaceMode() ? GameAccess.HeldPiece(player) : null;
            Plant plant = held == null ? null : held.GetComponent<Plant>();
            return plant != null && plant.m_attachDistance <= 0f ? plant : null;
        }

        /// <summary>True while the field already has a direction, which only the player may change.</summary>
        private static bool HasDirection(Player player) => player == Player.m_localPlayer && IsActive && HeldPlant(player).name == s_directedPlant;

        private static void ShowCopies(GameObject held)
        {
            if (s_copiedPiece != held)
            {
                RemoveCopies();
                s_copiedPiece = held;
            }

            while (s_copies.Count < s_cells.Count)
            {
                s_copies.Add(MakeCopy(held));
            }

            for (int i = 0; i < s_copies.Count; i++)
            {
                bool isShown = i < s_cells.Count && HorizontalDistance(s_cells[i], held.transform.position) > SameSpot;
                s_copies[i].SetActive(isShown);
                if (isShown)
                {
                    s_copies[i].transform.SetPositionAndRotation(s_cells[i], held.transform.rotation);
                }
            }
        }

        /// <summary>Only the visible models. A copy of the whole plant would run the plant's own code without a place in the world.</summary>
        private static GameObject MakeCopy(GameObject held)
        {
            GameObject copy = new GameObject("RyfylkiPlantPreview");
            foreach (MeshRenderer original in held.GetComponentsInChildren<MeshRenderer>())
            {
                MeshFilter shape = original.GetComponent<MeshFilter>();
                if (shape != null && IsClosestModel(original))
                {
                    GameObject part = new GameObject(original.name);
                    part.transform.SetParent(copy.transform, false);
                    part.transform.localPosition = Quaternion.Inverse(held.transform.rotation) * (original.transform.position - held.transform.position);
                    part.transform.localRotation = Quaternion.Inverse(held.transform.rotation) * original.transform.rotation;
                    part.transform.localScale = original.transform.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = shape.sharedMesh;
                    MeshRenderer model = part.AddComponent<MeshRenderer>();
                    model.sharedMaterials = original.sharedMaterials;
                    model.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            return copy;
        }

        /// <summary>Many models come in several versions, and the game shows one of them depending on the distance.</summary>
        private static bool IsClosestModel(Renderer model)
        {
            LODGroup versions = model.GetComponentInParent<LODGroup>();
            if (versions == null)
            {
                return true;
            }

            LOD[] levels = versions.GetLODs();
            bool isInAny = System.Array.Exists(levels, level => System.Array.IndexOf(level.renderers, model) >= 0);
            return !isInAny || System.Array.IndexOf(levels[0].renderers, model) >= 0;
        }

        private static void RemoveCopies()
        {
            PlantOutline.Hide();
            if (s_copies.Count > 0 || s_cells.Count > 0)
            {
                s_copies.ForEach(Object.Destroy);
                s_copies.Clear();
                s_cells.Clear();
            }

            s_copiedPiece = null;
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second) => Vector2.Distance(new Vector2(first.x, first.z), new Vector2(second.x, second.z));

        [HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
        internal static class ShowPatch
        {
            private static void Postfix(Player __instance)
            {
                if (__instance != Player.m_localPlayer || !IsActive || !GameAccess.HeldPiece(__instance).activeSelf)
                {
                    RemoveCopies();
                    return;
                }

                GameObject held = GameAccess.HeldPiece(__instance);
                if (!HasDirection(__instance))
                {
                    PlantCells.ChooseDirection(held.transform);
                    s_directedPlant = held.name;
                }

                s_cells = PlantCells.Find(held.transform, held.GetComponent<Piece>(), held.GetComponent<Plant>());
                ShowCopies(held);
                PlantOutline.Show(PlantCells.FindCorners(held.transform, held.GetComponent<Plant>()));
            }
        }

        /// <summary>The game turns plants at random after planting and whenever it makes the held plant again. A field would then turn too.</summary>
        [HarmonyPatch]
        internal static class KeepTurnPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Player), nameof(Player.PlacePiece));
                yield return AccessTools.Method(typeof(Player), "SetupPlacementGhost");
            }

            private static void Prefix(int ___m_placeRotation, out int __state) => __state = ___m_placeRotation;

            private static void Postfix(Player __instance, ref int ___m_placeRotation, int __state)
            {
                ___m_placeRotation = HasDirection(__instance) ? __state : ___m_placeRotation;
            }
        }

        /// <summary>The game takes the seeds for one plant afterwards, so only the others are paid here.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
        internal static class PlacePatch
        {
            private static bool Prefix(Player __instance, Piece piece, ref bool __result)
            {
                if (__instance != Player.m_localPlayer || !IsActive || s_cells.Count == 0)
                {
                    return true;
                }

                List<Vector3> cells = s_cells.GetRange(0, Mathf.Min(s_cells.Count, CountAffordable(__instance, piece)));
                Quaternion rotation = GameAccess.HeldPiece(__instance).transform.rotation;
                bool isCheated = (__instance.GetInventory().ItemCheated(piece.m_resources) || __instance.NoCostCheat()) && !PlayerProfile.s_bypassCheatChecks;
                for (int i = 0; i < cells.Count; i++)
                {
                    __instance.PlacePiece(piece, cells[i], rotation, i == 0, isCheated);
                }

                Game.instance.IncrementPlayerStat(PlayerStatType.Builds, cells.Count, isCheated);
                Game.instance.GetPlayerProfile().IncrementStatBuildPiecePlaced(piece.m_name, cells.Count, isCheated);

                if (cells.Count > 1)
                {
                    PayForOthers(__instance, piece, cells.Count - 1);
                }

                __result = cells.Count > 0;
                return false;
            }

            private static void PayForOthers(Player player, Piece piece, int amount)
            {
                if (!IsFree(player, piece))
                {
                    player.ConsumeResources(piece.m_resources, 0, -1, amount);
                }

                Skills.SkillType skill = GameAccess.HeldPieces(player).m_skill;
                if (skill != Skills.SkillType.None)
                {
                    player.RaiseSkill(skill, amount);
                }
            }

            private static int CountAffordable(Player player, Piece piece)
            {
                int affordable = int.MaxValue;
                foreach (Piece.Requirement requirement in piece.m_resources)
                {
                    int needed = requirement.m_resItem == null || IsFree(player, piece) ? 0 : requirement.m_amount;
                    affordable = needed > 0 ? Mathf.Min(affordable, CountOwned(player, requirement.m_resItem.m_itemData.m_shared.m_name) / needed) : affordable;
                }

                return affordable;
            }

            private static int CountOwned(Player player, string name)
            {
                return player.GetInventory().CountItems(name) + (QualityOfLifePlugin.Options.CraftFromChests.Value ? ChestStock.Count(name) : 0);
            }

            private static bool IsFree(Player player, Piece piece) => player.NoCostCheat() || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
        }
    }
}
