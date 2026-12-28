using System.Collections.Generic;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Signs and computer screens, drawn with a small built-in pixel font.</summary>
    public static class SignFactory
    {
        private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-.:/>";

        // Five columns per character, seven rows; each number is one row in binary.
        private static readonly int[] Rows =
        {
            14, 17, 17, 31, 17, 17, 17, 30, 17, 17, 30, 17, 17, 30, 14, 17, 16, 16, 16, 17, 14, 30, 17, 17, 17, 17, 17, 30,
            31, 16, 16, 30, 16, 16, 31, 31, 16, 16, 30, 16, 16, 16, 14, 17, 16, 23, 17, 17, 14, 17, 17, 17, 31, 17, 17, 17,
            14, 4, 4, 4, 4, 4, 14, 7, 2, 2, 2, 2, 18, 12, 17, 18, 20, 24, 20, 18, 17, 16, 16, 16, 16, 16, 16, 31,
            17, 27, 21, 21, 17, 17, 17, 17, 25, 21, 19, 17, 17, 17, 14, 17, 17, 17, 17, 17, 14, 30, 17, 17, 30, 16, 16, 16,
            14, 17, 17, 17, 21, 18, 13, 30, 17, 17, 30, 20, 18, 17, 15, 16, 16, 14, 1, 1, 30, 31, 4, 4, 4, 4, 4, 4,
            17, 17, 17, 17, 17, 17, 14, 17, 17, 17, 17, 17, 10, 4, 17, 17, 17, 21, 21, 27, 17, 17, 17, 10, 4, 10, 17, 17,
            17, 17, 10, 4, 4, 4, 4, 31, 1, 2, 4, 8, 16, 31, 14, 17, 19, 21, 25, 17, 14, 4, 12, 4, 4, 4, 4, 14,
            14, 17, 1, 6, 8, 16, 31, 30, 1, 1, 14, 1, 1, 30, 2, 6, 10, 18, 31, 2, 2, 31, 16, 30, 1, 1, 17, 14,
            6, 8, 16, 30, 17, 17, 14, 31, 1, 2, 4, 8, 8, 8, 14, 17, 17, 14, 17, 17, 14, 14, 17, 17, 15, 1, 2, 12,
            0, 0, 0, 31, 0, 0, 0, 0, 0, 0, 0, 0, 12, 12, 0, 12, 12, 0, 12, 12, 0, 1, 1, 2, 4, 8, 16, 16,
            8, 4, 2, 1, 2, 4, 8
        };

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>White-on-dark lettering inside a coloured frame.</summary>
        public static Texture2D Sign(string text, Color color)
        {
            string key = "sign " + text;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            const int Scale = 4;
            int width = (text.Length * 6 + 5) * Scale;
            int height = 13 * Scale;
            Color[] pixels = Blank(width, height, color * 0.1f);
            Frame(pixels, width, height, Scale, color);
            Write(pixels, width, height, text, 3 * Scale, 3 * Scale, Scale, Color.Lerp(color, Color.white, 0.55f));
            return Store(key, width, height, pixels);
        }

        /// <summary>Ratio of width to height for a sign with this text.</summary>
        public static float SignAspect(string text)
        {
            return (text.Length * 6 + 5) / 13f;
        }

        public static Texture2D Terminal(string title, Color color, int seed)
        {
            string key = "terminal " + title + seed;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            const int Width = 160;
            const int Height = 100;
            System.Random random = new System.Random(seed);
            Color[] pixels = Blank(Width, Height, color * 0.06f);
            Write(pixels, Width, Height, title, 6, 6, 2, color);
            FillRect(pixels, Width, Height, 6, 24, Width - 12, 2, color * 0.6f);
            for (int line = 0; line < 8; line++)
            {
                int x = 6;
                int y = 32 + line * 8;
                while (x < 90)
                {
                    int length = random.Next(4, 18);
                    FillRect(pixels, Width, Height, x, y, length, 3, color * (0.35f + 0.4f * (float)random.NextDouble()));
                    x += length + 4;
                }
            }

            for (int bar = 0; bar < 8; bar++)
            {
                int tall = random.Next(6, 56);
                FillRect(pixels, Width, Height, 104 + bar * 6, 92 - tall, 4, tall, color * 0.7f);
            }

            return Store(key, Width, Height, pixels);
        }

        /// <summary>A grainy security-camera picture of a corridor.</summary>
        public static Texture2D CameraFeed(int number)
        {
            string key = "feed " + number;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            const int Width = 128;
            const int Height = 80;
            System.Random random = new System.Random(number * 31 + 5);
            Color tint = new Color(0.55f, 0.75f, 1f);
            Color[] pixels = new Color[Width * Height];
            int vanishX = random.Next(44, 84);
            int vanishY = random.Next(30, 46);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float dx = Mathf.Abs(x - vanishX) / 64f;
                    float dy = Mathf.Abs(y - vanishY) / 40f;
                    float depth = Mathf.Max(dx, dy);
                    float ring = Mathf.Repeat(0.6f / Mathf.Max(0.04f, depth), 1f) < 0.12f ? 0.55f : 1f;
                    float side = dy > dx ? (y > vanishY ? 0.75f : 0.45f) : 0.6f;
                    float light = (0.08f + depth * side * 0.55f) * ring + 0.1f * (float)random.NextDouble();
                    float scan = y % 3 == 0 ? 0.7f : 1f;
                    pixels[(Height - 1 - y) * Width + x] = tint * (light * scan);
                }
            }

            Write(pixels, Width, Height, "CAM " + number.ToString("00"), 5, 5, 1, Color.white);
            return Store(key, Width, Height, pixels);
        }

        private static Texture2D Store(string key, int width, int height, Color[] pixels)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i].a = 1f;
            }

            Texture2D texture = TextureFactory.Finish(key, width, height, pixels, false, false);
            Cache[key] = texture;
            return texture;
        }

        private static Color[] Blank(int width, int height, Color color)
        {
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            return pixels;
        }

        private static void Frame(Color[] pixels, int width, int height, int thickness, Color color)
        {
            FillRect(pixels, width, height, 0, 0, width, thickness, color);
            FillRect(pixels, width, height, 0, height - thickness, width, thickness, color);
            FillRect(pixels, width, height, 0, 0, thickness, height, color);
            FillRect(pixels, width, height, width - thickness, 0, thickness, height, color);
        }

        private static void Write(Color[] pixels, int width, int height, string text, int left, int top, int scale, Color color)
        {
            for (int i = 0; i < text.Length; i++)
            {
                int letter = Letters.IndexOf(text[i]);
                if (letter < 0)
                {
                    continue;
                }

                for (int row = 0; row < 7; row++)
                {
                    int bits = Rows[letter * 7 + row];
                    for (int column = 0; column < 5; column++)
                    {
                        if ((bits & (16 >> column)) != 0)
                        {
                            FillRect(pixels, width, height, left + (i * 6 + column) * scale, top + row * scale, scale, scale, color);
                        }
                    }
                }
            }
        }

        /// <summary>Coordinates count from the top left; textures store rows bottom first.</summary>
        private static void FillRect(Color[] pixels, int width, int height, int left, int top, int rectWidth, int rectHeight, Color color)
        {
            for (int y = Mathf.Max(0, top); y < Mathf.Min(height, top + rectHeight); y++)
            {
                for (int x = Mathf.Max(0, left); x < Mathf.Min(width, left + rectWidth); x++)
                {
                    pixels[(height - 1 - y) * width + x] = color;
                }
            }
        }
    }
}
