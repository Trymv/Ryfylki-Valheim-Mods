using System;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Copies an icon of the game and draws a small sign on it, so the new choices can be told apart.</summary>
    internal static class HoeIcons
    {
        private const int Size = 64;
        private const int SignSize = 26;
        private const int Margin = 3;

        public static Sprite Create(Sprite original, HoeToolKind kind)
        {
            try
            {
                Texture2D texture = CopyOf(original);
                DrawSign(texture, kind);
                texture.Apply();
                return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
            }
            catch (UnityException exception)
            {
                BuildingToolsPlugin.Log.LogWarning($"Could not make an icon for {kind}: {exception.Message}");
                return original;
            }
        }

        /// <summary>The game's textures cannot be read directly, so the graphics card draws a copy.</summary>
        private static Texture2D CopyOf(Sprite original)
        {
            Texture source = original.texture;
            Rect area = original.textureRect;
            RenderTexture target = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Vector2 scale = new Vector2(area.width / source.width, area.height / source.height);
            Vector2 offset = new Vector2(area.x / source.width, area.y / source.height);
            Graphics.Blit(source, target, scale, offset);
            RenderTexture.active = target;
            Texture2D copy = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "RyfylkiBuildingTools_Icon" };
            copy.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return copy;
        }

        private static void DrawSign(Texture2D texture, HoeToolKind kind)
        {
            for (int y = 0; y < SignSize; y++)
            {
                for (int x = 0; x < SignSize; x++)
                {
                    float across = Mathf.Abs(((x + 0.5f) / SignSize) - 0.5f) * 2f;
                    float up = (y + 0.5f) / SignSize;
                    Color color = IsInSign(kind, across, up) ? ColorOf(kind) : new Color(0f, 0f, 0f, 0.75f);
                    texture.SetPixel(Size - Margin - SignSize + x, Margin + y, color);
                }
            }
        }

        private static bool IsInSign(HoeToolKind kind, float across, float up)
        {
            switch (kind)
            {
                case HoeToolKind.FlattenWithStone:
                    return IsInArrow(across, up);
                case HoeToolKind.FlattenByDigging:
                    return IsInArrow(across, 1f - up);
                case HoeToolKind.FillToWalls:
                    return IsInFilledTrough(across, up);
                case HoeToolKind.KeepRoad:
                    return IsInPaving(across, up);
                default:
                    return across < 0.8f && Math.Abs(up - 0.5f) < 0.12f;
            }
        }

        private static bool IsInFilledTrough(float across, float up)
        {
            bool isWall = across > 0.7f && across < 0.9f && up > 0.1f && up < 0.9f;
            return isWall || (across < 0.6f && up > 0.1f && up < 0.6f);
        }

        /// <summary>Four paving stones.</summary>
        private static bool IsInPaving(float across, float up)
        {
            float fromMiddle = Mathf.Abs(up - 0.5f) * 2f;
            return across > 0.12f && across < 0.85f && fromMiddle > 0.12f && fromMiddle < 0.85f;
        }

        private static bool IsInArrow(float across, float up)
        {
            bool isInHead = up > 0.5f && up < 0.92f && across < (0.92f - up) * 1.9f;
            bool isInShaft = up > 0.1f && up <= 0.5f && across < 0.25f;
            return isInHead || isInShaft;
        }

        private static Color ColorOf(HoeToolKind kind)
        {
            switch (kind)
            {
                case HoeToolKind.FlattenWithStone:
                    return new Color(0.5f, 1f, 0.5f);
                case HoeToolKind.FlattenByDigging:
                    return new Color(1f, 0.65f, 0.3f);
                case HoeToolKind.FillToWalls:
                    return new Color(0.55f, 0.8f, 1f);
                case HoeToolKind.KeepRoad:
                    return new Color(0.75f, 0.75f, 0.8f);
                default:
                    return Color.white;
            }
        }
    }
}
