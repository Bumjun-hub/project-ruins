using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class StreetTree
    {
        private static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));

        public static void Build(BlockMesh mesh, int variant, bool distant = false)
        {
            var rng = new System.Random(variant);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            float twist = Range(0, Mathf.PI * 2);
            float height = Range(5.05f, 6.55f);
            float spread = Range(.92f, 1.19f);
            // Upright, spreading and vase-shaped crowns share a clear pedestrian zone.
            int form = (variant / 7) % 3;
            if (form == 0) { height += .78f; spread *= .67f; }
            if (form == 1) { height -= .47f; spread *= 1.14f; }
            Paint leaf = variant % 3 == 0 ? Olive : variant % 3 == 1 ? Leaf : Moss;
            mesh.Box(Slate, 0, .016f, 0, 1.45f, .032f, 1.45f);
            mesh.Box(Bark, 0, .034f, 0, 1.27f, .013f, 1.27f);
            if (!distant)
            {
                // Slotted tree grate around an open root collar.
                for (int side = -1; side <= 1; side += 2)
                {
                    mesh.Box(Grate, side * .64f, .045f, 0, .055f, .026f, 1.33f);
                    mesh.Box(Grate, 0, .045f, side * .64f, 1.23f, .026f, .055f);
                    for (int i = -8; i <= 8; i++)
                    {
                        float inner = Mathf.Abs(i) <= 4 ? .33f : 0;
                        mesh.Box(Grate, i * .072f, .046f, side * (.62f + inner) * .5f,
                            .044f, .018f, .62f - inner);
                    }
                }
            }
            Vector3 foot = Vector3.up * .04f;
            Vector3 fork = Radial(twist) * .105f + Vector3.up * Range(1.88f, 2.35f);
            Vector3 crown = Vector3.up * height + Radial(twist + 2) * .15f;
            Vector3 collar = foot + Vector3.up * .34f;
            Vector3 elbow = Vector3.Lerp(collar, fork, .56f) + Radial(twist + 1.5f) * .045f;
            // Adjacent trunk segments share horizontal rings, including at bends.
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = Radial(i * (2 * Mathf.PI / 10));
                Vector3 b = Radial((i + 1) % 10 * (2 * Mathf.PI / 10));
                void Segment(Vector3 bottom, Vector3 top, float r, float s) =>
                    mesh.Quad(Bark, bottom + a * r, top + a * s, top + b * s, bottom + b * r);
                Segment(foot, collar, .235f, .155f);
                Segment(collar, elbow, .155f, .131f);
                Segment(elbow, fork, .131f, .105f);
                Segment(fork, crown, .105f, .017f);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector3 root = foot + Radial(twist + i * 1.047f) * Range(.28f, .51f);
                if (!distant) mesh.Tube(Bark, foot + Vector3.up * .23f, root, .091f, .018f);
            }

            // Forks spiral along the leader. Lower branches are longer and flatter.
            int count = 19 + variant % 5;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float angle = twist + i * 2.39996f + Range(-.31f, .31f);
                Vector3 dir = Radial(angle);
                Vector3 basePoint = Vector3.Lerp(fork, crown, t);
                float length = spread * Range(.8f, 1.07f) * (1 - t * t * .74f);
                if (form == 2) length *= .42f + .88f * Mathf.Sin(t * Mathf.PI);
                Vector3 bend = basePoint + dir * length * .61f + Vector3.up * Range(.28f, .65f);
                Vector3 end = basePoint + Radial(angle + Range(-.31f,.31f)) * length
                    + Vector3.up * Range(.71f, 1.29f);
                if (form == 0) end.y += .45f;
                if (form == 1) end.y -= .41f * (1 - t);
                float radius = Mathf.Lerp(.065f, .023f, t);
                mesh.Tube(Bark, basePoint, bend, radius, radius * .61f);
                mesh.Tube(Bark, bend, end, radius * .66f, .016f, 5);
                for (int j = 0; j < 9; j++)
                {
                    Vector3 outward = Radial(angle + j * 2.4f);
                    Vector3 shoot = Vector3.Lerp(bend, end, Range(.35f, 1));
                    Vector3 tip = shoot + outward * Range(.24f, .64f) + Vector3.up * Range(-.24f, .57f);
                    if (form == 2) tip.y -= .36f * (1 - t);
                    // Keep space for the outer blades inside the 3.6 m planting footprint.
                    Vector3 radial = Vector3.ClampMagnitude(new Vector3(tip.x, 0, tip.z), 1.44f);
                    tip = radial + Vector3.up * tip.y;
                    if (!distant) mesh.Tube(Bark, shoot, tip, .017f, .005f, 3);
                    for (int k = 0; k < 13; k++)
                    {
                        Vector3 d = Radial(angle + j + k * 2.4f);
                        Vector3 start = Vector3.Lerp(shoot, tip, .34f + k * .055f);
                        Vector3 axis = (d + Vector3.up * Range(-.98f, 1.18f)) * Range(.145f, .335f);
                        Vector3 side = (Vector3.Cross(Vector3.up, d) + Vector3.up * Range(-.8f,.8f)) * Range(.048f,.093f);
                        if (form == 0) { side *= .82f; axis.y += .09f; }
                        if (form == 1) { side *= 1.24f; axis *= .91f; }
                        if (form == 2) axis.y -= .16f;
                        // Draw fewer, wider blades at a distance without changing the RNG stream.
                        if (distant && k % 3 != 0) continue;
                        if (distant) side *= 2.25f;
                        Vector3 mid = start + axis * .46f;
                        Paint tint = k % 4 == 0 ? (t < .44f ? Moss : Leaf) : leaf;
                        if (distant)
                            mesh.Quad(tint, start, mid + side, start + axis, mid - side);
                        else
                        {
                            // Fold along the midrib and taper both sides to the drooping tip.
                            Vector3 ridge = mid + Vector3.up * .026f;
                            Vector3 point = start + axis - Vector3.up * .035f;
                            mesh.Quad(tint, mid + side, point, ridge, start);
                            mesh.Quad(tint, ridge, point, mid - side, start);
                        }
                    }
                }
            }
        }
    }
}
