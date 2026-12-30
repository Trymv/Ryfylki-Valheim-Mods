using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Takes away what lies between or inside the blocks of a preview, so that walls that touch look like one shape.
    /// </summary>
    public static class HiddenFaceRemover
    {
        // Positions far from the middle of the map are only correct to about a millimetre.
        private const float Tolerance = 0.01f;

        public static List<PreviewFace> VisibleParts(IReadOnlyList<PreviewFace> faces)
        {
            List<PreviewSolid> solids = faces.Select(face => face.Solid).Where(solid => solid != null).Distinct().ToList();
            Dictionary<PreviewSolid, int> order = Enumerable.Range(0, solids.Count).ToDictionary(index => solids[index]);
            Dictionary<PreviewSolid, List<PreviewSolid>> neighbours = NeighboursOf(solids);
            List<PreviewFace> visible = new List<PreviewFace>(faces.Count);
            foreach (PreviewFace face in faces)
            {
                List<PreviewFace> parts = new List<PreviewFace> { face };
                if (face.Solid != null)
                {
                    foreach (PreviewSolid neighbour in neighbours[face.Solid].Where(neighbour => !IsOnOneSide(face, neighbour)))
                    {
                        parts = parts.SelectMany(part => Outside(part, neighbour, order[neighbour] < order[face.Solid])).ToList();
                    }
                }

                visible.AddRange(parts);
            }

            return visible;
        }

        /// <summary>A quick check that is true for nearly every pair, so the slow part is skipped.</summary>
        private static bool IsOnOneSide(PreviewFace face, PreviewSolid solid)
        {
            foreach (SidePlane plane in solid.Planes)
            {
                bool isOutside = true;
                bool isTouchingOnly = true;
                for (int i = 0; i < face.Corners.Count && isOutside; i++)
                {
                    float distance = plane.DistanceTo(face.Corners[i]);
                    isOutside = distance > -Tolerance;
                    isTouchingOnly &= distance < Tolerance;
                }

                if (isOutside && !isTouchingOnly)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Goes from west to east, so that large copies do not compare every block with every other one.</summary>
        private static Dictionary<PreviewSolid, List<PreviewSolid>> NeighboursOf(List<PreviewSolid> solids)
        {
            Dictionary<PreviewSolid, List<PreviewSolid>> neighbours = solids.ToDictionary(solid => solid, _ => new List<PreviewSolid>());
            List<PreviewSolid> sorted = solids.OrderBy(solid => solid.Smallest.x).ToList();
            for (int first = 0; first < sorted.Count; first++)
            {
                for (int second = first + 1; second < sorted.Count && sorted[second].Smallest.x <= sorted[first].Largest.x + Tolerance; second++)
                {
                    if (sorted[first].IsCloseTo(sorted[second], Tolerance))
                    {
                        neighbours[sorted[first]].Add(sorted[second]);
                        neighbours[sorted[second]].Add(sorted[first]);
                    }
                }
            }

            return neighbours;
        }

        /// <param name="isSharedSideHidden">What to do where both blocks have the same side: only one of them should show it.</param>
        private static List<PreviewFace> Outside(PreviewFace face, PreviewSolid solid, bool isSharedSideHidden)
        {
            List<PreviewFace> outside = new List<PreviewFace>();
            PreviewFace inside = face;
            Vector3 middle = (face.Solid.Smallest + face.Solid.Largest) * 0.5f;
            foreach (SidePlane plane in solid.Planes)
            {
                float[] distances = inside.Corners.Select(corner => Rounded(plane.DistanceTo(corner))).ToArray();
                bool isInPlane = distances.All(distance => distance == 0f);
                bool isOnSameSide = isInPlane && plane.DistanceTo(middle) < 0f;
                bool isOutside = isInPlane ? isOnSameSide && !isSharedSideHidden : distances.All(distance => distance >= 0f);
                if (isOutside)
                {
                    return new List<PreviewFace> { face };
                }

                if (distances.Any(distance => distance > 0f))
                {
                    outside.Add(PartWhere(inside, distances));
                    inside = PartWhere(inside, distances.Select(distance => -distance).ToArray());
                }
            }

            return outside;
        }

        private static float Rounded(float distance) => Mathf.Abs(distance) < Tolerance ? 0f : distance;

        /// <summary>The part with positive distances. The cut gets no line, because the other block has one there.</summary>
        private static PreviewFace PartWhere(PreviewFace face, float[] distances)
        {
            List<Vector3> corners = new List<Vector3>();
            List<float> lineWidths = new List<float>();
            for (int i = 0; i < distances.Length; i++)
            {
                int next = (i + 1) % distances.Length;
                bool isLeaving = distances[next] < 0f;
                if (distances[i] >= 0f)
                {
                    corners.Add(face.Corners[i]);
                    lineWidths.Add(distances[i] == 0f && isLeaving ? 0f : face.LineWidths[i]);
                }

                if (distances[i] * distances[next] < 0f)
                {
                    corners.Add(Vector3.Lerp(face.Corners[i], face.Corners[next], distances[i] / (distances[i] - distances[next])));
                    lineWidths.Add(isLeaving ? 0f : face.LineWidths[i]);
                }
            }

            return new PreviewFace(corners, lineWidths, face.Solid);
        }
    }
}
