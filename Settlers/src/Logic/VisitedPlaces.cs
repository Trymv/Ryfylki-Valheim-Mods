using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Knows whether a walk comes to new places. Somebody who only walks back and forth does not.</summary>
    public sealed class VisitedPlaces
    {
        /// <summary>In metres.</summary>
        private const float SizeOfPlace = 1.5f;

        private readonly HashSet<Vector3Int> _visited = new HashSet<Vector3Int>();

        /// <returns>True when nobody was in this place since the last <see cref="Forget"/>.</returns>
        public bool Visit(Vector3 position) => _visited.Add(Vector3Int.RoundToInt(position / SizeOfPlace));

        public void Forget() => _visited.Clear();
    }
}
