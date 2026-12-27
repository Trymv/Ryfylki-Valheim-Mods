using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiQualityOfLife.Sizes
{
    /// <summary>One type of chest, cart or boat with its own number of columns and rows.</summary>
    internal sealed class ContainerKind
    {
        /// <summary>The window has room for this many, and the game's largest chests have as many.</summary>
        public const int MostColumns = 8;
        public const int MostRows = 40;

        /// <summary>The sizes are from the game's files, version 1.0.32.</summary>
        public static ContainerKind[] MakeAll() => new[]
        {
            new ContainerKind("piece_chest_wood", "Chest", ContainerGroup.Chest, 5, 2),
            new ContainerKind("piece_chest_private", "Personal chest", ContainerGroup.Chest, 3, 2),
            new ContainerKind("piece_chest", "Reinforced chest", ContainerGroup.Chest, 6, 4),
            new ContainerKind("piece_chest_blackmetal", "Black metal chest", ContainerGroup.Chest, 8, 4),
            new ContainerKind("piece_chest_grausten", "Grausten chest", ContainerGroup.Chest, 8, 5),
            new ContainerKind("piece_chest_barrel", "Barrel", ContainerGroup.Chest, 6, 2),
            new ContainerKind("piece_chest_warderobe", "Wardrobe", ContainerGroup.Chest, 5, 10),
            new ContainerKind("Cart", "Cart", ContainerGroup.Cart, 6, 3),
            new ContainerKind("Karve", "Karve", ContainerGroup.Boat, 2, 2),
            new ContainerKind("VikingShip", "Longship", ContainerGroup.Boat, 6, 3),
            new ContainerKind("VikingShip_Ashlands", "Drakkar", ContainerGroup.Boat, 8, 4)
        };

        private ContainerKind(string prefabName, string name, ContainerGroup group, int normalColumns, int normalRows)
        {
            PrefabName = prefabName;
            Name = name;
            Group = group;
            NormalColumns = normalColumns;
            NormalRows = normalRows;
        }

        public string PrefabName { get; }

        public string Name { get; }

        public ContainerGroup Group { get; }

        public int NormalColumns { get; }

        public int NormalRows { get; }

        public ConfigEntry<int> Columns { get; set; }

        public ConfigEntry<int> Rows { get; set; }

        public int RowsTimes(float factor) => Mathf.Clamp(Mathf.CeilToInt(NormalRows * factor), 1, MostRows);
    }

    internal enum ContainerGroup
    {
        Chest,
        Cart,
        Boat
    }
}
