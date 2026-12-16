using System.Collections.Generic;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    internal enum Paint
    {
        Asphalt, Concrete, Ivory, Sand, Brick, Slate, Glass, Shadow, Yellow,
        Rust, Teal, Red, Green, Bark, Leaf, Olive, Moss, Blue, Cloud
    }

    // One mesh per logical site, one submesh per used colour. No primitive GameObjects per window.
    internal sealed class BlockMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly Dictionary<Paint, List<int>> indices = new Dictionary<Paint, List<int>>();

        public static Material[] CreatePalette(Material template)
        {
            string[] colors = { "44484A", "B6B2A7", "EDE9D9", "CCB291", "A8664B", "536467",
                "28404A", "252A2D", "EEB441", "C25831", "207572", "E4432B", "55C795",
                "674736", "607544", "8A9348", "3C6046", "537890", "B7CCD1" };
            var result = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var mat = new Material(template) { hideFlags = HideFlags.DontSave, name = ((Paint)i).ToString() };
                ColorUtility.TryParseHtmlString("#" + colors[i], out Color color);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", i == (int)Paint.Glass ? .58f : .16f);
                result[i] = mat;
            }
            return result;
        }

        private List<int> Triangles(Paint paint)
        {
            if (!indices.TryGetValue(paint, out var triangles))
                indices.Add(paint, triangles = new List<int>());
            return triangles;
        }

        // Rings run around the local Z axis. Flat ends form wheels, tapered ends form crowns.
        public void Round(Paint paint, Vector3 center, Vector3 radius, bool wheel = false)
        {
            List<int> triangles = Triangles(paint);
            const int sides = 12;
            int bands = wheel ? 3 : 6;
            Vector3 Point(int segment, int band)
            {
                float a = segment * (2 * Mathf.PI / sides);
                float lat = Mathf.PI * (band / (float)bands - .5f);
                float z = wheel ? (band < 2 ? -1 : 1) : Mathf.Sin(lat);
                float r = band == 0 || band == bands ? 0 : wheel ? 1 : Mathf.Cos(lat);
                return center + Vector3.Scale(radius, new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z));
            }

            for (int i = 0; i < sides; i++)
            for (int j = 0; j < bands; j++)
            {
                int k = vertices.Count;
                vertices.Add(Point(i, j));
                vertices.Add(Point(i + 1, j));
                vertices.Add(Point(i + 1, j + 1));
                vertices.Add(Point(i, j + 1));
                if (j != 0)
                {
                    triangles.Add(k);
                    triangles.Add(k + 1);
                    triangles.Add(k + 2);
                }
                if (j != bands - 1)
                {
                    triangles.Add(k);
                    triangles.Add(k + 2);
                    triangles.Add(k + 3);
                }
            }
        }

        public void Box(Paint paint, float x, float y, float z, float w, float h, float d,
            float yaw = 0, float tilt = 0)
        {
            Vector3 center = new Vector3(x, y, z);
            Quaternion rotation = Quaternion.Euler(0, yaw, tilt);
            Vector3 a = rotation * Vector3.right * (w / 2);
            Vector3 b = rotation * Vector3.up * (h / 2);
            Vector3 c = rotation * Vector3.forward * (d / 2);
            var triangles = Triangles(paint);

            void Face(Vector3 p, Vector3 u, Vector3 v)
            {
                int start = vertices.Count;
                vertices.Add(p - u - v);
                vertices.Add(p + u - v);
                vertices.Add(p + u + v);
                vertices.Add(p - u + v);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }

            Face(center + a, b, c);
            Face(center - a, c, b);
            Face(center + b, c, a);
            Face(center - b, a, c);
            Face(center + c, a, b);
            Face(center - c, b, a);
        }

        public Mesh Finish(string name, Material[] palette, out Material[] materials)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = indices.Count;
            materials = new Material[indices.Count];
            int i = 0;
            foreach (var pair in indices)
            {
                materials[i] = palette[(int)pair.Key];
                mesh.SetTriangles(pair.Value, i++);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
