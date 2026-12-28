using System.Collections.Generic;
using UnityEngine;

namespace Triad.Game
{
    public enum SurfaceKind
    {
        WallPanel = 0,
        Concrete = 1,
        FloorTile = 2,
        Grating = 3,
        CeilingPanel = 4,
        BrushedMetal = 5,
        Hazard = 6
    }

    /// <summary>
    /// Industrial surfaces generated in code: a tileable colour map and a matching normal
    /// map per kind. Replace with real textures whenever they exist.
    /// </summary>
    public static class TextureFactory
    {
        private const int Size = 256;
        private static readonly Dictionary<int, Texture2D> Colors = new Dictionary<int, Texture2D>();
        private static readonly Dictionary<int, Texture2D> Normals = new Dictionary<int, Texture2D>();

        public static Texture2D ColorMap(SurfaceKind kind)
        {
            Ensure(kind);
            return Colors[(int)kind];
        }

        public static Texture2D NormalMap(SurfaceKind kind)
        {
            Ensure(kind);
            return Normals[(int)kind];
        }

        /// <summary>A soft round blob for steam, and a dark-edged frame for the HUD vignette.</summary>
        public static Texture2D Radial(string name, float innerAlpha, float outerAlpha, float curve)
        {
            const int RadialSize = 128;
            Color[] pixels = new Color[RadialSize * RadialSize];
            for (int y = 0; y < RadialSize; y++)
            {
                for (int x = 0; x < RadialSize; x++)
                {
                    float dx = (x + 0.5f) / RadialSize * 2f - 1f;
                    float dy = (y + 0.5f) / RadialSize * 2f - 1f;
                    float edge = Mathf.Pow(Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy)), curve);
                    pixels[y * RadialSize + x] = new Color(1f, 1f, 1f, Mathf.Lerp(innerAlpha, outerAlpha, edge));
                }
            }

