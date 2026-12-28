using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class RuinGeometry
    {
        public static void Opening(BlockMesh mesh, Quaternion rotation, float edge, float x, float y,
            float width, float height, bool stripped, bool framed = false)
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
                if (!framed) Panel(Interior, 0, -.06f, width * 1.38f, 2.92f, .045f, .032f);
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

            if (!framed) Panel(Interior, 0, 0, width, height, .04f, .107f);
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
                        int rows = CollapseSequence.Rows(site);
                        float length = depth / rows;
                        for (int row = 0; row < rows; row++)
                        {
                            float z = (row - rows * .5f) * length;
                            int seed = CollapseSequence.CellVariant(site, bay, row, floor);
                            float lip = .16f + (seed % 9) * .079f;
                            mesh.Box(Stone, cut + side * lip / 2, y + .12f, z + length / 2, lip, .24f, length);
                            mesh.Box(Concrete, cut + side * .13f, y + 1.6f, z + .14f, .26f, 3.2f, .28f);
                            if (row == rows - 1)
                                mesh.Box(Concrete, cut + side * .13f, y + 1.6f, z + length - .14f, .26f, 3.2f, .28f);
                            BrokenWall(mesh, wall, cut + side * .13f, y + .24f, z + .18f, length - .36f, seed);
                            var bar = new Vector3(cut + side * lip, y + .13f, z + length * .64f);
                            var bend = bar + new Vector3(side * .24f, -.07f, .03f);
                            mesh.Tube(Rust, bar, bend, .025f, .025f, 4);
                            mesh.Tube(Rust, bend, bend + new Vector3(side * .14f, -.12f - lip * .54f, .19f), .025f, .019f, 4);
                        }
                    }
                }
            }
        }

        // Extrude a chipped partition with high corners and a different fracture line in each room.
        private static void BrokenWall(BlockMesh mesh, Paint wall, float x, float y, float z, float length, int seed)
        {
            const int cuts = 9;
            var across = Vector3.right * .16f;
            Vector3 a = new Vector3(x - .08f, y, z);
            float start = .16f + (seed % 12) * .18f;
            float end = .12f + (seed >> 6) % 14 * .16f;
            float breakAt = .18f + (seed >> 11) % 7 * .10f;
            Vector3 b = a + Vector3.up * start;
            for (int i = 1; i <= cuts; i++)
            {
                float u = i / (float)cuts;
                float loss = Mathf.Max(0, 1 - Mathf.Abs(u - breakAt) * 3) * ((seed >> 4) % 8) * .19f;
                float h = Mathf.Max(.03f, Mathf.Lerp(start, end, u) - loss + ((seed >> (i * 3)) & 7) * .09f);
                var c = new Vector3(a.x, y, z + u * length);
                var d = c + Vector3.up * h;
                mesh.Quad(wall, a, c, d, b);
                mesh.Quad(wall, a + across, b + across, d + across, c + across);
                mesh.Quad(Concrete, b, d, d + across, b + across);
                a = c;
                b = d;
            }
        }

        // Each impact leaves a broken slab with an uneven edge and a sheared wall panel.
        // Local zero sits on the surviving deck. Adjacent layers overlap at the broken edges.
        public static void Landing(BlockMesh mesh, Paint wall, float width, float depth, int seed, bool top,
            float layer, Vector3 strike, bool glass)
        {
            float sign = (seed & 1) == 0 ? 1 : -1;
            float angle = (seed % 21) - 10;
            // A rough bed of fractured concrete spans adjoining cells. Vary both the
            // perimeter and the crown instead of stacking flat, identical rectangular plates.
            uint state = (uint)seed;
            float Next()
            {
                state = unchecked(1664525u * state + 1013904223u);
                return (state >> 8) / 16777216f;
            }
            void Chunk(Paint tint, float x, float z, float rx, float rz, float height)
            {
                const int edges = 7;
                var origin = new Vector3(x, 0, z);
                var peak = new Vector3(x + rx * (Next() - .5f), height, z + rz * (Next() - .5f));
                float phase = Next() * Mathf.PI;
                Vector3 first = default, firstTop = default, prev = default, prevTop = default;
                for (int i = 0; i <= edges; i++)
                {
                    float a = phase + i * (2 * Mathf.PI / edges);
                    Vector3 r = new Vector3(rx * Mathf.Cos(a), 0, rz * Mathf.Sin(a)) * (.76f + .24f * Next());
                    var p = i == edges ? first : origin + r;
                    var q = i == edges ? firstTop : origin + r * (.43f + .55f * Next()) +
                        Vector3.up * (height * (.32f + .65f * Next()));
                    if (i == 0) { first = p; firstTop = q; }
                    else
                    {
                        mesh.Quad(tint, prev, prevTop, q, p);
                        mesh.Triangle(tint, prevTop, peak, q);
                        mesh.Triangle(tint, origin, prev, p);
                    }
                    prev = p;
                    prevTop = q;
                }
            }
            Chunk(Concrete, 0, 0, width * .5f, depth * .5f, layer * 1.8f);
            for (int i = 0; i < 12; i++)
            {
                float x = (Next() - .5f) * width * .77f;
                float z = (Next() - .5f) * depth * .77f;
                float rx = Mathf.Min(width * .5f - Mathf.Abs(x), .22f + Next() * .85f);
                float rz = Mathf.Min(depth * .5f - Mathf.Abs(z), .19f + Next() * .95f);
                Chunk(i % 3 == 0 ? wall : i % 2 == 0 ? Concrete : Stone, x, z, rx, rz,
                    layer * (.75f + Next()) + (top ? Next() * .74f : 0));
            }
            if (!top) return;
            if (strike != Vector3.zero)
            {
                BrokenDeck(mesh, layer, strike, glass, Next);
                return;
            }
            float tilt = (9 + (seed >> 2) % 44) * sign;
            float length = width * (.43f + ((seed >> 7) % 6) * .044f);
            float halfRise = Mathf.Sin(Mathf.Abs(tilt) * Mathf.Deg2Rad) * length * .5f;
            mesh.Box(wall, 0, layer + halfRise + .083f, -.19f, length, .19f, depth * .43f, angle * 8, tilt);
            for (int i = 0; i < 1 + (seed >> 6) % 3; i++)
            {
                var foot = new Vector3(sign * width * .17f, layer, -.58f + .27f * i);
                mesh.Tube(Rust, foot, foot + new Vector3(.32f * sign, .9f + .1f * i, .09f), .024f, .02f, 4);
            }
            mesh.Box(Stone, -.14f, layer + .19f, depth * .24f, width * .41f, .38f, .42f, angle * 5, angle * 2);
        }

        // The downhill end is buried at the strike. Bars emerge from the torn uphill edge.
        private static void BrokenDeck(BlockMesh mesh, float layer, Vector3 strike, bool glass, System.Func<float> next)
        {
            strike.y = 0;
            var rotation = Quaternion.LookRotation(-strike) * Quaternion.Euler(-20 - next() * 31, next() * 38 - 19, 0);
            var origin = Vector3.up * (layer + .23f - (rotation * Vector3.back).y * .84f);
            Vector3 Point(float x, float y, float z) => origin + rotation * new Vector3(x, y, z);
            float half = .47f + next() * .29f;
            var down = rotation * Vector3.down * .19f;
            var back = Point(-half, 0, -.96f);
            var edge = Point(-half, 0, .42f);
            mesh.Quad(Concrete, back, back + down, edge + down, edge);
            for (int i = 1; i <= 7; i++)
            {
                float x = half * (2 * i / 7f - 1);
                var a = Point(x, 0, -.96f);
                var b = Point(x, 0, .28f + next() * .36f);
                mesh.Quad(Stone, back, edge, b, a);
                mesh.Quad(Concrete, back + down, a + down, b + down, edge + down);
                mesh.Quad(Concrete, edge, edge + down, b + down, b);
                mesh.Quad(Concrete, a, a + down, back + down, back);
                back = a;
                edge = b;
            }
            mesh.Quad(Concrete, edge, edge + down, back + down, back);

            int bars = 2 + (int)(next() * 3);
            for (int i = 0; i < bars; i++)
            {
                float x = half * 1.48f * (i / (bars - 1f) - .5f);
                var bend = Point(x, -.09f, .83f);
                var knee = Point(x + .16f * (next() - .5f), next() * .37f - .2f, .99f);
                var tip = Point(x + .29f * (next() - .5f), next() * .88f - .38f, 1.1f + .08f * next());
                mesh.Tube(Rust, Point(x, -.09f, .19f), bend, .022f, .022f);
                mesh.Tube(Rust, bend, knee, .022f, .021f);
                mesh.Tube(Rust, knee, tip, .021f, .015f);
            }
            mesh.Tube(Rust, Point(-half, -.064f, .73f), Point(half, -.064f, .73f), .014f, .014f);
            if (!glass) return;
            for (int i = 0; i < 8; i++)
            {
                float x = (next() - .5f) * half * 1.6f;
                float z = next() * .71f - .63f;
                mesh.Triangle(Glass, Point(x, .007f, z), Point(x - .06f, .012f, z + .085f),
                    Point(x + .082f, .016f, z + .13f * next()));
            }
        }

        public static void Foundation(BlockMesh mesh, Site site, Paint wall)
        {
            float width = site.Width - 1.4f, depth = site.Depth - 1.4f;
            mesh.Box(Stone, 0, .15f, 0, width, .3f, depth);
            float side = (site.Variant & 1) == 0 ? 1 : -1;
            float high = 2.3f + (site.Variant % 9) * .48f;
            bool framed = site.Id == CollapseSequence.Pilot;
            var frame = framed ? new ShopFrame(site) : default;
            var occupied = new System.Collections.Generic.List<Rect>();
            for (int i = 0; i < 5; i++)
            {
                float x = side * (2 - i) * width / 5;
                float h = high * (1 - i * .19f);
                mesh.Box(wall, x, .3f + h / 2, depth / 2 - .25f, width / 5, h, .48f);
                for (int j = 0; j < 3; j++)
                {
                    var foot = framed ? frame.Stump(side > 0 ? 4 - i : i, j)
                        : new Vector2(x, (j - 1) * (depth / 2 - 1.2f));
                    occupied.Add(new Rect(foot.x - .23f, foot.y - .23f, .46f, .46f));
                    float post = .5f + ((site.Variant >> (i + 3 * j)) & 7) * .49f;
                    mesh.Box(Concrete, foot.x, .3f + post / 2, foot.y,
                        framed ? ShopFrame.Post : .39f, post, framed ? ShopFrame.Post : .42f);
                    mesh.Box(Rust, foot.x, .48f + post, foot.y, .05f, .41f, .05f, 0, -14);
                }
            }
            Debris(mesh, site, width, depth, occupied);
        }

        private static void Debris(BlockMesh mesh, Site site, float width, float depth,
            System.Collections.Generic.List<Rect> occupied)
        {
            uint state = (uint)site.Variant;
            float Next()
            {
                state = unchecked(1664525u * state + 1013904223u);
                return (state >> 8) / 16777216f;
            }

            // Pack the largest slabs first, then fill gaps with chips. Rects are in local XZ.
            float extent = width * .5f;
            var lower = new Vector3[6];
            var upper = new Vector3[6];
            const int attempts = 2400;
            int budget = 360;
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
                float height = (.19f + Next() * Next() * .84f) * (rx + rz);
                Paint tint = Next() < .18f ? Brick : Next() < .5f ? Concrete : Stone;
                var origin = new Vector3(x, .3f, z);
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
