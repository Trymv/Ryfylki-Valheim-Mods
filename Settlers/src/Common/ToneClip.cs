using System;
using UnityEngine;

namespace RyfylkiSettlers.Common
{
    /// <summary>Makes a sound of the game from numbers.</summary>
    internal static class ToneClip
    {
        public const int SamplesEachSecond = 22050;

        /// <summary>Unity asks for the sound in parts, which works in every version.</summary>
        public static AudioClip Make(string name, float[] samples)
        {
            int next = 0;
            return AudioClip.Create(name, samples.Length, 1, SamplesEachSecond, false, part =>
            {
                int count = Mathf.Min(part.Length, samples.Length - next);
                Array.Copy(samples, next, part, 0, count);
                next += count;
            }, position => next = position);
        }
    }
}
