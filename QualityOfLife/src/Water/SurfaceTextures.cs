using System.Threading.Tasks;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>
    /// The pictures of the waves, calculated once in the background. From flat to steep view, less and less of the surface
    /// shows the sky, so there is one picture for each of these steps. Every picture can be repeated without seams.
    /// </summary>
    internal static class SurfaceTextures
    {
        /// <summary>Two sets of waves that move different ways, so the pattern always changes.</summary>
        public const int Sets = 2;

        /// <summary>How high a wave must be to show the sky, from almost everywhere to almost nowhere.</summary>
        public static readonly float[] Levels = { -0.9f, 0.1f, 0.9f, 1.6f };

        private const int Size = 256;
        private const int Waves = 24;
        private const int CosineSteps = 4096;
        private const float ShortestWaves = 9f;
        private const float EdgeSoftness = 0.28f;
        private const int Sharpness = 8;
        private static readonly int[] s_seeds = { 5, 11 };
        private static Task<Color32[][]> s_pictures;
        private static Texture2D[] s_textures;

        public static void Prepare() => s_pictures = s_pictures ?? Task.Run(MakePictures);

        /// <summary>Where the waves catch a little light outside the bright window.</summary>
        public static Texture2D SoftLight(int set) => Textures[set * (Levels.Length + 1)];

        public static Texture2D Sky(int set, int level) => Textures[(set * (Levels.Length + 1)) + 1 + level];

        private static Texture2D[] Textures
        {
            get
            {
                if (s_textures == null)
                {
                    Prepare();
                    s_textures = System.Array.ConvertAll(s_pictures.Result, MakeTexture);
                    s_pictures = null;
                }

                return s_textures;
            }
        }

        private static Texture2D MakeTexture(Color32[] picture)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = Sharpness,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(picture);
            texture.Apply(true, true);
            return texture;
        }

        private static Color32[][] MakePictures()
        {
            Color32[][] pictures = new Color32[Sets * (Levels.Length + 1)][];
            int next = 0;
            foreach (int seed in s_seeds)
            {
                float[] heights = MakeHeights(seed);
                pictures[next++] = Draw(heights, height => Mathf.Pow(Smooth(-0.3f, 2.2f, height), 1.3f));
                foreach (float level in Levels)
                {
                    pictures[next++] = Draw(heights, height => Smooth(level - EdgeSoftness, level + EdgeSoftness, height));
                }
            }

            return pictures;
        }

        /// <summary>White everywhere, and the wave is only in how clear it is.</summary>
        private static Color32[] Draw(float[] heights, System.Func<float, float> strengthOf)
        {
            return System.Array.ConvertAll(heights, height => new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * strengthOf(height))));
        }

        /// <summary>Waves in many directions. Each fits a whole number of times, so the edges match.</summary>
        private static float[] MakeHeights(int seed)
        {
            System.Random random = new System.Random(seed);
            float[] cosines = new float[CosineSteps];
            for (int i = 0; i < CosineSteps; i++)
            {
                cosines[i] = Mathf.Cos(2f * Mathf.PI * i / CosineSteps);
            }

            float[] heights = new float[Size * Size];
            for (int wave = 0; wave < Waves; wave++)
            {
                float repeats = Mathf.Lerp(1f, ShortestWaves, Mathf.Pow(wave / (Waves - 1f), 1.3f));
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                int across = Mathf.RoundToInt(repeats * Mathf.Cos(angle));
                int along = Mathf.RoundToInt(repeats * Mathf.Sin(angle));
                AddWave(heights, cosines, across == 0 && along == 0 ? 1 : across, along, random.Next(CosineSteps));
            }

            MakeAverageOne(heights);
            return heights;
        }

        private static void AddWave(float[] heights, float[] cosines, int across, int along, int start)
        {
            float height = Mathf.Pow((across * across) + (along * along), -0.275f);
            const int step = CosineSteps / Size;
            for (int i = 0; i < heights.Length; i++)
            {
                int phase = start + (step * ((across * (i % Size)) + (along * (i / Size))));
                heights[i] += height * cosines[phase & (CosineSteps - 1)];
            }
        }

        private static void MakeAverageOne(float[] heights)
        {
            float sum = 0f;
            foreach (float height in heights)
            {
                sum += height * height;
            }

            float average = Mathf.Sqrt(sum / heights.Length);
            for (int i = 0; i < heights.Length; i++)
            {
                heights[i] /= average;
            }
        }

        private static float Smooth(float from, float to, float value) => WaterLight.Smooth(from, to, value);
    }
}
