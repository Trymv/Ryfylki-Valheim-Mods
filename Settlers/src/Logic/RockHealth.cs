using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>The health of all parts of a rock, in the text that the game saves for it. Also works for rocks that are not loaded.</summary>
    public sealed class RockHealth
    {
        private readonly float[] _parts;

        private RockHealth(float[] parts)
        {
            _parts = parts;
        }

        public int PartsLeft => _parts.Count(health => health > 0f);

        /// <param name="saved">Empty for a rock that nobody has hit.</param>
        public static RockHealth Read(string saved, int partCount, float fullHealth)
        {
            float[] parts = Enumerable.Repeat(fullHealth, partCount).ToArray();
            if (!string.IsNullOrEmpty(saved))
            {
                using (BinaryReader reader = new BinaryReader(new MemoryStream(Convert.FromBase64String(saved))))
                {
                    int count = reader.ReadInt32();
                    for (int i = 0; i < count && i < partCount; i++)
                    {
                        parts[i] = reader.ReadSingle();
                    }
                }
            }

            return new RockHealth(parts);
        }

        /// <param name="chance">A random number from 0 to 1.</param>
        public void BreakOne(float chance)
        {
            List<int> left = Enumerable.Range(0, _parts.Length).Where(index => _parts[index] > 0f).ToList();
            if (left.Count > 0)
            {
                _parts[left[Math.Min(left.Count - 1, (int)(chance * left.Count))]] = 0f;
            }
        }

        public string ToText()
        {
            MemoryStream stream = new MemoryStream();
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(_parts.Length);
                _parts.ToList().ForEach(health => writer.Write(health));
                writer.Flush();
                return Convert.ToBase64String(stream.ToArray());
            }
        }
    }
}
