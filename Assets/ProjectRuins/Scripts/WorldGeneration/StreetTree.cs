using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class StreetTree
    {
        private static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));

        public static void Build(BlockMesh mesh, int variant)
        {
            var rng = new System.Random(variant);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            float twist = Range(0, Mathf.PI * 2);
            float height = Range(5.05f, 6.55f);
            float spread = Range(.92f, 1.19f);
            Paint leaf = variant % 3 == 0 ? Olive : variant % 3 == 1 ? Leaf : Moss;
            mesh.Box(Slate, 0, .016f, 0, 1.45f, .032f, 1.45f);
            mesh.Box(Bark, 0, .034f, 0, 1.27f, .013f, 1.27f);
            Vector3 foot = Vector3.up * .04f;
            Vector3 fork = Radial(twist) * .105f + Vector3.up * Range(1.88f, 2.35f);
            Vector3 crown = Vector3.up * height + Radial(twist + 2) * .15f;
            mesh.Tube(Bark, foot, fork, .186f, .103f, 10);
            mesh.Tube(Bark, fork, crown, .11f, .017f, 8);
            for (int i = 0; i < 6; i++)
            {
                Vector3 root = foot + Radial(twist + i * 1.047f) * Range(.28f, .51f);
                mesh.Tube(Bark, foot + Vector3.up * .23f, root, .091f, .018f);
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
                Vector3 bend = basePoint + dir * length * .61f + Vector3.up * Range(.28f, .65f);
                Vector3 end = basePoint + Radial(angle + Range(-.31f,.31f)) * length
                    + Vector3.up * Range(.71f, 1.29f);
                float radius = Mathf.Lerp(.065f, .023f, t);
                mesh.Tube(Bark, basePoint, bend, radius, radius * .61f);
                mesh.Tube(Bark, bend, end, radius * .66f, .016f, 5);
                for (int j = 0; j < 9; j++)
                {
                    Vector3 outward = Radial(angle + j * 2.4f);
                    Vector3 shoot = Vector3.Lerp(bend, end, Range(.35f, 1));
                    Vector3 tip = shoot + outward * Range(.24f, .64f) + Vector3.up * Range(-.24f, .57f);
                    // Keep space for the outer blades inside the 3.6 m planting footprint.
                    Vector3 radial = Vector3.ClampMagnitude(new Vector3(tip.x, 0, tip.z), 1.44f);
                    tip = radial + Vector3.up * tip.y;
                    mesh.Tube(Bark, shoot, tip, .017f, .005f, 3);
                    for (int k = 0; k < 13; k++)
                    {
                        Vector3 d = Radial(angle + j + k * 2.4f);
                        Vector3 start = Vector3.Lerp(shoot, tip, .34f + k * .055f);
                        Vector3 axis = (d + Vector3.up * Range(-.98f, 1.18f)) * Range(.145f, .335f);
                        Vector3 side = (Vector3.Cross(Vector3.up, d) + Vector3.up * Range(-.8f,.8f)) * Range(.048f,.093f);
                        Vector3 mid = start + axis * .46f;
                        Paint tint = k % 4 == 0 ? (t < .44f ? Moss : Leaf) : leaf;
                        mesh.Quad(tint, start, mid + side, start + axis, mid - side);
                    }
                }
            }
        }
    }
}
