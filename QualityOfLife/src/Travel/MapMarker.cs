using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>Something in the world that should be on the large map.</summary>
    internal readonly struct MapMarker
    {
        public MapMarker(ZDOID id, Vector3 position, string name, Sprite picture)
        {
            Id = id;
            Position = position;
            Name = name;
            Picture = picture;
        }

        public ZDOID Id { get; }

        public Vector3 Position { get; }

        public string Name { get; }

        public Sprite Picture { get; }
    }
}
