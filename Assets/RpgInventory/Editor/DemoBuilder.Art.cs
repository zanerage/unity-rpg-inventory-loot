using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RpgInventory.EditorTools
{
    public static partial class DemoBuilder
    {
        #region Types

        private sealed class ArtSet
        {
            public Material Floor;
            public Material Wall;
            public Material WallTrim;
            public Material Wood;
            public Material DarkWood;
            public Material Iron;
            public Material Steel;
            public Material Gold;
            public Material Ember;
            public Material Rug;
            public Material RugTrim;
            public Material PlayerBody;
            public Material PlayerSkin;
            public Material Leather;
            public Material StashBlue;
            public Material Cloth;
            public Material PotionGlass;
            public Material GoblinSkin;
            public Material GoblinSack;
            public Material GoblinEye;
            public Material ItemBody;
            public Material Beam;
        }

        #endregion

        #region Constants

        private const string TextureFolder = Root + "/Art/Textures";
        private const string MaterialFolder = Root + "/Art/Materials";
        private const int TextureSize = 256;

        #endregion

        #region Art

        private static ArtSet BuildArt()
        {
            EnsureFolder(TextureFolder);
            EnsureFolder(MaterialFolder);

            Texture2D tiles = CreateTexture("Flagstones", FlagstonePixel, false);
            Texture2D beam = CreateTexture("Beam", BeamPixel, true);

            ArtSet art = new ArtSet
            {
                Floor = Lit("Floor", Color.white, 0.18f, Color.black),
                Wall = Lit("Wall", new Color(0.27f, 0.26f, 0.3f), 0.15f, Color.black),
                WallTrim = Lit("WallTrim", new Color(0.2f, 0.2f, 0.24f), 0.2f, Color.black),
                Wood = Lit("Wood", new Color(0.46f, 0.3f, 0.17f), 0.2f, Color.black),
                DarkWood = Lit("DarkWood", new Color(0.26f, 0.17f, 0.1f), 0.25f, Color.black),
                Iron = Lit("Iron", new Color(0.2f, 0.2f, 0.24f), 0.55f, Color.black),
                Steel = Lit("Steel", new Color(0.62f, 0.65f, 0.72f), 0.75f, Color.black),
                Gold = Lit("Gold", new Color(0.95f, 0.72f, 0.25f), 0.8f, new Color(0.9f, 0.6f, 0.15f) * 0.35f),
                Ember = Lit("Ember", new Color(1f, 0.55f, 0.2f), 0.2f, new Color(1f, 0.45f, 0.12f) * 4f),
                Rug = Lit("Rug", new Color(0.42f, 0.13f, 0.14f), 0.05f, Color.black),
                RugTrim = Lit("RugTrim", new Color(0.7f, 0.55f, 0.25f), 0.1f, Color.black),
                PlayerBody = Lit("PlayerBody", new Color(0.22f, 0.4f, 0.8f), 0.4f, Color.black),
                PlayerSkin = Lit("PlayerSkin", new Color(0.87f, 0.68f, 0.54f), 0.3f, Color.black),
                Leather = Lit("Leather", new Color(0.45f, 0.29f, 0.17f), 0.25f, Color.black),
                StashBlue = Lit("StashBlue", new Color(0.2f, 0.36f, 0.62f), 0.45f, Color.black),
                Cloth = Lit("Cloth", new Color(0.3f, 0.52f, 0.34f), 0.1f, Color.black),
                PotionGlass = Lit("PotionGlass", new Color(0.86f, 0.2f, 0.24f), 0.85f, new Color(0.9f, 0.15f, 0.2f) * 1.2f),
                GoblinSkin = Lit("GoblinSkin", new Color(0.42f, 0.62f, 0.26f), 0.3f, Color.black),
                GoblinSack = Lit("GoblinSack", new Color(0.56f, 0.42f, 0.24f), 0.1f, Color.black),
                GoblinEye = Lit("GoblinEye", new Color(1f, 0.9f, 0.3f), 0.5f, new Color(1f, 0.85f, 0.2f) * 2.5f),
                ItemBody = Lit("ItemBody", Color.white, 0.55f, Color.black),
                Beam = Transparent("Beam", "Universal Render Pipeline/Unlit", beam, true)
            };

            art.Floor.SetTexture("_BaseMap", tiles);
            art.Floor.SetTextureScale("_BaseMap", new Vector2(14f, 10f));
            EditorUtility.SetDirty(art.Floor);
            return art;
        }

        private static Material Lit(string name, Color color, float smoothness, Color emission)
        {
            Material material = LoadOrCreateMaterial(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);

            if (emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", emission);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Transparent(string name, string shaderName, Texture2D texture, bool additive)
        {
            Material material = LoadOrCreateMaterial(name, shaderName);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateMaterial(string name, string shaderName)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            return material;
        }

        #endregion

        #region Textures

        private static Texture2D CreateTexture(string name, Func<float, float, Color> pixel, bool isSprite)
        {
            string path = $"{TextureFolder}/{name}.png";
            Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TextureSize * TextureSize];

            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float u = (x + 0.5f) / TextureSize;
                    float v = (y + 0.5f) / TextureSize;
                    pixels[y * TextureSize + x] = pixel(u, v);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = isSprite;
            importer.wrapMode = isSprite ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = isSprite ? 1 : 8;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color FlagstonePixel(float u, float v)
        {
            float row = Mathf.Floor(v * 2f);
            float shifted = u + row * 0.5f;
            float cellU = Mathf.Repeat(shifted, 1f);
            float cellV = Mathf.Repeat(v * 2f, 1f);
            float edge = Mathf.Min(Mathf.Min(cellU, 1f - cellU), Mathf.Min(cellV, 1f - cellV) * 0.5f);
            float seam = 1f - Smooth(0.01f, 0.03f, edge);
            float tint = Mathf.PerlinNoise(Mathf.Floor(shifted) * 3.7f + 0.3f, row * 5.1f + 0.7f) * 0.05f;
            float grain = Mathf.PerlinNoise(u * 22f, v * 22f) * 0.035f;
            Color stone = new Color(0.27f + tint + grain, 0.265f + tint + grain, 0.29f + tint + grain, 1f);
            Color gap = new Color(0.11f, 0.11f, 0.13f, 1f);
            return Color.Lerp(stone, gap, seam);
        }

        private static Color BeamPixel(float u, float v)
        {
            float fade = Mathf.Pow(Mathf.Clamp01(1f - v), 1.4f);
            float foot = 1f + (1f - Smooth(0f, 0.12f, v)) * 0.8f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(fade * foot * 0.55f));
        }

        private static float Smooth(float edgeMin, float edgeMax, float value)
        {
            float t = Mathf.Clamp01((value - edgeMin) / (edgeMax - edgeMin));
            return t * t * (3f - 2f * t);
        }

        #endregion
    }
}
