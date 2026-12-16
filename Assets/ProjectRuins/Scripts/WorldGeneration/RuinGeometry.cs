using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class RuinGeometry
    {
        public static void Opening(BlockMesh mesh, Quaternion rotation, float edge, float x, float y,
            float width, float height, bool stripped)
        {
            float yaw = rotation.eulerAngles.y;
            void Panel(Paint paint, float dx, float dy, float w, float h, float depth, float offset, float angle = 0)
            {
                Vector3 p = rotation * new Vector3(x + dx, y + dy, -edge - offset);
                mesh.Box(paint, p.x, p.y, p.z, w, h, depth, yaw, angle);
            }

            if (stripped)
            {
                // A missing facade panel exposes the bay between two floor slabs.
                Panel(Interior, 0, -.06f, width * 1.38f, 2.92f, .045f, .032f);
                Panel(Concrete, 0, -1.53f, width * 1.45f, .22f, .44f, .19f);
                Panel(Stone, -width * .66f, -.05f, .18f, 2.95f, .29f, .13f);
                Panel(Stone, width * .65f, -.86f, .22f, 1.26f, .31f, .13f);
                Panel(Rust, width * .61f, .27f, .038f, 1.18f, .04f, .17f, 8);
                Panel(Slate, -.15f, .48f, width * .79f, .09f, .08f, .14f, -42);
                return;
            }

            Panel(Interior, 0, 0, width, height, .04f, .107f);
            // Slivers left in the frame. The missing centre shows the dark backing.
            Vector3 Point(float u, float v) => rotation * new Vector3(x + u, y + v, -edge - .147f);
            for (int i = 0; i < 9; i++)
            {
                float length = .09f + .39f * Mathf.Repeat((x + y + i) * .617f, 1);
                float sign = i % 2 == 0 ? 1 : -1;
                float mid = (i - 4) * width / 9;
                float rim = sign * height * .5f;
                mesh.Shard(Point(mid - sign * width / 18, rim), Point(mid + sign * width / 18, rim),
                    Point(mid + .12f * Mathf.Sin(x + i), rim - sign * length));
            }
        }

        public static void Shell(BlockMesh mesh, Site site, Paint wall)
        {
            int bays = StructurePlan.Bays(site);
            float step = (site.Width - 1.4f) / bays;
            float depth = site.Depth - 1.4f;
            for (int bay = 0; bay < bays; bay++)
            {
                float x = (bay - (bays - 1) * .5f) * step;
                int floors = StructurePlan.RemainingFloors(site, bay);
                float h = floors * 3.2f + .6f;
                mesh.Box(wall, x, h / 2, 0, step, h, depth);
                mesh.Box(Stone, x, h + .12f, 0, step, .24f, depth + .32f);
                // Show the exposed cross-section on the taller side of each break.
                int side = (site.Variant & 1) == 0 ? -1 : 1;
                int neighbour = bay + side;
                if (neighbour >= 0 && neighbour < bays)
                {
                    int low = StructurePlan.RemainingFloors(site, neighbour);
                    float cut = x + side * step / 2;
                    for (int floor = low; floor < floors; floor++)
                    {
                        float y = .6f + floor * 3.2f;
                        mesh.Box(Interior, cut + side * .025f, y + 1.6f, 0, .04f, 3.18f, depth - .24f);
                        mesh.Box(Stone, cut + side * .24f, y + .13f, 0, .49f, .26f, depth);
                        for (int j = 0; j < 5; j++)
                        {
                            float z = (j - 2) * (depth - .5f) / 4;
                            mesh.Box(Concrete, cut + side * .13f, y + 1.6f, z, .26f, 3.2f, .33f);
                            if (j < 4 && (j + floor) % 3 != 0)
                                mesh.Box(wall, cut + side * .09f, y + .82f, z + .65f, .17f, 1.52f, 1.08f);
                        }
                    }
                }
                if (floors == site.Floors) continue;
                for (int i = 0; i < 4; i++)
                {
                    float z = (i - 1.5f) * (depth - 1) / 3;
                    float height = .56f + (site.Variant % 11 + i * 3 + bay) % 7 * .36f;
                    mesh.Box(Concrete, x, h + .24f + height / 2, z, .35f, height, .38f);
                    mesh.Box(Rust, x + .06f, h + .49f + height, z, .04f, .55f, .04f, 0, 9);
                }
                Debris(mesh, site, x, h + .24f, step, depth, 34, bay);
            }
        }

        public static void Foundation(BlockMesh mesh, Site site, Paint wall)
        {
            float width = site.Width - 1.4f, depth = site.Depth - 1.4f;
            mesh.Box(Stone, 0, .15f, 0, width, .3f, depth);
            float side = (site.Variant & 1) == 0 ? 1 : -1;
            float high = 2.3f + (site.Variant % 9) * .48f;
            for (int i = 0; i < 5; i++)
            {
                float x = side * (2 - i) * width / 5;
                float h = high * (1 - i * .19f);
                mesh.Box(wall, x, .3f + h / 2, depth / 2 - .25f, width / 5, h, .48f);
                for (int j = 0; j < 3; j++)
                {
                    float z = (j - 1) * (depth / 2 - 1.2f);
                    float post = .5f + ((site.Variant >> (i + 3 * j)) & 7) * .49f;
                    mesh.Box(Concrete, x, .3f + post / 2, z, .39f, post, .42f);
                    mesh.Box(Rust, x, .48f + post, z, .05f, .41f, .05f, 0, -14);
                }
            }
            Debris(mesh, site, 0, .3f, width, depth, 280, 0);
        }

        private static void Debris(BlockMesh mesh, Site site, float center, float baseY,
            float width, float depth, int count, int bay)
        {
            uint state = (uint)site.Variant + (uint)bay;
            float Next()
            {
                state = unchecked(1664525u * state + 1013904223u);
                return (state >> 8) / 16777216f;
            }

            for (int i = 0; i < count; i++)
            {
                float w = .18f + Next() * Next() * Mathf.Min(width * .57f, 3.4f);
                float h = .09f + Next() * .32f;
                float d = .18f + Next() * .7f;
                float angle = (Next() - .5f) * 94;
                float rad = angle * Mathf.Deg2Rad;
                float rise = (w * Mathf.Abs(Mathf.Sin(rad)) + h * Mathf.Cos(rad)) / 2;
                float margin = Mathf.Sqrt(w * w + h * h + d * d);
                float x = center + (Next() - .5f) * (width - margin);
                float z = (Next() - .5f) * (depth - margin);
                Paint paint = i % 5 == 0 ? Brick : i % 3 == 0 ? Concrete : Stone;
                mesh.Box(paint, x, baseY + rise, z, w, h, d, Next() * 180, angle);
            }
        }
    }
}
