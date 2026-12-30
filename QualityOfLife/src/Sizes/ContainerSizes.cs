using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Sizes
{
    /// <summary>
    /// The columns and rows of chests, carts and boats. Items are saved in the places they would have with the game's own number of
    /// columns, so nothing is lost when the mod is removed or the number is changed.
    /// </summary>
    internal static class ContainerSizes
    {
        private const float SecondsAfterChange = 0.5f;

        /// <summary>The game drops items outside the columns while it loads, so all are let in first and moved afterwards.</summary>
        private const int ColumnsWhileLoading = 256;

        /// <summary>How many columns the chest had when it was saved. It is missing when that was the game's own number.</summary>
        private static readonly int s_savedColumns = "RyfylkiColumns".GetStableHashCode();

        private static readonly AccessTools.FieldRef<Inventory, int> s_columnsOf = AccessTools.FieldRefAccess<Inventory, int>("m_width");
        private static readonly AccessTools.FieldRef<Container, Inventory> s_inventoryOf = AccessTools.FieldRefAccess<Container, Inventory>("m_inventory");
        private static readonly ConditionalWeakTable<Container, NormalSize> s_normalSizes = new ConditionalWeakTable<Container, NormalSize>();
        private static float s_updateTime = float.MaxValue;

        public static void OnSettingChanged(object sender, SettingChangedEventArgs change)
        {
            if (change.ChangedSetting.Definition.Section == QualityOptions.Containers)
            {
                // Waits a little, because a slider changes many times while it is pulled.
                s_updateTime = Time.unscaledTime + SecondsAfterChange;
            }
        }

        /// <summary>Changes everything that is loaded already. What is open waits until it is closed.</summary>
        public static void Update()
        {
            if (Time.unscaledTime < s_updateTime)
            {
                return;
            }

            bool isAnyOpen = false;
            foreach (Container container in Object.FindObjectsByType<Container>(FindObjectsSortMode.None))
            {
                if (container.IsInUse())
                {
                    isAnyOpen = true;
                }
                else if (s_inventoryOf(container) != null && s_normalSizes.TryGetValue(container, out NormalSize normal))
                {
                    UseChosenSize(container, normal);
                    FitItems(container);
                }
            }

            s_updateTime = isAnyOpen ? Time.unscaledTime + SecondsAfterChange : float.MaxValue;
        }

        private static void UseChosenSize(Container container, NormalSize normal)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            string prefabName = Utils.GetPrefabName(container.m_rootObjectOverride != null ? container.m_rootObjectOverride.gameObject : container.gameObject);
            ContainerKind kind = options.ContainerSizes.Value ? options.ContainerKinds.FirstOrDefault(candidate => candidate.PrefabName == prefabName) : null;
            container.m_width = kind != null ? kind.Columns.Value : normal.Columns;
            container.m_height = kind != null ? kind.Rows.Value : normal.Rows;
        }

        private static void FitItems(Container container)
        {
            Inventory inventory = s_inventoryOf(container);
            List<ItemDrop.ItemData> items = inventory.GetAllItems();
            s_columnsOf(inventory) = container.m_width;
            ContainerLayout.MoveIntoColumns(items, container.m_width);
            inventory.SetHeight(Mathf.Max(container.m_height, ContainerLayout.RowsUsed(items)));
        }

        private sealed class NormalSize
        {
            public NormalSize(int columns, int rows)
            {
                Columns = columns;
                Rows = rows;
            }

            public int Columns { get; }

            public int Rows { get; }
        }

        [HarmonyPatch(typeof(Container), "Awake")]
        internal static class SizePatch
        {
            private static void Prefix(Container __instance)
            {
                if (__instance.GetComponent<TombStone>() != null)
                {
                    return;
                }

                NormalSize normal = s_normalSizes.GetValue(__instance, container => new NormalSize(container.m_width, container.m_height));
                UseChosenSize(__instance, normal);
            }
        }

        [HarmonyPatch(typeof(Container), "Load")]
        internal static class LoadPatch
        {
            private static void Prefix(Container __instance, Inventory ___m_inventory, out bool __state)
            {
                __state = ___m_inventory != null && s_normalSizes.TryGetValue(__instance, out NormalSize _);
                if (__state)
                {
                    s_columnsOf(___m_inventory) = ColumnsWhileLoading;
                }
            }

            private static void Postfix(Container __instance, ZNetView ___m_nview, Inventory ___m_inventory, bool __result, bool __state)
            {
                if (__result && __instance.GetComponent<TombStone>() != null)
                {
                    // Items from the slots of Ryfylki - UI keep their rows in the grave, and must be seen when it is opened by hand.
                    ___m_inventory.SetHeight(Mathf.Max(___m_inventory.GetHeight(), ContainerLayout.RowsUsed(___m_inventory.GetAllItems())));
                }

                if (!__state || !__result || ___m_nview.GetZDO().GetByteArray(ZDOVars.s_items) == null || !s_normalSizes.TryGetValue(__instance, out NormalSize normal))
                {
                    return;
                }

                int columns = Mathf.Max(1, ___m_nview.GetZDO().GetInt(s_savedColumns, normal.Columns));
                foreach (ItemDrop.ItemData item in ___m_inventory.GetAllItems())
                {
                    item.m_gridPos = ContainerLayout.ChangeWidth(item.m_gridPos, normal.Columns, columns);
                }

                FitItems(__instance);
            }

            private static void Finalizer(Container __instance, Inventory ___m_inventory, bool __state)
            {
                if (__state)
                {
                    s_columnsOf(___m_inventory) = __instance.m_width;
                }
            }
        }

        [HarmonyPatch(typeof(Container), "Save")]
        internal static class SavePatch
        {
            private static void Prefix(Container __instance, ZNetView ___m_nview, Inventory ___m_inventory, out Dictionary<ItemDrop.ItemData, Vector2i> __state)
            {
                __state = null;
                if (!s_normalSizes.TryGetValue(__instance, out NormalSize normal))
                {
                    return;
                }

                List<ItemDrop.ItemData> items = ___m_inventory.GetAllItems();
                int columns = Mathf.Max(__instance.m_width, ContainerLayout.ColumnsUsed(items));
                if (___m_nview.GetZDO().GetInt(s_savedColumns, normal.Columns) != columns)
                {
                    ___m_nview.GetZDO().Set(s_savedColumns, columns);
                }

                if (columns != normal.Columns)
                {
                    __state = items.ToDictionary(item => item, item => item.m_gridPos);
                    items.ForEach(item => item.m_gridPos = ContainerLayout.ChangeWidth(item.m_gridPos, columns, normal.Columns));
                }
            }

            private static void Finalizer(Dictionary<ItemDrop.ItemData, Vector2i> __state)
            {
                if (__state == null)
                {
                    return;
                }

                foreach (KeyValuePair<ItemDrop.ItemData, Vector2i> place in __state)
                {
                    place.Key.m_gridPos = place.Value;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Vagon), "SetMass")]
    internal static class LightCartPatch
    {
        private static void Prefix(Vagon __instance, ref float mass)
        {
            if (QualityOfLifePlugin.Options.LightCarts.Value)
            {
                mass = Mathf.Min(mass, __instance.m_baseMass);
            }
        }
    }
}
