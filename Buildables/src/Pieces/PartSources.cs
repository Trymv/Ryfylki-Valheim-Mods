using System;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>The models and textures of the game that the new pieces are made of.</summary>
    internal sealed class PartSources
    {
        private static readonly Quaternion s_longX = Quaternion.Euler(0f, -90f, 0f);
        private static readonly Quaternion s_longY = Quaternion.Euler(90f, 0f, 0f);
        private static readonly Quaternion s_thinX = Quaternion.Euler(0f, 0f, 90f);

        public PartSources(Func<string, GameObject> findPrefab)
        {
            GameObject pole = findPrefab("wood_pole2");
            GameObject floor = findPrefab("wood_floor");
            GameObject door = findPrefab("wood_door");
            Pole = PartSource.From(pole, "New", "WornBroken", s_longX);
            Plank = PartSource.From(floor, "New/high/plank", "Worn/high/plank", s_thinX);
            DoorPlank = PartSource.From(door, "door/plank (1)", "door/plank (1)", s_thinX);
            AshwoodBeam = PartSource.From(findPrefab("ashwood_beam_1m"), "New/default", "Worn/default", s_longY);
            AshwoodFloor = PartSource.From(findPrefab("ashwood_floor_1x1"), "new/stone_hgih", "worn/stone_hgih", Quaternion.identity);
            IronBar = PartSource.From(findPrefab("iron_grate"), "New/Cube.034_Cube.030", "Worn/Cube.034_Cube.030", s_longX);
        }

        public PartSource Pole { get; }

        public PartSource Plank { get; }

        public PartSource DoorPlank { get; }

        public PartSource AshwoodBeam { get; }

        public PartSource AshwoodFloor { get; }

        public PartSource IronBar { get; }
    }
}
