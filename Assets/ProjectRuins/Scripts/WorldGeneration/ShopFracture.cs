using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    internal sealed partial class ImpactMesh
    {
        // UV0.w selects the motion and shading in RuinsImpact. All positions are site-local.
        private const float Shard = 2, Concrete = 3, Front = 4, Crack = 5;

        public void Fracture(float release, Vector3 surface, Vector3 normal, float width, bool glazed, int variant)
        {
            state = (uint)variant;
            var right = Vector3.Cross(Vector3.up, normal);
            float side = Random() < .5f ? -1 : 1;
            var corner = surface + normal * .013f + right * (side * width * .5f) + Vector3.up * .93f;
            var split = corner + right * (side * .24f) + Vector3.up * .24f;
            Fissure(corner, split, normal, release, .44f, .018f, false);
            Fissure(split, split + right * (side * .11f) + Vector3.down * (.6f + .56f * Random()),
                normal, release, .31f, .013f, false);
            Fissure(split, split - right * (side * (.52f + .7f * Random())) + Vector3.up * .10f,
                normal, release, .26f, .011f, false);
            for (int i = 0; i < 5; i++)
            {
                var point = Vector3.Lerp(corner, split, Random());
                var speed = normal * (.25f + .6f * Random()) + right * (Random() - .5f);
                Chip(point, speed, release - .25f + Random() * .19f, .028f + .045f * Random(), false);
            }
            if (!glazed) return;

            var pane = surface + normal * .081f;
            var star = pane + right * (side * width * .28f) + Vector3.up * .51f;
            for (int i = 0; i < 7; i++)
            {
                float angle = (i + Random() * .6f) * Mathf.PI * 2 / 7;
                float x = Mathf.Clamp(Mathf.Cos(angle) * .67f, -.14f, .5f);
                float y = Mathf.Min(.38f, Mathf.Sin(angle) * (.4f + .84f * Random()));
                var end = star - right * (side * x) + Vector3.up * y;
                Fissure(star, end, normal, release, .21f, .006f + .005f * Random(), true);
            }

            // Shared irregular cut lines cover the original pane once at the instant of release.
            const int cuts = 7;
            var row = new Vector3[cuts + 1];
            for (int y = 0; y <= cuts; y++)
            {
                Vector3 a = default, b = default;
                for (int x = 0; x <= cuts; x++)
                {
                    float u = x == 0 || x == cuts ? x : x + (Random() - .5f) * .48f;
                    float v = y == 0 || y == cuts ? y : y + (Random() - .5f) * .48f;
                    var c = row[x];
                    var d = pane + right * (width * (u / cuts - .5f)) + Vector3.up * (1.86f * (v / cuts - .5f));
                    if (x > 0 && y > 0)
                    {
                        if (Random() < .5f) { Glass(a, b, d); Glass(a, d, c); }
                        else { Glass(a, b, c); Glass(b, d, c); }
                    }
                    row[x] = d;
                    a = c;
                    b = d;
                }
            }

            void Glass(Vector3 a, Vector3 b, Vector3 c)
            {
                var origin = (a + b + c) / 3;
                var speed = normal * (.55f + Random() * 2.15f) + (origin - star) * .87f +
                    right * (Random() - .5f) * 1.6f + Vector3.up * (Random() * 2.3f - .35f);
                var pulse = new Vector4(release, .73f + Random() * .46f, 1, Random());
                var motion = new Vector4(speed.x, speed.y, speed.z, .27f + Random() * .38f);
                int first = centres.Count;
                Piece(origin, a - origin, Shard, pulse, motion);
                Piece(origin, b - origin, Shard, pulse, motion);
                Piece(origin, c - origin, Shard, pulse, motion);
                Triangle(first, 0, 1, 2);
            }
        }

        private void Fissure(Vector3 a, Vector3 b, Vector3 normal, float release, float lead, float width, bool glass)
        {
            var across = Vector3.Cross(normal, b - a).normalized;
            var previous = a;
            var motion = new Vector4(0, 0, 0, glass ? .36f + Random() * .24f : .86f);
            for (int i = 1; i <= 5; i++)
            {
                float f = i * .2f;
                var next = Vector3.Lerp(a, b, f) + across * (i == 5 ? 0 : .084f * (Random() - .5f));
                float life = lead * (1 - .52f * f);
                var pulse = new Vector4(release - life, life, width, glass ? 1 : 0);
                var r = across * (width * (1.15f - f));
                var s = across * (width * (1.35f - f));
                int first = centres.Count;
                Piece(previous - s, Vector3.zero, Crack, pulse, motion);
                Piece(previous + s, Vector3.zero, Crack, pulse, motion);
                Piece(next + r, Vector3.zero, Crack, pulse, motion);
                Piece(next - r, Vector3.zero, Crack, pulse, motion);
                Triangle(first, 0, 1, 2);
                Triangle(first, 0, 2, 3);
                if (i == 2 && width > .006f)
                {
                    var branch = next + (b - a) * .26f + across * (.29f * (Random() - .5f));
                    Fissure(next, branch, normal, release, lead * .68f, .005f, glass);
                }
                previous = next;
            }
        }

        private void Spall(float impact, Vector3 hit, Vector3 outward, int level)
        {
            var along = Vector3.Cross(Vector3.up, outward);
            for (int i = 0; i < 9 + level; i++)
            {
                var velocity = outward * (.6f + Random() * 3) + along * ((Random() - .5f) * 6);
                velocity.y = 1.1f + Random() * 3;
                Chip(hit, velocity, impact, i < 3 ? .14f + .11f * Random() : .045f + .055f * Random(), true);
            }
            // A low rolling front trails the initial upward jet along both sides of the strike.
            for (int i = -1; i <= 1; i++)
            {
                var drift = outward * (i == 0 ? 3.2f : 1.65f) + along * (i * (1.8f + Random()));
                var motion = new Vector4(drift.x, .35f + Random() * .55f, drift.z, .38f);
                var pulse = new Vector4(impact, 1.74f + Random() * .78f, 1.38f + .12f * level + .56f * Random(), Random());
                int first = centres.Count;
                Piece(hit, new Vector3(-1,-1), Front, pulse, motion);
                Piece(hit, new Vector3(-1, 1), Front, pulse, motion);
                Piece(hit, new Vector3( 1, 1), Front, pulse, motion);
                Piece(hit, new Vector3( 1,-1), Front, pulse, motion);
                Triangle(first, 0, 1, 2);
                Triangle(first, 0, 2, 3);
            }
        }

        private void Chip(Vector3 point, Vector3 speed, float start, float radius, bool rebound)
        {
            var pulse = new Vector4(start, rebound ? speed.y * .27f : .79f, radius, Random());
            var motion = new Vector4(speed.x, speed.y, speed.z, 1);
            int first = centres.Count;
            Piece(point, new Vector3(-1,0,-.55f), Concrete, pulse, motion);
            Piece(point, new Vector3(.34f,0,-.88f), Concrete, pulse, motion);
            Piece(point, new Vector3(1,0,.32f), Concrete, pulse, motion);
            Piece(point, new Vector3(-.57f,0,.83f), Concrete, pulse, motion);
            Piece(point, new Vector3(.2f,.32f + Random() * .57f,0), Concrete, pulse, motion);
            Piece(point, new Vector3(-.3f,-.34f,.2f), Concrete, pulse, motion);
            for (int i = 0; i < 4; i++)
            {
                Triangle(first, i, (i + 1) % 4, 4);
                Triangle(first, (i + 1) % 4, i, 5);
            }
        }

        private void Piece(Vector3 origin, Vector3 offset, float type, Vector4 pulse, Vector4 motion) =>
            Vertex(origin, new Vector4(offset.x, offset.y, offset.z, type), pulse, motion);
    }
}
