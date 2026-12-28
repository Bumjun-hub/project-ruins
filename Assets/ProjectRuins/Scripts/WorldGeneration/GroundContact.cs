using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    // Bake soft local occlusion once per layout. Use only fixed anchors, shared by both LODs.
    internal static class GroundContact
    {
        private const int Size = 1024;
        private const float Density = Size / (IntersectionPlan.Radius * 2);

        public static Texture2D Bake(List<Site> sites)
        {
            var pixels = new byte[Size * Size];
            foreach (var site in sites)
            {
                if (site.Kind == SiteKind.Pavement)
                {
                    foreach (var item in CornerPlan.Fixtures(site))
                    {
                        bool solid = item.Kind == FixtureKind.Cabinet || item.Kind == FixtureKind.Bollard;
                        Stamp(item.X, item.Z, item.HalfX * .8f, item.HalfZ * .8f,
                            solid ? .28f : .34f, solid ? .62f : .31f);
                    }
                }
                else if (site.Floors > 0)
                    Stamp(site.X, site.Z, site.HalfX - .7f, site.HalfZ - .7f, 1.8f, .51f);
                else if (site.Kind == SiteKind.Car)
                {
                    bool alongX = site.Turn % 2 == 0;
                    Stamp(site.X, site.Z, alongX ? 1.79f : .64f, alongX ? .64f : 1.79f, .76f, .64f);
                    for (int axle = -1; axle <= 1; axle += 2)
                    for (int side = -1; side <= 1; side += 2)
                        Stamp(site.X + (alongX ? axle * 1.39f : side * .75f),
                            site.Z + (alongX ? side * .75f : axle * 1.39f), .13f, .13f, .31f, .91f);
                }
                else if (site.Kind is SiteKind.Signal or SiteKind.Lamp)
                    Stamp(site.X, site.Z, .16f, .16f, .43f, .65f);
                else if (site.Kind == SiteKind.Tree)
                    Stamp(site.X, site.Z, .65f, .65f, .54f, .39f);
                else if (site.Kind == SiteKind.Shelter)
                    Stamp(site.X, site.Z, site.HalfX - .38f, site.HalfZ - .38f, .88f, .36f);
            }
            var texture = new Texture2D(Size, Size, TextureFormat.R8, true, true)
            {
                name = "EP.01 Ground contact", wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave, filterMode = FilterMode.Trilinear
            };
            texture.SetPixelData(pixels, 0);
            texture.Apply(true, true);
            return texture;

            void Stamp(float x, float z, float halfX, float halfZ, float fade, float opacity)
            {
                float u = Size * .5f + x * Density - .5f, v = Size * .5f + z * Density - .5f;
                float w = (halfX + fade) * Density, h = (halfZ + fade) * Density;
                int left = Mathf.Max(0, Mathf.CeilToInt(u - w)), right = Mathf.Min(Size - 1, Mathf.FloorToInt(u + w));
                int bottom = Mathf.Max(0, Mathf.CeilToInt(v - h)), top = Mathf.Min(Size - 1, Mathf.FloorToInt(v + h));
                for (int j = bottom; j <= top; j++)
                for (int i = left; i <= right; i++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(i - u) / Density - halfX);
                    float dz = Mathf.Max(0, Mathf.Abs(j - v) / Density - halfZ);
                    float weight = Mathf.Max(0, 1 - Mathf.Sqrt(dx * dx + dz * dz) / fade);
                    byte value = (byte)(opacity * 255 * weight * weight);
                    int index = j * Size + i;
                    if (value > pixels[index]) pixels[index] = value;
                }
            }
        }
    }
}
