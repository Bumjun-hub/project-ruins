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

        private readonly List<(Transform root, int distance, int count)> landings = new();
        private readonly List<Piece> pieces = new();
        private readonly BlockMesh[,] parts;
        private readonly GameObject group, rubble;

        public CollapseView(WorldSite view)
        {
            var site = view.Placement;
            group = new GameObject("Collapse") { hideFlags = HideFlags.DontSave };
            group.transform.SetParent(view.transform, false);
            group.SetActive(false);
            rubble = new GameObject("Landings") { hideFlags = HideFlags.DontSave };
            rubble.transform.SetParent(view.transform, false);
            rubble.SetActive(false);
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
                if (first == site.Floors) continue;
                int distance = left ? bay : bays - 1 - bay;
                var pile = new BlockMesh();
                RuinGeometry.Landing(pile, site, bay);
                var landing = new GameObject($"Landing {bay}") { hideFlags = HideFlags.DontSave };
                landing.transform.SetParent(rubble.transform, false);
                landing.transform.localPosition = new Vector3(x, first * 3.2f + .84f, 0);
                var debris = pile.Finish(landing.name, palette, slot, out var materials);
                owned.Add(debris);
                landing.AddComponent<MeshFilter>().sharedMesh = debris;
                landing.AddComponent<MeshRenderer>().sharedMaterials = materials;
                landings.Add((landing.transform, distance, site.Floors - first));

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

                    var child = new GameObject($"Bay {bay} - Floor {floor + 1}") { hideFlags = HideFlags.DontSave };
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
                        Distance = distance
                    });
                    parts[bay, floor] = null;
                }
            }
        }

        public void Evaluate(double elapsed, DamageStage stage)
        {
            bool partial = stage == DamageStage.PartialCollapse;
            bool active = partial && elapsed < CollapseSequence.Duration;
            bool updatePiles = partial && (!rubble.activeSelf || active || group.activeSelf);
            if (rubble.activeSelf != partial) rubble.SetActive(partial);
            if (updatePiles)
            {
                foreach (var (root, distance, count) in landings)
                {
                    float impact = (float)CollapseSequence.Progress(elapsed, distance, 0, count);
                    float last = (float)CollapseSequence.Progress(elapsed, distance, count - 1, count);
                    float height = Mathf.SmoothStep(0, 1, (impact - .64f) / .36f) * (.55f + .45f * last);
                    if (root.gameObject.activeSelf != (height > 0)) root.gameObject.SetActive(height > 0);
                    root.localScale = new Vector3(1, height, 1);
                }
            }
            if (group.activeSelf != active) group.SetActive(active);
            if (!active) return;
            foreach (var piece in pieces)
            {
                float t = (float)CollapseSequence.Progress(elapsed, piece.Distance, piece.Level, piece.Count);
                var go = piece.Root.gameObject;
                if (go.activeSelf != (t < 1)) go.SetActive(t < 1);
                // Compress the last storey of travel against the slab instead of clipping through it.
                float remaining = (1 - t) * (piece.Level + 1);
                float scale = Mathf.Clamp01(remaining);
                float swing = Mathf.Sin(t * Mathf.PI) * scale;
                float drop = 3.2f * (piece.Level + 1) * t - 1.6f * (1 - scale);
                var offset = new Vector3(piece.Side * .12f * swing, -drop + .24f * t, 0);
                piece.Root.localScale = new Vector3(1 - .09f * swing, scale, 1);
                piece.Root.SetLocalPositionAndRotation(piece.Pivot + offset,
                    Quaternion.Euler((piece.Level % 2 == 0 ? 1.4f : -1.4f) * swing, 0,
                        -piece.Side * (6 + piece.Level) * swing));
            }
        }
    }
}
