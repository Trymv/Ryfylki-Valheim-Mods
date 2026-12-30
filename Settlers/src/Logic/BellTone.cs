using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>One stroke of an iron bell. The overtones of a bell do not fit together as those of a horn do, and the high ones end first.</summary>
    public static class BellTone
    {
        private const float SecondsToStart = 0.003f;

        private static readonly (float Height, float Strength, float Seconds)[] s_partials =
        {
            (0.5f, 0.45f, 2.2f),
            (1f, 0.8f, 1.5f),
            (1.19f, 0.6f, 1.2f),
            (1.5f, 0.35f, 0.9f),
            (2f, 0.7f, 0.8f),
            (2.66f, 0.35f, 0.45f),
            (3.01f, 0.25f, 0.35f),
            (4.1f, 0.2f, 0.2f),
        };

        /// <param name="frequency">Of the tone that is heard, in vibrations each second.</param>
        /// <returns>From -1 to 1.</returns>
        public static float[] Make(float frequency, float seconds, int samplesEachSecond)
        {
            float[] samples = new float[(int)(seconds * samplesEachSecond)];
            float sum = 0f;
            Array.ForEach(s_partials, partial => sum += partial.Strength);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)samplesEachSecond;
                float edges = Math.Min(1f, Math.Min(time / SecondsToStart, (seconds - time) * 10f));
                samples[i] = edges * Stroke(frequency, time) / sum;
            }

            return samples;
        }

        private static float Stroke(float frequency, float time)
        {
            double sum = 0d;
            foreach ((float height, float strength, float seconds) in s_partials)
            {
                sum += strength * Math.Exp(-time / seconds * 3d) * Math.Sin(2d * Math.PI * frequency * height * time);
            }

            return (float)sum;
        }
    }
}
