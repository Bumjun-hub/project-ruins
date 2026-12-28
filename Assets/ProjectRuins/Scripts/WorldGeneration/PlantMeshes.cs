using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    // A shared near/far pair per species. Dimensions are in metres.
    internal sealed class PlantMeshes
    {
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> indices = new List<int>();
        private readonly System.Random random = new System.Random(1627);

        private float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        private static Vector3 Radial(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        private static readonly Color Bark = new Color(.086f, .047f, .024f);
        private static readonly Color Leaf = new Color(.115f, .193f, .039f);

        public static Mesh Create(PlantSpecies kind, bool distant)
        {
            var builder = new PlantMeshes();
            switch (kind)
            {
                case PlantSpecies.Grass: builder.Grass(distant); break;
                case PlantSpecies.Yarrow: builder.Yarrow(distant); break;
                case PlantSpecies.Fern: builder.Fern(distant); break;
                case PlantSpecies.Ivy: builder.Ivy(distant); break;
                case PlantSpecies.Creeper: builder.Creeper(distant); break;
                case PlantSpecies.Maple: builder.Tree(distant, false); break;
                case PlantSpecies.Birch: builder.Tree(distant, true); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
            var mesh = new Mesh { name = $"Ruins {kind} LOD{(distant ? 1 : 0)}", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(builder.positions);
            mesh.SetColors(builder.colors);
            mesh.SetTriangles(builder.indices, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int n = positions.Count;
            positions.Add(a); positions.Add(b); positions.Add(c);
            colors.Add(color * .68f); colors.Add(color); colors.Add(color * 1.14f);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        }

        private void Stem(Vector3 start, Vector3 end, float radius, Color color, int sides = 4)
        {
            var rotation = Quaternion.FromToRotation(Vector3.up, end - start);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = rotation * Radial(i * 6.283185f / sides) * radius;
                Vector3 b = rotation * Radial((i + 1) * 6.283185f / sides) * radius;
                Triangle(start + a, start + b, end + a * .66f, color);
                Triangle(end + a * .66f, start + b, end + b * .66f, color);
            }
        }

        private void Blade(Vector3 root, Vector3 length, Vector3 side, Color color, bool distant)
        {
            Vector3 center = root + length * .38f;
            if (distant)
            {
                Triangle(root, center - side, root + length, color);
                Triangle(root, root + length, center + side, color);
                return;
            }
            Vector3 midrib = center + Vector3.up * (side.magnitude * .35f);
            Triangle(root, center - side, midrib, color);
            Triangle(root, midrib, center + side, color);
            Triangle(center - side, midrib, root + length, color * .92f);
            Triangle(midrib, center + side, root + length, color);
        }

        private void Grass(bool distant)
        {
            for (int i = 0; i < (distant ? 15 : 46); i++)
            {
                Vector3 dir = Radial(i * 2.4f);
                Vector3 side = Vector3.Cross(dir, Vector3.up);
                float spread = Range(.015f, .37f);
                Vector3 root = dir * spread;
                float h = Range(.14f, .67f) * (1.05f - spread);
                Color tint = Color.Lerp(new Color(.032f,.079f,.014f),new Color(.215f,.238f,.052f),Range(0,1));
                Vector3 tip = root + Vector3.up * h + dir * Range(.048f,.28f);
                float thickness = Range(.009f,.031f);
                Vector3 width = side * (distant ? .044f : thickness);
                if (distant) Triangle(root - width, root + width, tip, tint * .8f);
                else
                {
                    Vector3 knee = Vector3.Lerp(root,tip,.54f) + Vector3.up * .061f;
                    Triangle(root - width, root + width, knee - width * .6f, tint * .63f);
                    Triangle(root + width, knee + width * .6f, knee - width * .6f, tint * .73f);
                    Triangle(knee - width * .6f, knee + width * .6f, tip, tint);
                    if (i % 5 == 0)
                        Blade(knee, side * .16f + Vector3.up * .04f, dir * .05f, tint, false);
                    if (i % 11 == 0)
                        Triangle(tip - width * .45f, tip + width * .45f, tip + Vector3.up * .085f,
                            new Color(.54f,.42f,.12f));
                }
            }
        }

        private void Yarrow(bool distant)
        {
            // Low divided leaves underneath upright, flat-topped flower clusters.
            for (int i = 0; i < 14; i++)
            {
                var dir = Radial(i * 2.4f);
                var side = Vector3.Cross(dir, Vector3.up);
                var tip = dir * Range(.19f, .36f) + Vector3.up * Range(.12f, .31f);
                var tint = Leaf * Range(.58f, 1.17f);
                if (distant && i >= 7) continue;
                Blade(Vector3.zero, tip, side * (distant ? .077f : .04f), tint, distant);
                if (distant) continue;
                for (int j = 0; j < 4; j++)
                {
                    var p = tip * (.13f + j * .15f);
                    var s = side * (.096f - j * .012f);
                    Triangle(p, p + tip * .27f + s, p + tip * .18f, tint);
                    Triangle(p, p + tip * .27f - s, p + tip * .18f, tint);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                var dir = Radial(i * 2.4f);
                var top = Vector3.up * (.65f - i * .098f) + dir * (.06f + i * .081f);
                var joint = top * .79f;
                if (distant) Triangle(-dir * .012f, dir * .012f, top, Leaf);
                else Stem(Vector3.zero, top, .005f, Leaf, 3);
                for (int j = 0; j < (distant ? 1 : 7); j++)
                {
                    var arm = Radial(j * 2.4f + i);
                    var point = top + arm * (.019f * Mathf.Sqrt(j)) - Vector3.up * (j * .0028f);
                    if (j > 0) Triangle(joint, point, joint + arm * .005f, Leaf);
                    var cream = new Color(.48f, .396f, .224f) * Range(.68f, 1.12f);
                    float r = distant ? .042f : Range(.012f, .024f);
                    int petals = distant ? 4 : 6;
                    Vector3 Rim(int k) => point + Radial(k * 2 * Mathf.PI / petals + i) * r
                        - Vector3.up * (r * (k % 2 == 0 ? .65f : .26f));
                    for (int k = 0; k < petals; k++)
                        Triangle(point, Rim(k), Rim(k + 1), cream);
                }
            }
        }

        private void Fern(bool distant)
        {
            for (int i = 0; i < 8; i++)
            {
                var dir = Radial(i * 2.4f);
                var side = Vector3.Cross(dir, Vector3.up);
                float reach = Range(.24f, .55f);
                var color = new Color(.071f, .14f, .029f) * Range(.67f, 1.18f);
                Vector3 Spine(float t) => dir * (reach * t * (.58f + .42f * t)) +
                    Vector3.up * ((.61f - reach * .69f) * Mathf.Sin(t * (1.52f + reach * 1.72f)));
                Vector3 p = Vector3.zero;
                Vector3 previousWidth = Vector3.zero;
                for (int j = 1; j <= (distant ? 3 : 7); j++)
                {
                    float t = j / (distant ? 3f : 7f);
                    var q = Spine(t);
                    float width = .079f * Mathf.Sin((t - .056f) * Mathf.PI);
                    if (distant)
                    {
                        var across = side * width;
                        if (j < 3) Triangle(p - previousWidth, q + across, q - across, color);
                        if (j > 1) Triangle(p - previousWidth, p + previousWidth, j == 3 ? q : q + across, color);
                        previousWidth = across;
                    }
                    else
                    {
                        Triangle(p - side * .005f, p + side * .005f, q, color);
                        var delta = q - p;
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            var basePoint = p + delta * (sign > 0 ? .18f : 0);
                            var tip = basePoint + delta * .77f + side * (sign * width) - Vector3.up * (.18f * width);
                            var mid = Vector3.Lerp(basePoint, tip, .43f) + Vector3.up * .007f;
                            var shade = color * (.63f + .52f * t);
                            Triangle(basePoint, mid - delta * .24f, tip, shade);
                            Triangle(basePoint, tip, mid + delta * .24f, shade * .81f);
                        }
                    }
                    p = q;
                }
            }
        }

        private void Ivy(bool distant)
        {
            for (int strand = -1; strand <= 1; strand++)
            {
                Vector3 last = Vector3.zero;
                int count = distant ? 10 : 20;
                for (int i = 1; i <= count; i++)
                {
                    float t = i / (float)count;
                    float reach = Mathf.Sin(t * Mathf.PI);
                    Vector3 pos = new Vector3(reach * (strand * .25f + .11f * Mathf.Sin(t * 6.28f + strand)),
                        t, reach * (.05f + .035f * Mathf.Sin(13 * t)));
                    if (i % 2 == 0)
                    {
                        if (distant) Triangle(last - Vector3.right * .021f, last + Vector3.right * .021f, pos, Leaf);
                        else Stem(last, pos, .013f, new Color(.053f,.084f,.016f), 3);
                        last = pos;
                    }
                    float sign = i % 2 == 0 ? 1 : -1;
                    var color = Color.Lerp(new Color(.018f,.068f,.026f), Leaf, Range(.12f,1));
                    float w = distant ? .146f : Range(.062f,.123f);
                    Blade(pos, new Vector3(sign * w * Range(.55f,2.1f), -w * Range(.6f,1.95f), Range(.038f,.14f)),
                        new Vector3(w, sign * w * .54f, .03f), color * Range(.62f,1.22f), distant);
                }
            }
        }

        private void Creeper(bool distant)
        {
            // A winding leader with alternating lateral shoots and palmate leaves.
            Vector3 last = Vector3.zero;
            for (int i = 1; i <= 10; i++)
            {
                float t = i * .1f;
                float sign = i % 2 == 0 ? -1 : 1;
                var node = new Vector3(.083f * Mathf.Sin(2 * Mathf.PI * t), t, .032f * Mathf.Sin(Mathf.PI * t));
                var leaf = node + new Vector3(sign * Range(.13f,.38f), .062f, .057f);
                if (distant) Triangle(last - Vector3.right * .021f, last + Vector3.right * .021f, node, Bark);
                else Stem(last, node, .014f, Bark, 3);
                if (!distant) Stem(node, leaf, .009f, Bark, 3);
                else Triangle(node, leaf, node + Vector3.up * .026f, Leaf);
                last = node;
                var tint = Color.Lerp(new Color(.05f,.118f,.018f),new Color(.22f,.26f,.049f), Range(0,1));
                for (int j = -2; j <= 2; j++)
                {
                    if (distant && j % 2 != 0) continue;
                    float angle = sign * .92f + j * .62f;
                    var axis = new Vector3(Mathf.Sin(angle), -Mathf.Cos(angle), .39f);
                    var across = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), .08f);
                    Blade(leaf, axis * (.23f - .04f * Mathf.Abs(j)), across * (distant ? .093f : .052f), tint, distant);
                }
            }
        }

        private void Tree(bool distant, bool birch)
        {
            var bark = birch ? new Color(.34f,.308f,.258f) : Bark;
            Vector3 baseFork = new Vector3(.09f,birch ? 2.16f : 1.38f,.08f);
            Vector3 crown = new Vector3(-.17f,birch ? 5.82f : 3.82f,.25f);
            Stem(Vector3.zero,baseFork,birch ? .101f : .155f,bark,7);
            Stem(baseFork,crown,birch ? .075f : .108f,bark,5);
            for (int b = 0; b < 15; b++)
            {
                float t = b / 15f;
                Vector3 direction = Radial(b * 2.4f);
                Vector3 fork = Vector3.Lerp(baseFork,crown,t);
                float reach = birch ? .93f - .68f * t : 1.55f - .96f * t * t;
                Vector3 end = fork + direction * reach + Vector3.up * (birch ? .84f : 1.03f + .8f * t);
                Stem(fork,end,.053f,bark,3);
                Color shade = Color.Lerp(new Color(.026f,.077f,.013f),birch ? new Color(.19f,.29f,.067f) : Leaf,t);
                // Leaves on a shoot share one twig. The distant mesh combines the spray into a fan.
                const int count = 18;
                for (int i = 0; i < count; i++)
                {
                    Vector3 dir = Radial(i * 2.4f + b) + Vector3.up * Range(-.79f,.95f);
                    Vector3 side = Vector3.Cross(dir,Vector3.up);
                    Vector3 start = end + dir * Range(.19f,.59f);
                    if (birch) start.y -= .29f;
                    Color color = shade * Range(.63f,1.55f);
                    if (distant)
                    {
                        if (i % 3 == 2) continue;
                        Triangle(end, start + side * .4f, start + dir * .58f, color);
                        Triangle(end, start + dir * .58f, start - side * .4f, color * .77f);
                        continue;
                    }
                    Stem(end, start, .014f, Bark, 3);
                    for (int j = -2; j <= 2; j++)
                    {
                        float angle = j * .67f;
                        Vector3 leaf = dir * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                        Vector3 across = side * Mathf.Cos(angle) - dir * Mathf.Sin(angle);
                        float size = .151f + .048f * Mathf.Sin(i * 4.7f + b + j);
                        Blade(start, (leaf * 2.1f - Vector3.up * (birch ? 1.12f : .15f)) * size,
                            across * (birch ? size * .74f : size), color * (1 + .09f * j), false);
                    }
                }
            }
        }
    }
}