            return Finish(name, RadialSize, RadialSize, pixels, false, false);
        }

        public static Texture2D Finish(string name, int width, int height, Color[] pixels, bool linear, bool repeat)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true, linear);
            texture.name = name;
            texture.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            texture.anisoLevel = 4;
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static void Ensure(SurfaceKind kind)
        {
            int key = (int)kind;
            if (Colors.TryGetValue(key, out Texture2D existing) && existing != null)
            {
                return;
            }

            float[] height = new float[Size * Size];
            Color[] color = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int index = y * Size + x;
                    float shade = Sample(kind, x, y, out float level);
                    height[index] = level;
                    color[index] = kind == SurfaceKind.Hazard ? HazardColor(x, y, shade) : new Color(shade, shade, shade, 1f);
                }
            }

            Colors[key] = Finish("TRIAD " + kind.ToString(), Size, Size, color, false, true);
            Normals[key] = Finish("TRIAD " + kind.ToString() + " Normal", Size, Size, ToNormals(height), true, true);
        }

        /// <summary>Returns brightness, and height through the out parameter.</summary>
        private static float Sample(SurfaceKind kind, int x, int y, out float level)
        {
            float grime = Noise(x, y, 4, 11) * 0.5f + Noise(x, y, 16, 23) * 0.3f + Noise(x, y, 64, 37) * 0.2f;
            float grain = Noise(x, y, 128, 53);
            level = grain * 0.04f;
            switch (kind)
            {
                case SurfaceKind.WallPanel:
                {
                    // Two panels across, one seam at mid height, a bolt in every corner.
                    float seam = Mathf.Min(EdgeDistance(x, 128), EdgeDistance(y, 256));
                    float groove = Mathf.Clamp01(seam / 3f);
                    float bolt = Bolt(x % 128, y, 12, 12) + Bolt(x % 128, y, 116, 12) + Bolt(x % 128, y, 12, 244) + Bolt(x % 128, y, 116, 244);
                    float streak = Noise(x, y / 8, 32, 71) * Mathf.Clamp01(1f - y / 200f);
                    level += groove * 0.5f + bolt * 0.35f;
                    return (0.62f + grime * 0.3f - streak * 0.16f) * Mathf.Lerp(0.35f, 1f, groove) + bolt * 0.08f;
                }

                case SurfaceKind.FloorTile:
                {
                    float seam = Mathf.Min(EdgeDistance(x, 128), EdgeDistance(y, 128));
                    float groove = Mathf.Clamp01(seam / 2.5f);
                    float scuff = Noise(x, y, 8, 91) > 0.68f ? 0.12f : 0f;
                    level += groove * 0.3f;
                    return (0.58f + grime * 0.38f - scuff) * Mathf.Lerp(0.4f, 1f, groove);
                }

                case SurfaceKind.Grating:
                {
                    int cellX = x % 32;
                    int cellY = y % 16;
                    bool hole = cellX > 5 && cellY > 4;
                    level += hole ? 0f : 0.8f;
                    return hole ? 0.12f : 0.55f + grime * 0.35f;
                }

                case SurfaceKind.CeilingPanel:
                {
                    float seam = Mathf.Min(EdgeDistance(x, 128), EdgeDistance(y, 256));
                    float groove = Mathf.Clamp01(seam / 3f);
                    bool slot = y % 64 > 24 && y % 64 < 34 && x % 128 > 24 && x % 128 < 104;
                    level += groove * 0.4f - (slot ? 0.3f : 0f);
                    return (slot ? 0.2f : 0.55f + grime * 0.25f) * Mathf.Lerp(0.4f, 1f, groove);
                }

                case SurfaceKind.BrushedMetal:
                {
                    float brushed = Noise(x / 16, y, 128, 101);
                    level += brushed * 0.02f;
                    return 0.7f + brushed * 0.06f + grime * 0.18f;
                }

                case SurfaceKind.Hazard:
                    return 0.6f + grime * 0.45f;

                default:
                {
                    float crack = Mathf.Abs(Noise(x, y, 8, 131) - 0.5f);
                    bool damaged = Noise(x, y, 4, 151) > 0.66f;
                    float dark = damaged && crack < 0.01f ? 0.5f : 1f;
                    level += grime * 0.35f + (dark < 1f ? -0.12f : 0f);
                    return (0.48f + grime * 0.48f) * dark;
                }
            }
        }

        private static Color HazardColor(int x, int y, float shade)
        {
            bool yellow = (x + y) % 64 < 32;
            return yellow ? new Color(0.85f * shade, 0.6f * shade, 0.08f * shade, 1f) : new Color(0.07f * shade, 0.07f * shade, 0.07f * shade, 1f);
        }

        private static Color[] ToNormals(float[] height)
        {
            const float Strength = 2.4f;
            Color[] normals = new Color[height.Length];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float left = height[y * Size + (x + Size - 1) % Size];
                    float right = height[y * Size + (x + 1) % Size];
                    float down = height[(y + Size - 1) % Size * Size + x];
                    float up = height[(y + 1) % Size * Size + x];
                    Vector3 normal = new Vector3((left - right) * Strength, (down - up) * Strength, 1f).normalized;
                    normals[y * Size + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }
            }

            return normals;
        }

        /// <summary>Distance in pixels to the nearest multiple of the period.</summary>
        private static float EdgeDistance(int value, int period)
        {
            int inside = value % period;
            return Mathf.Min((float)inside, (float)(period - inside));
        }

        private static float Bolt(int x, int y, int centerX, int centerY)
        {
            float dx = x - centerX;
            float dy = y - centerY;
            return Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 5f);
        }

        /// <summary>Smooth value noise that repeats exactly at the texture edge.</summary>
        private static float Noise(int x, int y, int cells, int seed)
        {
            float px = x * (float)cells / Size;
            float py = y * (float)cells / Size;
            int x0 = Mathf.FloorToInt(px);
            int y0 = Mathf.FloorToInt(py);
            float fx = px - x0;
            float fy = py - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float bottom = Mathf.Lerp(Hash(x0 % cells, y0 % cells, seed), Hash((x0 + 1) % cells, y0 % cells, seed), fx);
            float top = Mathf.Lerp(Hash(x0 % cells, (y0 + 1) % cells, seed), Hash((x0 + 1) % cells, (y0 + 1) % cells, seed), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        private static float Hash(int x, int y, int seed)
        {
            // Small moduli keep every product well inside the range of an int.
            int value = (x * 127 + y * 311 + seed * 17) % 9973;
            value = value * value % 9973;
            value = (value * 57 + x * 13 + y * 7) % 9973;
            return value / 9972f;
        }
    }
}
