using System.Collections.Generic;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ProjectRuins.Editor")]

namespace ProjectRuins.WorldGeneration
{
    // Values are shared with StreetSurface.shader and its material Inspector.
    public enum StreetFinish { Asphalt, Paint, Paving, Facade, Window, Canopy, Metal, Glass, Wood, Lamp }

    internal enum Paint
    {
        Asphalt, Concrete, Ivory, Sand, Brick, Slate, Glass, Shadow, Yellow,
        Rust, Teal, Red, Green, Bark, Leaf, Olive, Moss, Blue, Cloud,
        Stripe, CenterLine, Paving, Limestone, Pane, SkyPane, BodySand, Timber, Tire, Curb, Grate, ShopGlass, Stone, EntryGlass, Interior, Frosted, District, Plaster
    }

    // One mesh per logical site, one submesh per used colour. No primitive GameObjects per window.
    internal sealed class BlockMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<(int start, float variation)> windowFaces = new();
        private List<Vector2> sections;
        private Vector2 section;

        // Mark a run of complete primitives. Keep the building batched until a piece needs to move.
        public void Section(int bay, int floor)
        {
            sections ??= new List<Vector2>();
            while (sections.Count < vertices.Count) sections.Add(section);
            section = new Vector2(bay, floor);
        }
        private readonly Dictionary<Paint, List<int>> indices = new Dictionary<Paint, List<int>>();

        private static StreetFinish? FinishFor(Paint paint) => paint switch
        {
            Paint.Asphalt => StreetFinish.Asphalt,
            Paint.Stripe or Paint.CenterLine => StreetFinish.Paint,
            Paint.Paving => StreetFinish.Paving,
            Paint.District or Paint.Brick or Paint.Sand or Paint.Limestone or Paint.Concrete or Paint.Curb or Paint.Stone or Paint.Interior or Paint.Plaster => StreetFinish.Facade,
            Paint.Pane or Paint.SkyPane or Paint.ShopGlass or Paint.EntryGlass => StreetFinish.Window,
            Paint.Leaf or Paint.Olive or Paint.Moss => StreetFinish.Canopy,
            Paint.Rust or Paint.Teal or Paint.Blue or Paint.Slate or Paint.BodySand or
                Paint.Shadow or Paint.Yellow or Paint.Ivory or Paint.Cloud or Paint.Grate => StreetFinish.Metal,
            Paint.Glass or Paint.Frosted => StreetFinish.Glass,
            Paint.Timber or Paint.Bark => StreetFinish.Wood,
            Paint.Red or Paint.Green => StreetFinish.Lamp,
            _ => null
        };

