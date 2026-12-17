using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class CollapseView
    {
        private sealed class Piece
        {
            public Transform Root;
            public Vector3 Pivot;
            public int Distance, Level, Count;
            public float Side;
        }

        private readonly List<Piece> pieces = new();
        private readonly BlockMesh[,] parts;
        private readonly GameObject group;

        public CollapseView(WorldSite view)
        {
            var site = view.Placement;
            group = new GameObject("Collapse / v1") { hideFlags = HideFlags.DontSave };
            group.transform.SetParent(view.transform, false);
            group.SetActive(false);
            parts = new BlockMesh[StructurePlan.Bays(site), site.Floors];
        }

        public BlockMesh Part(int bay, int floor) => parts[bay, floor] ??= new BlockMesh();

        public void Build(Site site, Paint wall, int slot, Material[] palette, List<Mesh> owned)
        {
            int bays = StructurePlan.Bays(site);
            float width = (site.Width - 1.4f) / bays;
            float depth = site.Depth - 1.4f;
            bool left = (site.Variant & 1) == 0;
            for (int bay = 0; bay < bays; bay++)
            {
                int first = StructurePlan.RemainingFloors(site, bay);
                float x = (bay + .5f - bays * .5f) * width;
                for (int floor = first; floor < site.Floors; floor++)
                {
                    float bottom = .6f + floor * 3.2f;
                    var pivot = StreetGeometry.Pivot(site, bay, floor);
                    var part = Part(bay, floor);
                    // Keep the outer elevation but expose dark rooms and floor edges at the split.
                    float side = left ? -1 : 1;
                    part.Box(Paint.Interior, x, bottom + 1.6f, 0, width - .32f, 3.2f, depth - .25f);
                    part.Box(Paint.Stone, x, bottom + .09f, 0, width, .18f, depth + .12f);
                    for (int sign = -1; sign <= 1; sign += 2)
                        part.Box(wall, x, bottom + 1.69f, sign * (depth / 2 - .09f), width - .008f, 3.02f, .18f);
                    if (bay == (left ? 0 : bays - 1))
                        part.Box(wall, x + side * (width / 2 - .1f), bottom + 1.69f, 0, .2f, 3.02f, depth - .36f);
                    else
                        for (int k = -2; k <= 2; k++)
                            part.Box(Paint.Concrete, x + side * (width / 2 - .13f), bottom + 1.69f,
                                k * (depth - .8f) / 4, .25f, 3.02f, .31f);
                    if (floor == site.Floors - 1)
                        part.Box(Paint.Ivory, x, bottom + 3.2f, 0, width, .42f, depth + .54f);

                    var child = new GameObject($"Bay {bay} / Floor {floor + 1}") { hideFlags = HideFlags.DontSave };
                    child.transform.SetParent(group.transform, false);
                    var mesh = part.Finish(child.name, palette, slot, out var mats);
                    owned.Add(mesh);
                    var vertices = mesh.vertices;
                    for (int i = 0; i < vertices.Length; i++) vertices[i] -= pivot;
                    mesh.vertices = vertices;
                    mesh.RecalculateBounds();
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    child.AddComponent<MeshRenderer>().sharedMaterials = mats;
                    pieces.Add(new Piece
                    {
                        Root = child.transform, Pivot = pivot, Side = side,
                        Level = floor - first, Count = site.Floors - first,
                        Distance = left ? bay : bays - 1 - bay
                    });
                    parts[bay, floor] = null;
                }
            }
        }

        public void Evaluate(double elapsed)
        {
            bool active = elapsed >= 0 && elapsed < CollapseSequence.Duration;
            if (group.activeSelf != active) group.SetActive(active);
            if (!active) return;
            foreach (var piece in pieces)
            {
                float t = (float)CollapseSequence.Progress(elapsed, piece.Distance, piece.Level, piece.Count);
                var go = piece.Root.gameObject;
                if (go.activeSelf != (t < 1)) go.SetActive(t < 1);
                float swing = Mathf.Sin(t * Mathf.PI);
                var offset = new Vector3(piece.Side * .34f * swing, -3.2f * (piece.Level + 1) * t, .13f * swing);
                piece.Root.SetLocalPositionAndRotation(piece.Pivot + offset,
                    Quaternion.Euler((piece.Level % 2 == 0 ? 3 : -3) * swing, piece.Side * swing,
                        -piece.Side * (10 + 3 * piece.Level) * swing));
            }
        }
    }
}
