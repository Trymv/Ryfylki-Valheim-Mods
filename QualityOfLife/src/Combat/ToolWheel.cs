using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using RyfylkiQualityOfLife.Common;
using RyfylkiQualityOfLife.Farming;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>A list of axes, pickaxes, the hoe and the cultivator, opened by holding a key.</summary>
    internal static class ToolWheel
    {
        private const string BuildingToolsId = "trym.valheim.ryfylki.buildingtools";
        private const float LookDistance = 25f;
        private const float IconSize = 72f;
        private const float Gap = 8f;

        private static readonly HashSet<string> s_groundTools = new HashSet<string> { "Hoe", "Cultivator" };
        private static List<ItemDrop.ItemData> s_tools = new List<ItemDrop.ItemData>();
        private static int s_chosen;
        private static bool s_isOpen;

        /// <summary>Never while the same key and the wheel choose arrows.</summary>
        public static bool IsOpen => s_isOpen && !UiMod.IsChangingArrows;

        private enum Target
        {
            Nothing,
            Wood,
            Rock
        }

        public static void Update(Player player)
        {
            bool isWanted = QualityOfLifePlugin.Options.ToolWheel.Value && !UiMod.IsChangingArrows && MenuKey.IsHeld && Keys.CanPlay(player) && (IsOpen || CanOpen(player));
            if (!isWanted)
            {
                s_isOpen = false;
                return;
            }

            if (!IsOpen)
            {
                TryOpen(player);
            }

            int step = IsOpen ? ScrollWheel.ReadStep() : 0;
            if (step != 0)
            {
                Choose(player, step);
            }
        }

        public static void Draw()
        {
            if (!IsOpen)
            {
                return;
            }

            float width = (s_tools.Count * (IconSize + Gap)) - Gap;
            float left = (GuiTools.Width - width) * 0.5f;
            const float top = GuiTools.DesignHeight * 0.66f;
            for (int i = 0; i < s_tools.Count; i++)
            {
                Rect area = new Rect(left + (i * (IconSize + Gap)), top, IconSize, IconSize);
                GuiTools.Fill(area, i == s_chosen ? new Color(0.75f, 0.45f, 0.1f, 0.85f) : new Color(0f, 0f, 0f, 0.6f));
                GuiTools.DrawSprite(new Rect(area.x + 6f, area.y + 6f, IconSize - 12f, IconSize - 12f), s_tools[i].GetIcon(), Color.white);
            }

            string name = s_chosen >= 0 ? Localization.instance.Localize(s_tools[s_chosen].m_shared.m_name) : "Scroll to choose a tool";
            GuiTools.DrawText(new Rect(0f, top + IconSize + 6f, GuiTools.Width, 30f), name, 20, GuiTools.Orange);
        }

        /// <summary>
        /// With a hammer or hoe in hand, the key belongs to Building Tools when that is installed. A menu that is already
        /// open stays open when the hoe is chosen.
        /// </summary>
        private static bool CanOpen(Player player) => !player.InPlaceMode() || (!PlantGrid.IsHoldingPlant && !Chainloader.PluginInfos.ContainsKey(BuildingToolsId));

        private static void TryOpen(Player player)
        {
            Target target = FindTarget();
            if (target == Target.Nothing && !QualityOfLifePlugin.Options.ToolWheelAnywhere.Value)
            {
                return;
            }

            s_tools = player.GetInventory().GetAllItems().Where(IsTool).OrderByDescending(item => IsFor(item, target)).ThenBy(IsGroundTool).ThenByDescending(item => item.m_shared.m_toolTier).ToList();
            s_chosen = s_tools.FindIndex(player.IsItemEquiped);
            s_isOpen = s_tools.Count > 0;
        }

        private static void Choose(Player player, int step)
        {
            int count = s_tools.Count;
            s_chosen = s_chosen < 0 ? 0 : (s_chosen - step + count) % count;
            ItemDrop.ItemData tool = s_tools[s_chosen];
            if (player.GetInventory().ContainsItem(tool) && !player.IsItemEquiped(tool))
            {
                player.EquipItem(tool);
            }
        }

        private static bool IsTool(ItemDrop.ItemData item)
        {
            return IsGroundTool(item) || (item.IsWeapon() && (item.m_shared.m_damages.m_chop > 0f || item.m_shared.m_damages.m_pickaxe > 0f));
        }

        private static bool IsGroundTool(ItemDrop.ItemData item) => item.m_dropPrefab != null && s_groundTools.Contains(item.m_dropPrefab.name);

        private static bool IsFor(ItemDrop.ItemData item, Target target)
        {
            return (target == Target.Wood && item.m_shared.m_damages.m_chop > 0f) || (target == Target.Rock && item.m_shared.m_damages.m_pickaxe > 0f);
        }

        private static Target FindTarget()
        {
            Transform camera = Utils.GetMainCamera().transform;
            int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
            if (!Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, LookDistance, mask))
            {
                return Target.Nothing;
            }

            GameObject target = Projectile.FindHitObject(hit.collider);
            if (target.GetComponent<TreeBase>() != null || target.GetComponent<TreeLog>() != null || IsWoodenThing(target))
            {
                return Target.Wood;
            }

            bool isRock = target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null || IsMineable(target.GetComponent<Destructible>());
            return isRock ? Target.Rock : Target.Nothing;
        }

        private static bool IsWoodenThing(GameObject target)
        {
            Destructible thing = target.GetComponent<Destructible>();
            return thing != null && thing.GetDestructibleType() == DestructibleType.Tree;
        }

        private static bool IsMineable(Destructible thing)
        {
            return thing != null && thing.m_damages.m_pickaxe != HitData.DamageModifier.Immune && thing.m_damages.m_pickaxe != HitData.DamageModifier.Ignore;
        }
    }
}
