using System.Collections.Generic;
using BepInEx.Configuration;

namespace RyfylkiQualityOfLife.Building
{
    /// <summary>A material that buildings are made of, and how much stronger the player wants it.</summary>
    internal sealed class BuildingMaterial
    {
        private BuildingMaterial(WearNTear.MaterialType type, string name, string examples, float defaultIncrease)
        {
            Type = type;
            Name = name;
            Examples = examples;
            DefaultIncrease = defaultIncrease;
        }

        public WearNTear.MaterialType Type { get; }

        public string Name { get; }

        public string Examples { get; }

        public float DefaultIncrease { get; }

        /// <summary>0 is as in the game, 0.5 is 50 % stronger.</summary>
        public ConfigEntry<float> Increase { get; set; }

        public static IReadOnlyList<BuildingMaterial> MakeAll(float woodIncrease, float stoneIncrease, float ironIncrease)
        {
            return new[]
            {
                new BuildingMaterial(WearNTear.MaterialType.Wood, "Wood", "Normal wood, darkwood and ashwood.", woodIncrease),
                new BuildingMaterial(WearNTear.MaterialType.HardWood, "Core wood", "Log walls, poles and beams, and the dvergr wood pieces.", woodIncrease),
                new BuildingMaterial(WearNTear.MaterialType.Timberwood, "Stave wood", "Stave walls, poles and beams.", woodIncrease),
                new BuildingMaterial(WearNTear.MaterialType.Stone, "Stone", "Stone walls, floors, arches and stairs.", stoneIncrease),
                new BuildingMaterial(WearNTear.MaterialType.Marble, "Black marble", "All black marble pieces.", stoneIncrease),
                new BuildingMaterial(WearNTear.MaterialType.Ashstone, "Grausten", "All grausten pieces, roofs included.", stoneIncrease),
                new BuildingMaterial(WearNTear.MaterialType.Iron, "Iron", "Wood iron poles and beams, iron floors and walls, and flametal.", ironIncrease)
            };
        }
    }
}
