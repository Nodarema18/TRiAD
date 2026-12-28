using System.Collections.Generic;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Shared materials, cached so identical surfaces batch together. The bases are assets
    /// in Resources so their shader variants are included in Windows builds.
    /// </summary>
    public static class MaterialLibrary
    {
        public const string SurfaceName = "TriadSurface";
        public const string GlowName = "TriadGlow";
        public const string TexturedName = "TriadTextured";

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        /// <summary>Plain painted or fabric surface.</summary>
        public static Material Surface(Color color)
        {
            return Surface(color, 0.25f);
        }

        public static Material Surface(Color color, float smoothness)
        {
            string key = "surface " + KeyOf(color) + Mathf.RoundToInt(smoothness * 100f);
            if (TryCached(key, out Material cached))
            {
                return cached;
            }

            Material material = Create(SurfaceName, key, color);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        public static Material Glow(Color color)
        {
            string key = "glow " + KeyOf(color);
            if (TryCached(key, out Material cached))
            {
                return cached;
            }

            Material material = Create(GlowName, key, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.6f);
            return material;
        }

        /// <summary>A generated industrial surface with a normal map, tinted.</summary>
        public static Material Textured(SurfaceKind kind, Color tint, float smoothness, float metallic)
        {
            string key = "textured " + kind.ToString() + KeyOf(tint) + Mathf.RoundToInt(smoothness * 100f);
            if (TryCached(key, out Material cached))
            {
                return cached;
            }

            Material material = Create(TexturedName, key, tint);
            material.mainTexture = TextureFactory.ColorMap(kind);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_BumpMap", TextureFactory.NormalMap(kind));
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            return material;
        }

        /// <summary>A lit picture: signs, terminals, camera feeds.</summary>
        public static Material Screen(Texture2D picture, float brightness)
        {
            string key = "screen " + picture.name;
            if (TryCached(key, out Material cached))
            {
                return cached;
            }

            Material material = Create(GlowName, key, Color.black);
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", picture);
            material.SetColor("_EmissionColor", Color.white * brightness);
            return material;
        }

        /// <summary>Unlit see-through material, for glass and steam.</summary>
        public static Material Transparent(string name, Color color, Texture2D picture)
        {
            string key = "transparent " + name;
            if (TryCached(key, out Material cached))
            {
                return cached;
            }

            Material material = new Material(Shader.Find("Sprites/Default"));
            material.name = key;
            material.color = color;
            if (picture != null)
            {
                material.mainTexture = picture;
            }

            Cache[key] = material;
            return material;
        }

        public static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Standard");
            return shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit");
        }

        private static Material Create(string baseName, string key, Color color)
        {
            Material asset = Resources.Load<Material>(baseName);
            Material material = asset != null ? new Material(asset) : new Material(FindLitShader());
            material.name = key;
            material.color = color;
            Cache[key] = material;
            return material;
        }

        private static bool TryCached(string key, out Material material)
        {
            return Cache.TryGetValue(key, out material) && material != null;
        }

        private static string KeyOf(Color color)
        {
            return ColorUtility.ToHtmlStringRGB(color) + " ";
        }
    }
}
