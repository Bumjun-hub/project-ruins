using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    // Visual continuation only. Keep the playable meshes, site IDs and collision bounds unchanged.
    internal static class StreetHorizon
    {
        private const float Edge = IntersectionPlan.Radius;
        internal const float End = 124;

        public static void Avenue(BlockMesh m, float start, float end)
        {
            float mid = (start + end) * .5f;
            m.Box(Asphalt, mid, -.1f, 0, end - start, .2f, 16);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.Box(CenterLine, mid, .009f, sign * .14f, end - start, .018f, .1f);
                m.Box(Stripe, mid, .009f, sign * 7.66f, end - start, .018f, .11f);
                for (float x = start + 1.3f; x < end - 1; x += 5)
                    m.Box(Stripe, x, .009f, sign * 4, 2.6f, .018f, .13f);
            }
        }

        public static GameObject Build(Transform parent, Site site, int slot, Material[] palette, List<Mesh> owned)
        {
            var m = new BlockMesh();
            const float mid = (Edge + End) / 2;
            if (site.Kind == SiteKind.Road)
            {
                Avenue(m, Edge, End);
            }
            else
            {
                const float h = IntersectionPlan.CurbHeight;
                m.Box(Paving, mid, h / 2 - .05f, 26, End - Edge, h + .1f, 36);
                m.Box(Paving, 66, h / 2 - .05f, mid, End - 8, h + .1f, End - Edge);
                m.Box(Curb, mid, h, 8.14f, End - Edge, .024f, .28f);
                m.Box(Curb, 8.14f, h, mid, .28f, .024f, End - Edge);
                Blocks(m, site.Variant);
                for (int i = 0; i < 4; i++)
                {
                    float along = 49 + 12 * i;
                    m.DistantTree(site.Variant ^ (i * 31), new Vector3(along, h, 10.65f));
                    m.DistantTree(site.Variant ^ (i * 37 + 1), new Vector3(10.65f, h, along + 2));
                    m.Box(Slate, along + 5, 3.65f, 9, .13f, 7, .13f);
                    m.Box(Slate, along + 5, 7.12f, 8.52f, .22f, .16f, 1.18f);
                    m.Box(Slate, 9, 3.65f, along + 6, .13f, 7, .13f);
                    m.Box(Slate, 8.52f, 7.12f, along + 6, 1.18f, .16f, .22f);
                }
            }
            var go = new GameObject(site.Id + " - backdrop") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0, site.Turn * 90, 0);
            var mesh = m.Finish(go.name, palette, slot, out var materials);
            // Background blocks never participate in collision or the road seam.
            if (site.Kind != SiteKind.Road) mesh.UploadMeshData(true);
            owned.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return go;
        }

        private static void Blocks(BlockMesh m, int variant)
        {
            var rng = new System.Random(variant);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());
            for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                if (i < 2 && j < 2) continue;
                // Leave open courtyards behind the corner lots for the apartment camera.
                if (i is 1 or 2 && j is 1 or 2) continue;
                float x = 22 + i * 19 + Range(-1, 1);
                float z = 22 + j * 19 + Range(-1, 1);
                float w = Range(11, 16), d = Range(11, 16);
                float height = 3.2f * rng.Next(3, Mathf.Max(i, j) == 2 ? 6 : 10);
                m.Box(District, x, height / 2, z, w, height, d);
                m.Box(District, x, height, z, w + .46f, .42f, d + .46f);
                m.Box(District, x, 3.16f, z, w + .6f, .32f, d + .6f);
                if ((i + j + variant) % 3 == 0)
                    for (float y = 6.4f; y < height - .5f; y += 3.2f)
                        m.Box(District, x, y, z, w + .28f, .14f, d + .28f);
                m.Box(District, x + w * .18f, height + 1.23f, z, w * .34f, 2.46f, d * .43f);
            }
        }
    }
}
