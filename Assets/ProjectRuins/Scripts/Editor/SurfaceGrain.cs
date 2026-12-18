using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectRuins.Editor
{
    // One seamless, linear data texture. At the asphalt scale a texel is 1.25 mm.
    public static class SurfaceGrain
    {
        public const string Path = "Assets/ProjectRuins/Shaders/Resources/RuinsSurface.png";
        public const int Size = 1024;

        // Wrap the integer lattice before hashing so every octave has the same period.
        private static float Sample(int x, int y, int period, uint salt)
        {
            unchecked
            {
                uint h = (uint)(x & (period - 1)) + (uint)(y & (period - 1)) * 65537u + salt;
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return (h ^ (h >> 16)) / (float)uint.MaxValue;
            }
        }

        private static float Noise(float u, float v, int period)
        {
            float x = u * period, y = v * period;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float a = Mathf.SmoothStep(0, 1, x - ix), b = Mathf.SmoothStep(0, 1, y - iy);
            float At(int i, int j) => Sample(i, j, period, (uint)period * 307u);
            return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), a),
                Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), a), b);
        }

        // R aggregate relief, G cement relief, B mineral tone, A deposition mask.
        public static Color32 Grain(float u, float v)
        {
            float dust = Noise(u, v, Size) - .5f;
            float sand = Noise(u, v, 512) - .5f;
            float coarse = Noise(u, v, 256) - .5f;
            float field = .28f * Noise(u, v, 4) + .27f * Noise(u, v, 16) +
                .23f * Noise(u, v, 64) + .22f * Noise(u, v, 128);
            const int cells = 128;
            float x = u * cells + sand * .16f, y = v * cells + coarse * .23f;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float first = 8, second = 8, tone = 0, voidSize = 0;
            for (int j = iy - 1; j <= iy + 1; j++)
            for (int i = ix - 1; i <= ix + 1; i++)
            {
                float dx = i + .08f + .84f * Sample(i, j, cells, 17) - x;
                float dy = j + .08f + .84f * Sample(i, j, cells, 31) - y;
                float d = dx * dx + dy * dy;
                second = Mathf.Min(second, Mathf.Max(first, d));
                if (d >= first) continue;
                first = d;
                tone = Sample(i, j, cells, 71);
                voidSize = Sample(i, j, cells, 113);
            }
            float chip = Mathf.SmoothStep(0, 1, (Mathf.Sqrt(second) - Mathf.Sqrt(first)) * 4.7f);
            float pore = Mathf.Clamp01((voidSize - .88f) * 12) *
                Mathf.SmoothStep(0, 1, (.25f - Mathf.Sqrt(first)) * 7);
            float stone = .24f + chip * (.26f + tone * .39f) + .17f * sand + .21f * dust;
            float cement = .52f + coarse * .16f + sand * .13f + dust * .20f - .48f * pore;
            return new Color(stone, cement, .16f + chip * (.18f + .61f * tone) + .17f * dust,
                .5f + (field - .5f) * 1.46f + .18f * coarse + .16f * dust);
        }

        [MenuItem("Tools/Project Ruins/Rebuild Surface Grain")]
        public static void Bake()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
            try
            {
                var pixels = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = Grain((x + .5f) / Size, (y + .5f) / Size);
                texture.SetPixels32(pixels);
                texture.Apply(false);
                File.WriteAllBytes(Path, texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }

            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = Size;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }
    }
}
