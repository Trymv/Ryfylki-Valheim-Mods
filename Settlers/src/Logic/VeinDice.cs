using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Random numbers for a part of a world, which are the same each time.</summary>
    public static class VeinDice
    {
        public static Random Of(int worldSeed, int zoneX, int zoneY)
        {
            unchecked
            {
                uint mixed = (uint)worldSeed;
                mixed = Mix(mixed ^ ((uint)zoneX * 0x9E3779B1u));
                mixed = Mix(mixed ^ ((uint)zoneY * 0x85EBCA77u));
                return new Random((int)(mixed & 0x7FFFFFFFu));
            }
        }

        /// <summary>Makes neighbours very different. The numbers are those of the well known hash MurmurHash3.</summary>
        private static uint Mix(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x85EBCA6Bu;
                value ^= value >> 13;
                value *= 0xC2B2AE35u;
                return value ^ (value >> 16);
            }
        }
    }
}
