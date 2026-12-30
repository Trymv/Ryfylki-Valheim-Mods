using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Sizes
{
    /// <summary>Stack sizes, weights and the durability of tools. Always counted from the game's own values.</summary>
    [HarmonyPatch(typeof(ObjectDB), "UpdateRegisters")]
    internal static class ItemSizes
    {
        private const int LargestStack = 9999;

        private static readonly HashSet<string> s_materials = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Wood", "FineWood", "RoundLog", "ElderBark", "YggdrasilWood", "Blackwood", "Frostwood", "Stone", "Flint", "Obsidian", "BlackMarble", "Grausten", "Coal",
            "CopperOre", "CopperScrap", "TinOre", "IronScrap", "IronOre", "SilverOre", "BlackMetalScrap", "FlametalOre", "FlametalOreNew", "GoldOre", "BronzeScrap",
            "Copper", "Tin", "Bronze", "Iron", "Silver", "BlackMetal", "Flametal", "FlametalNew", "Gold", "Crystal", "Chitin", "Softtissue"
        };

        private static readonly HashSet<string> s_tools = new HashSet<string> { "Hammer", "Hoe", "Cultivator" };
        private static readonly Dictionary<string, OriginalItem> s_originals = new Dictionary<string, OriginalItem>();

        /// <summary>The settings of a server arrive after the items are loaded.</summary>
        public static void Refresh()
        {
            if (ObjectDB.instance != null)
            {
                ChangeAll(ObjectDB.instance);
            }
        }

        private static void Postfix(ObjectDB __instance) => ChangeAll(__instance);

        private static void ChangeAll(ObjectDB items)
        {
            HashSet<string> extraMaterials = new HashSet<string>(QualityOfLifePlugin.Options.ExtraBulkItems.Value.Split(',').Select(name => name.Trim()), StringComparer.OrdinalIgnoreCase);
            foreach (GameObject prefab in items.m_items.Where(prefab => prefab != null))
            {
                ItemDrop item = prefab.GetComponent<ItemDrop>();
                if (item != null)
                {
                    Change(prefab.name, item.m_itemData.m_shared, s_materials.Contains(prefab.name) || extraMaterials.Contains(prefab.name));
                }
            }
        }

        private static void Change(string name, ItemDrop.ItemData.SharedData item, bool isMaterial)
        {
            if (!s_originals.TryGetValue(name, out OriginalItem original))
            {
                original = new OriginalItem(item);
                s_originals.Add(name, original);
            }

            QualityOptions options = QualityOfLifePlugin.Options;
            item.m_maxStackSize = options.ItemSizes.Value ? StackSize(original.StackSize, isMaterial) : original.StackSize;
            item.m_weight = options.ItemSizes.Value ? original.Weight * (isMaterial ? options.BulkWeight.Value : options.OtherWeight.Value) : original.Weight;
            if (s_tools.Contains(name))
            {
                float factor = options.ToolDurability.Value ? options.ToolDurabilityFactor.Value : 1f;
                item.m_maxDurability = original.Durability * factor;
                item.m_durabilityPerLevel = original.DurabilityPerLevel * factor;
            }
        }

        /// <summary>What cannot be stacked in the game, such as armour, stays that way.</summary>
        private static int StackSize(int original, bool isMaterial)
        {
            if (original <= 1)
            {
                return original;
            }

            QualityOptions options = QualityOfLifePlugin.Options;
            int size = isMaterial ? options.BulkStackSize.Value : Mathf.RoundToInt(original * options.OtherStackSize.Value);
            return Mathf.Clamp(size, original, LargestStack);
        }

        private sealed class OriginalItem
        {
            public OriginalItem(ItemDrop.ItemData.SharedData item)
            {
                StackSize = item.m_maxStackSize;
                Weight = item.m_weight;
                Durability = item.m_maxDurability;
                DurabilityPerLevel = item.m_durabilityPerLevel;
            }

            public int StackSize { get; }

            public float Weight { get; }

            public float Durability { get; }

            public float DurabilityPerLevel { get; }
        }
    }
}
