using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>The sound of a horn, made from its overtones, as the game has none.</summary>
    public static class HornTone
    {
        private const float SecondsToStart = 0.12f;
        private const float SecondsToEnd = 0.45f;

        /// <summary>A horn starts a little too low and then finds its tone.</summary>
        private const float BendAtStart = 0.06f;

        private static readonly float[] s_overtones = { 1f, 0.75f, 0.55f, 0.38f, 0.24f, 0.15f, 0.09f, 0.05f };

        /// <param name="frequency">Of the lowest tone, in vibrations each second.</param>
        /// <returns>From -1 to 1.</returns>
        public static float[] Make(float frequency, float seconds, int samplesEachSecond)
        {
            float[] samples = new float[(int)(seconds * samplesEachSecond)];
            float sum = 0f;
            Array.ForEach(s_overtones, strength => sum += strength);
            double turns = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)samplesEachSecond;
                turns += frequency * (1d - BendAtStart * Math.Exp(-time * 9d) + 0.004d * Math.Sin(time * 32d)) / samplesEachSecond;
                samples[i] = Loudness(time, seconds) * Wave(turns, Loudness(time, seconds)) / sum;
            }

            return samples;
        }

        private static float Loudness(float time, float seconds) => Math.Min(1f, Math.Min(time / SecondsToStart, Math.Max(0f, seconds - time) / SecondsToEnd));

        /// <summary>The high tones only come when the horn is blown hard.</summary>
        private static float Wave(double turns, float loudness)
        {
            double sum = 0d;
            for (int i = 0; i < s_overtones.Length; i++)
            {
                sum += s_overtones[i] * Math.Pow(loudness, i * 0.5d) * Math.Sin(2d * Math.PI * turns * (i + 1));
            }

            return (float)sum;
        }
    }
}