        public static Material[] CreatePalette(Material template, Shader streetShader)
        {
            string[] colors = { "484947", "A69F93", "D9D4C8", "BFA78D", "935D47", "505C5D",
                "253844", "272829", "DEAA48", "AA5031", "21615D", "F14028", "55C795",
                "674736", "5D7044", "878543", "415C40", "52677A", "9EB1B4",
                "D4CCB5", "DBA13B", "A49E91", "D1C9BA", "354552", "526573",
                "BFA78D", "935D47", "272829", "B9B5AC", "4E4D47", "283B42", "807C70", "23404B", "161618", "78979E", "A19D94", "79776B" };
            var result = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var finish = FinishFor((Paint)i);
                var mat = finish.HasValue && streetShader ? new Material(streetShader) : new Material(template);
                mat.hideFlags = HideFlags.DontSave;
                mat.name = ((Paint)i).ToString();
                if (finish.HasValue && streetShader)
                {
                    mat.SetFloat("_Finish", (int)finish.Value);
                    if (finish == StreetFinish.Canopy) mat.SetFloat("_Cull", 0);
                    mat.SetFloat("_Detail", (Paint)i switch
                    {
                        Paint.Brick => 1,
                        Paint.Limestone or Paint.Stone => 2,
                        Paint.Sand => 3,
                        Paint.Curb => 4,
                        Paint.ShopGlass => 5,
                        Paint.EntryGlass => 6,
                        Paint.District => 7,
                        _ => 0
                    });
                }
                ColorUtility.TryParseHtmlString("#" + colors[i], out Color color);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", finish == StreetFinish.Glass ? .68f : .19f);
                if (!streetShader && (i == (int)Paint.Green || i == (int)Paint.Red))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color.linear * 2.4f);
                }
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

        public void Triangle(Paint paint, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            var triangles = Triangles(paint);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        public void Quad(Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            var triangles = Triangles(paint);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        // Tapered limbs, pipes and brackets share the same local-space axis.
        public void Tube(Paint paint, Vector3 a, Vector3 b, float root, float tip, int sides = 6)
        {
            var frame = Quaternion.FromToRotation(Vector3.up, b - a);
            Vector3 previous = frame * Vector3.right;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                Vector3 next = frame * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Quad(paint, a + previous * root, b + previous * tip, b + next * tip, a + next * root);
                previous = next;
            }
        }

        public void Fixture(ProjectRuins.Simulation.CornerFixture item, bool stripped)
        {
            int start = vertices.Count;
            StreetFixtures.Build(this, item, stripped);
            var rotation = Quaternion.Euler(0, item.Turn * 90, 0);
            var offset = new Vector3(item.LocalX, ProjectRuins.Simulation.IntersectionPlan.CurbHeight, item.LocalZ);
            for (int i = start; i < vertices.Count; i++) vertices[i] = offset + rotation * vertices[i];
        }

        public void DistantTree(int variant, Vector3 position)
        {
            int start = vertices.Count;
            StreetTree.Build(this, variant, distant: true);
            for (int i = start; i < vertices.Count; i++) vertices[i] += position;
        }

        // A shallow lift separates paint from asphalt without a raised curb at the crossing.
        public void RoadMarking(Paint paint, float x, float z, float width, float depth, float yaw = 0)
        {
            const float thickness = .003f;
            Box(paint, x, thickness / 2, z, width, thickness, depth, yaw);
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
                if (paint is Paint.Pane or Paint.SkyPane or Paint.ShopGlass or Paint.EntryGlass) windowFaces.Add((start,
                    Mathf.Repeat(Vector3.Dot(center, new Vector3(.713f, .457f, .331f)), 1)));
                // Fit whole bays to each distant wall, leaving roof caps and parapets solid.
                if (paint == Paint.District && h > 3.2f && (u.y != 0 || v.y != 0))
                    windowFaces.Add((start, Mathf.Round((u.y != 0 ? d : w) / 2.85f)));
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

        public Mesh Finish(string name, Material[] palette, int slot, out Material[] materials, Vector3 pivot = default)
        {
            // Apply the hinge offset once, before the initial GPU upload.
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (pivot != Vector3.zero)
                for (int v = 0; v < vertices.Count; v++) vertices[v] -= pivot;
            mesh.SetVertices(vertices);
            var lookup = new Vector2[vertices.Count];
            System.Array.Fill(lookup, new Vector2(slot, 0));
            mesh.SetUVs(1, lookup);
            if (sections != null)
            {
                while (sections.Count < vertices.Count) sections.Add(section);
                mesh.SetUVs(2, sections);
            }
            if (windowFaces.Count > 0)
            {
                // Box faces can rotate 90 degrees. Keep the upper edge of each blind at V=1.
                var uv = new Vector3[vertices.Count];
                foreach (var (start, variation) in windowFaces)
                {
                    bool vertical = vertices[start + 1].y > vertices[start].y;
                    // A single value per pane keeps the blinds stable across the two triangles.
                    // Use the pane centre so removing detail at LOD1 never changes a blind.
                    var layer = new Vector3(0, 0, variation);
                    uv[start] = layer;
                    uv[start + 1] = layer + (vertical ? Vector3.up : Vector3.right);
                    uv[start + 2] = new Vector3(1, 1, variation);
                    uv[start + 3] = layer + (vertical ? Vector3.right : Vector3.up);
                }
                mesh.SetUVs(0, uv);
            }
            mesh.subMeshCount = indices.Count;
            materials = new Material[indices.Count];
            int i = 0;
            foreach (var pair in indices)
            {
                materials[i] = palette[(int)pair.Key];
                mesh.SetTriangles(pair.Value, i++, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
