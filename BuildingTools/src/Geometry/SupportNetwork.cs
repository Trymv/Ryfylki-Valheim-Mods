using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>A place where a piece touches something that can carry it.</summary>
    public readonly struct SupportContact
    {
        private const int NoPiece = -1;

        private SupportContact(int other, float fixedSupport, Vector3 towards, float distance)
        {
            Other = other;
            FixedSupport = fixedSupport;
            Towards = towards;
            Distance = distance;
        }

        /// <summary>Number of the piece in the network that carries, when it is not something that already stands.</summary>
        public int Other { get; }

        public bool IsFixed => Other == NoPiece;

        public float FixedSupport { get; }

        /// <summary>From the middle of the carried piece to the place where they touch.</summary>
        public Vector3 Towards { get; }

        /// <summary>The distance between the pieces, as the game counts it.</summary>
        public float Distance { get; }

        public static SupportContact WithPiece(int other, Vector3 towards, float distance) => new SupportContact(other, 0f, towards, distance);

        public static SupportContact WithStanding(float support, Vector3 towards, float distance) => new SupportContact(NoPiece, support, towards, distance);
    }

    /// <summary>A planned piece and everything it touches.</summary>
    public sealed class SupportNode
    {
        public SupportNode(SupportMaterial material)
        {
            Material = material;
        }

        public SupportMaterial Material { get; }

        /// <summary>Touches the ground or a rock, so it has all the support it can get.</summary>
        public bool IsOnGround { get; set; }

        public List<SupportContact> Contacts { get; } = new List<SupportContact>();
    }

    /// <summary>
    /// Works out how much support every planned piece will have, with the same rules as the game: support passes from
    /// piece to piece, and gets weaker with the distance, most of all sideways.
    /// </summary>
    public sealed class SupportNetwork
    {
        private const float OppositeSidesDegrees = 100f;
        private const float HighestContactThatCarries = 0.05f;
        private const float SafetyFactor = 1.2f;
        private const float SmallestImprovement = 0.05f;
        private const int MostChecksPerPiece = 200;

        private static readonly List<SupportContact> NoContacts = new List<SupportContact>();

        private readonly IReadOnlyList<SupportNode> _nodes;
        private readonly List<int>[] _carriedBy;

        public SupportNetwork(IReadOnlyList<SupportNode> nodes)
        {
            _nodes = nodes;
            _carriedBy = nodes.Select(_ => new List<int>()).ToArray();
            for (int i = 0; i < nodes.Count; i++)
            {
                foreach (int other in nodes[i].Contacts.Where(contact => !contact.IsFixed).Select(contact => contact.Other).Distinct())
                {
                    _carriedBy[other].Add(i);
                }
            }
        }

        /// <summary>The support of every piece.</summary>
        public float[] Solve() => Improve(new float[_nodes.Count], new Dictionary<int, List<SupportContact>>(), Enumerable.Range(0, _nodes.Count));

        /// <summary>
        /// The support after something new, such as a pole, was put under some of the pieces. It never makes anything
        /// weaker, so only the pieces around it have to be looked at again.
        /// </summary>
        /// <param name="support">The support without the newest contacts.</param>
        /// <param name="extraContacts">All contacts with new things, by the number of the piece.</param>
        /// <param name="changed">The pieces that have got new contacts.</param>
        public float[] SolveWith(float[] support, IReadOnlyDictionary<int, List<SupportContact>> extraContacts, IEnumerable<int> changed)
        {
            return Improve((float[])support.Clone(), extraContacts, changed);
        }

        public bool IsStable(int index, float support) => support >= NeededBy(_nodes[index].Material);

        /// <summary>0 for a piece that stays up, and up to 2 for one without any support. Falling pieces always count at least 1.</summary>
        public float ShortageOf(int index, float support)
        {
            return IsStable(index, support) ? 0f : 2f - (support / NeededBy(_nodes[index].Material));
        }

        /// <summary>A bit more than the game asks for, because rain and other damage should not decide.</summary>
        public static float NeededBy(SupportMaterial material) => material.Min * SafetyFactor;

        private float[] Improve(float[] support, IReadOnlyDictionary<int, List<SupportContact>> extraContacts, IEnumerable<int> firstPieces)
        {
            Queue<int> waiting = new Queue<int>(firstPieces);
            HashSet<int> isWaiting = new HashSet<int>(waiting);
            int remainingChecks = MostChecksPerPiece * _nodes.Count;
            while (waiting.Count > 0 && remainingChecks-- > 0)
            {
                int current = waiting.Dequeue();
                isWaiting.Remove(current);
                List<SupportContact> extra = extraContacts.TryGetValue(current, out List<SupportContact> found) ? found : NoContacts;
                float better = SupportOf(_nodes[current], extra, support);
                if (better > support[current] + SmallestImprovement)
                {
                    support[current] = better;
                    foreach (int carried in _carriedBy[current].Where(isWaiting.Add))
                    {
                        waiting.Enqueue(carried);
                    }
                }
            }

            return support;
        }

        private static float SupportOf(SupportNode node, List<SupportContact> extraContacts, float[] support)
        {
            SupportMaterial material = node.Material;
            if (node.IsOnGround)
            {
                return material.Max;
            }

            float best = 0f;
            List<(Vector3 Direction, float Support)> below = new List<(Vector3 Direction, float Support)>();
            foreach (SupportContact contact in node.Contacts.Concat(extraContacts))
            {
                float carrying = contact.IsFixed ? contact.FixedSupport : support[contact.Other];
                best = Math.Max(best, carrying * (1f - (material.HorizontalLoss * contact.Distance)));
                Vector3 towards = contact.Towards;
                if (towards.y < HighestContactThatCarries && carrying > 0f)
                {
                    float down = Math.Max(0f, -towards.normalized.y);
                    float share = Mathf.Acos(1f - down) / (Mathf.PI / 2f);
                    float loss = Mathf.Lerp(material.HorizontalLoss, material.VerticalLoss, share);
                    best = Math.Max(best, carrying * (1f - (loss * contact.Distance)));
                    below.Add((new Vector3(towards.x, 0f, towards.z), carrying * (1f - (material.VerticalLoss * contact.Distance))));
                }
            }

            return Math.Min(material.Max, Math.Max(best, BestOfOppositeSides(below, best)));
        }

        /// <summary>Two supports on opposite sides count as their average, like a beam between two walls.</summary>
        private static float BestOfOppositeSides(List<(Vector3 Direction, float Support)> contacts, float best)
        {
            for (int i = 0; i < contacts.Count; i++)
            {
                for (int j = i + 1; j < contacts.Count; j++)
                {
                    float average = (contacts[i].Support + contacts[j].Support) * 0.5f;
                    bool isBetter = average > best && Vector3.Angle(contacts[i].Direction, contacts[j].Direction) >= OppositeSidesDegrees;
                    best = isBetter ? average : best;
                }
            }

            return best;
        }
    }
}
