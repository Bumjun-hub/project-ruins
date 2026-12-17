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
                float tilt = -26 - 33 * Mathf.Repeat(x + y * .71f, 1);
                float reach = width * .42f;
                Panel(Slate, -width * .64f + reach * Mathf.Cos(tilt * Mathf.Deg2Rad),
                    1.13f + reach * Mathf.Sin(tilt * Mathf.Deg2Rad), reach * 2, .09f, .08f, .14f, tilt);
                return;
            }

            Panel(Interior, 0, 0, width, height, .04f, .107f);
            // Slivers left in the frame. The missing centre shows the dark backing.
            Vector3 Point(float u, float v) => rotation * new Vector3(x + u, y + v, -edge - .147f);
            for (int i = 0; i < 9; i++)
            {
                float length = .045f + .43f * Mathf.Repeat((x + y + i) * .617f, 1);
                float sign = Mathf.Sin(x * 19 + i * 7.97f + y * 3) > 0 ? 1 : -1;
                float mid = (i - 4) * width / 9;
                float rim = sign * height * .5f;
                mesh.Triangle(Glass, Point(mid - sign * width / 18, rim), Point(mid + sign * width / 18, rim),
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
            }
        }

        // Local Y zero rests on the surviving slab. Each bay reveals its own pile on impact.
        public static void Landing(BlockMesh mesh, Site site, int bay)
        {
            int bays = StructurePlan.Bays(site);
            float step = (site.Width - 1.4f) / bays;
            float depth = site.Depth - 1.4f;
            for (int i = 0; i < 4; i++)
            {
                float z = (i - 1.5f) * (depth - 1) / 3;
                float height = .56f + (site.Variant % 11 + i * 3 + bay) % 7 * .36f;
                mesh.Box(Concrete, 0, height / 2, z, .35f, height, .38f);
                mesh.Box(Rust, .06f, .25f + height, z, .04f, .55f, .04f, 0, 9);
            }
            Debris(mesh, site, 0, 0, step, depth, bay, false);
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
            Debris(mesh, site, 0, .3f, width, depth, 0, true);
        }

        private static void Debris(BlockMesh mesh, Site site, float center, float baseY,
            float width, float depth, int bay, bool foundation)
        {
            uint state = (uint)site.Variant + (uint)bay;
            float Next()
            {
                state = unchecked(1664525u * state + 1013904223u);
                return (state >> 8) / 16777216f;
            }

            // Pack the largest slabs first, then fill gaps with chips. Rects are in local XZ.
            var occupied = new System.Collections.Generic.List<Rect>();
            int cols = foundation ? 5 : 1;
            int rows = foundation ? 3 : 4;
            float pitch = foundation ? depth / 2 - 1.2f : (depth - 1) / 3;
            for (int i = 0; i < cols; i++)
            for (int j = 0; j < rows; j++)
            {
                float px = (i - (cols - 1) * .5f) * width / cols;
                float pz = (j - (rows - 1) * .5f) * pitch;
                occupied.Add(new Rect(px - .23f, pz - .23f, .46f, .46f));
            }
            float extent = width * .5f - (foundation ? 0 : .5f);
            var lower = new Vector3[6];
            var upper = new Vector3[6];
            int attempts = foundation ? 2400 : 300;
            int budget = foundation ? 360 : 60;
            for (int attempt = 0; attempt < attempts && budget > 0; attempt++)
            {
                float size = attempt < attempts / 10 ? 1.55f : attempt < attempts / 3 ? .71f : .28f;
                float rx = Mathf.Min(extent * .85f, size * (.29f + Next() * .71f));
                float rz = size * (.23f + .66f * Next());
                float x = (2 * Next() - 1) * (extent - rx);
                float z = (Next() - .5f) * (depth - .56f - 2 * rz) - .25f;
                var bounds = new Rect(x - rx, z - rz, 2 * rx, 2 * rz);
                bool blocked = false;
                foreach (Rect other in occupied)
                    if (other.Overlaps(bounds)) { blocked = true; break; }
                if (blocked) continue;
                occupied.Add(bounds);
                budget--;
                float height = (.19f + Next() * Next() * (foundation ? .84f : .55f)) * (rx + rz);
                Paint tint = Next() < .18f ? Brick : Next() < .5f ? Concrete : Stone;
                var origin = new Vector3(center + x, baseY, z);
                float phase = Next() * Mathf.PI;
                for (int i = 0; i < 6; i++)
                {
                    float angle = phase + i * Mathf.PI / 3;
                    Vector3 radius = new Vector3(Mathf.Cos(angle) * rx, 0, Mathf.Sin(angle) * rz);
                    lower[i] = origin + radius;
                    upper[i] = origin + radius * (.52f + .4f * Next()) +
                        Vector3.up * (height * (.27f + .69f * Next()));
                }
                for (int i = 0; i < 6; i++)
                {
                    int j = (i + 1) % 6;
                    mesh.Quad(tint, lower[i], upper[i], upper[j], lower[j]);
                    mesh.Triangle(tint, upper[i], origin + Vector3.up * height, upper[j]);
                    mesh.Triangle(tint, origin, lower[i], lower[j]);
                }
            }
        }
    }
}
