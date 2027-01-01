using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;
using UnityEngine.AI;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// The rungs of a stepladder are so far apart that the game's maps have no way over them, though everybody who walks against
    /// them is lifted up. A slope over the rungs, which exists only in the map, tells settlers that they can walk there.
    /// </summary>
    internal static class LadderSlopes
    {
        private const float Thickness = 0.1f;
        private const float Width = 1f;

        /// <summary>The ends of each kind of ladder, measured from the place of the piece.</summary>
        private static readonly Dictionary<string, (Vector3 Bottom, Vector3 Top)> s_ends = new Dictionary<string, (Vector3 Bottom, Vector3 Top)>
        {
            ["wood_stepladder"] = (new Vector3(0f, 0f, 1f), new Vector3(0f, 2f, -1f)),
            ["Piece_grausten_stone_ladder"] = (new Vector3(0f, 0f, 0.75f), new Vector3(0f, 2f, -1.25f)),
        };

        public static bool IsLadder(Piece piece) => s_ends.ContainsKey(Utils.GetPrefabName(piece.gameObject));

        public static LadderEnds EndsOf(Piece ladder)
        {
            (Vector3 bottom, Vector3 top) = s_ends[Utils.GetPrefabName(ladder.gameObject)];
            return new LadderEnds(ladder.transform.TransformPoint(bottom), ladder.transform.TransformPoint(top));
        }

        /// <param name="sources">What the game found for one square of the map.</param>
        public static void AddTo(List<NavMeshBuildSource> sources)
        {
            List<NavMeshBuildSource> slopes = sources
                .Select(source => source.component as Collider)
                .Where(part => part != null)
                .Select(part => part.GetComponentInParent<Piece>())
                .Where(piece => piece != null && IsLadder(piece))
                .Distinct()
                .Select(piece => MakeSlope(piece.transform, s_ends[Utils.GetPrefabName(piece.gameObject)]))
                .ToList();
            sources.AddRange(slopes);
        }

        private static NavMeshBuildSource MakeSlope(Transform ladder, (Vector3 Bottom, Vector3 Top) ends)
        {
            Quaternion rotation = Quaternion.LookRotation(ends.Top - ends.Bottom);
            Vector3 middle = (ends.Bottom + ends.Top) * 0.5f - rotation * Vector3.up * (Thickness * 0.5f);
            return new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = ladder.localToWorldMatrix * Matrix4x4.TRS(middle, rotation, Vector3.one),
                size = new Vector3(Width, Thickness, Vector3.Distance(ends.Bottom, ends.Top)),
            };
        }
    }
}
