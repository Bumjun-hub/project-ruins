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

        public static void Avenue(BlockMesh m, float start, float end, float origin = 0)
        {
            float mid = (start + end) * .5f;
            float crossing = 72 - origin;
            bool hasCrossing = crossing > start && crossing < end;
            m.Box(Asphalt, mid, -.1f, 0, end - start, .2f, 16);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                if (hasCrossing)
                {
                    float a = crossing - 1.45f, b = crossing + 1.45f;
                    m.RoadMarking(CenterLine, (start+a)/2, sign*.14f, a-start, .1f);
                    m.RoadMarking(CenterLine, (b+end)/2, sign*.14f, end-b, .1f);
                    m.RoadMarking(Stripe, crossing + sign*2.1f, sign*4, .31f, 7.2f);
                }
                else m.RoadMarking(CenterLine, mid, sign * .14f, end - start, .1f);
                m.RoadMarking(Stripe, mid, sign * 7.66f, end - start, .11f);
                for (float x = start + 1.3f; x < end - 1; x += 5)
                {
                    if (hasCrossing && Mathf.Abs(x-crossing) < 3.6f) continue;
                    m.RoadMarking(Stripe, x, sign * 4, 2.6f, .13f);
                }
                // Positions belong to the avenue, even when the north approach is split at a region boundary.
                for (float x = 50; x <= 80; x += 10)
                    if (x >= start + origin && x < end + origin)
                        StreetGeometry.Drain(m, x - origin, sign);
            }
            if (hasCrossing)
                for (int i = -7; i <= 7; i++)
                    m.RoadMarking(Stripe, crossing, i, 2.7f, .52f);
        }

        public static GameObject Build(Transform parent, Site site, int slot, Material[] palette, List<Mesh> owned, List<GameObject> northInfill)
        {
            var m = new BlockMesh();
            BlockMesh infill = null;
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
                if (site.Turn is 0 or 3) infill = new BlockMesh();
                Blocks(m, site.Variant, site.Turn, infill);
                ServiceYard(m, site.Variant);
                for (int direction = 0; direction < 2; direction++)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float along = 53 + i * 13;
                        float x = direction == 0 ? along : 8.62f;
                        float z = direction == 0 ? 8.62f : along;
                        for (int side = -1; side <= 1; side += 2)
                            m.Box(Slate, x + side * (1-direction), h+.44f, z + side * direction, .075f,.88f,.075f);
                        for (int k = 0; k < 2; k++)
                            m.Box(Slate, x, h+.48f+.37f*k, z, 2.04f,.064f,.064f, 90 * direction);
                    }
                    float px = direction == 0 ? 70 : 8.72f, pz = direction == 0 ? 8.72f : 70;
                    m.Box(Slate,px,h+1.85f,pz,.098f,3.7f,.098f);
                    m.Box(Shadow,px,h+3.45f,pz,.36f,.88f,.36f);
                }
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
            if (infill != null)
            {
                var towers = new GameObject("North skyline") { hideFlags = HideFlags.DontSave };
                towers.transform.SetParent(go.transform, false);
                var skyline = infill.Finish(towers.name, palette, slot, out var paints);
                skyline.UploadMeshData(true);
                owned.Add(skyline);
                towers.AddComponent<MeshFilter>().sharedMesh = skyline;
                towers.AddComponent<MeshRenderer>().sharedMaterials = paints;
                northInfill.Add(towers);
            }
            return go;
        }

        private static void ServiceYard(BlockMesh m, int variant)
        {
            // The L-shaped setback behind the apartments stays open to the camera.
            const float h = IntersectionPlan.CurbHeight;
            for (int row = 0; row < 2; row++)
            {
                float z = 54 + row * 11;
                for (int i = 0; i <= 11; i++)
                {
                    float x = 35 + i * 2.64f;
                    m.Box(Cloud,x,h+.005f,z,.082f,.01f,5);
                    if (i == 11) break;
                    m.Box(Grate,x+1.32f,h+.082f,z+(row==0 ? -1.8f : 1.8f),1.66f,.164f,.19f);
                }
                m.Box(Slate,49,h+.24f,z+(row==0 ? -3 : 3),31,.48f,.23f);
            }
            float start = 49 + variant % 4;
            m.Box(Grate,start+3.3f,h+.14f,41,10,.28f,4.8f);
            for (int i = 0; i < 3; i++)
            {
                float x = start+i*3.3f;
                m.Box(Slate,x,h+1.24f,41,2.78f,1.92f,3.6f);
                m.Box(Shadow,x,h+2.22f,41,2.38f,.08f,3.05f);
                for (int j = 0; j < 5; j++)
                    m.Box(Grate,x,h+2.28f,39.8f+j*.6f,2.41f,.065f,.078f);
            }
        }

        private static void Blocks(BlockMesh background, int variant, int turn, BlockMesh infill)
        {
            var rng = new System.Random(variant);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());
            for (int i = 0; i < 6; i++)
            for (int j = 0; j < 6; j++)
            {
                if (i < 2 && j < 2) continue;
                // Leave open courtyards behind the corner lots for the apartment camera.
                if (i is 1 or 2 && j is 1 or 2) continue;
                // Keep the original random stream and hide only towers on the eight lots.
                bool north = (turn == 0 && i == 0 && j < 5) || (turn == 3 && j == 0 && i < 5);
                var m = north ? infill : background;
                int ring = Mathf.Max(i, j);
                float x = i == 5 ? 116 : 22 + i * 19 + Range(-1, 1);
                float z = j == 5 ? 116 : 22 + j * 19 + Range(-1, 1);
                float w = Range(10.5f, 15.2f), d = Range(11, 15.1f);
                int levels = ring == 5 ? rng.Next(6,16) : rng.Next(3, ring == 2 ? 7 : 10);
                int style = rng.Next(4);
                float height = 3.2f * levels;
                float sign = rng.Next(2) == 0 ? -1 : 1;
                if (style == 0 || ring == 5)
                {
                    // Recess the upper floors on terraces. Keep the floor lines continuous.
                    float baseHeight = Mathf.Floor(levels * .55f) * 3.2f;
                    m.Box(District,x,baseHeight/2,z,w,baseHeight,d);
                    m.Box(District,x,baseHeight,z,w+.34f,.23f,d+.34f);
                    x += sign * w * .09f;
                    w *= .74f;
                    d *= .72f;
                    m.Box(District,x,(baseHeight+height)/2,z,w,height-baseHeight,d);
                }
                else
                {
                    m.Box(District,x,height/2,z,w,height,d);
                    m.Box(District,x,3.2f,z,w+.62f,.31f,d+.62f);
                    if (style == 1)
                        for (float y=6.4f; y<height-.5f; y+=3.2f)
                            m.Box(District,x,y,z,w+.32f,.14f,d+.32f);
                    if (style == 2)
                        for (int s=-1; s<=1; s+=2)
                        {
                            m.Box(District,x+s*w*.38f,height/2,z,.48f,height,d+.59f);
                            m.Box(District,x,height/2,z+s*d*.38f,w+.59f,height,.48f);
                        }
                }
                m.Box(District,x,height,z,w+.38f,.34f,d+.38f);
                m.Box(District,x+sign*w*.22f,height+1.31f,z,w*.28f,2.62f,d*.37f);
                if (ring == 5) continue;
                // Vents, ducts and lift shafts share the existing background materials.
                for (int unit=0; unit<=style; unit++)
                {
                    float u = x-sign*w*.25f, v = z-2.25f+1.5f*unit;
                    m.Box(Slate,u,height+.54f,v,1.81f,.76f,1.12f);
                    m.Box(Shadow,u,height+.95f,v,1.39f,.07f,.86f);
                    m.Box(Slate,u+sign*1.05f,height+.32f,v,.3f,.32f,1.51f);
                }
                if (style == 3)
                {
                    float y = height + 2.62f;
                    m.Box(Slate,x+sign*w*.22f,y+1.7f,z,.083f,3.4f,.083f);
                    for (int k=0; k<3; k++)
                        m.Box(Slate,x+sign*w*.22f,y+2+k*.48f,z,2.6f-k*.48f,.064f,.074f);
                }
            }
        }
    }
}
