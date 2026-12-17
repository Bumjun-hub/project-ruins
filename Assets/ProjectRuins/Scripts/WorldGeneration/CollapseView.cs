using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class CollapseView
    {
        private sealed class Cell
        {
            public Transform Slab, SideWall, EndWall, Debris;
            public Vector3 Pivot, SideFoot, EndFoot;
            public int Distance, Level, Count;
            public double Delay;
            public float Side, End, Twist, Layer;
        }

        private readonly List<Cell> cells = new();
        private readonly Dictionary<(int bay, int floor, int face, int row), BlockMesh> walls = new();
        private readonly BlockMesh[,] roof;
        private readonly GameObject group, rubble;
        private readonly int rows;
        private readonly float depth;

        public CollapseView(WorldSite view)
        {
            var site = view.Placement;
            group = new GameObject("Collapse") { hideFlags = HideFlags.DontSave };
            group.transform.SetParent(view.transform, false);
            group.SetActive(false);
            rubble = new GameObject("Landings") { hideFlags = HideFlags.DontSave };
            rubble.transform.SetParent(view.transform, false);
            rubble.SetActive(false);
            rows = CollapseSequence.Rows(site);
            depth = site.Depth - 1.4f;
            roof = new BlockMesh[StructurePlan.Bays(site), rows];
        }

        public BlockMesh Wall(int bay, int floor, int face, int window)
        {
            int row = face switch { 0 => 0, 1 => rows - 1 - window, 2 => rows - 1, _ => window };
            var key = (bay, floor, face, row);
            if (!walls.TryGetValue(key, out var mesh)) walls.Add(key, mesh = new BlockMesh());
            return mesh;
        }

        public void Roof(int bay, Paint paint, float x, float y, float z, float width, float height, float length)
        {
            for (int row = 0; row < rows; row++)
            {
                float front = z - length * .5f, back = z + length * .5f;
                if (row > 0) front = Mathf.Max(front, row * depth / rows - depth * .5f);
                if (row + 1 < rows) back = Mathf.Min(back, (row + 1) * depth / rows - depth * .5f);
                if (back - front < .0001f) continue;
                var slab = roof[bay, row] ??= new BlockMesh();
                slab.Box(paint, x, y, (front + back) * .5f, width, height, back - front);
            }
        }

        public void Build(Site site, Paint wall, int slot, Material[] palette, List<Mesh> owned)
        {
            Transform Make(string name, GameObject parent, BlockMesh part, Vector3 pivot)
            {
                var child = new GameObject(name) { hideFlags = HideFlags.DontSave };
                child.transform.SetParent(parent.transform, false);
                var mesh = part.Finish(name, palette, slot, out var mats);
                owned.Add(mesh);
                if (pivot != Vector3.zero)
                {
                    var vertices = mesh.vertices;
                    for (int i = 0; i < vertices.Length; i++) vertices[i] -= pivot;
                    mesh.vertices = vertices;
                    mesh.RecalculateBounds();
                }
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                child.AddComponent<MeshRenderer>().sharedMaterials = mats;
                return child.transform;
            }

            int bays = StructurePlan.Bays(site);
            float width = (site.Width - 1.4f) / bays;
            float length = depth / rows;
            bool left = (site.Variant & 1) == 0;
            for (int bay = 0; bay < bays; bay++)
            {
                int first = StructurePlan.RemainingFloors(site, bay);
                int distance = left ? bay : bays - 1 - bay;
                for (int row = 0; row < rows; row++)
                for (int floor = first; floor < site.Floors; floor++)
                {
                    var centre = StreetGeometry.Pivot(site, bay, floor);
                    centre.z = (row + .5f - rows * .5f) * length;
                    float x = centre.x, z = centre.z, bottom = centre.y - 1.6f;
                    int variant = CollapseSequence.CellVariant(site, bay, row, floor);
                    string id = $"Bay {bay} - Row {row} - Floor {floor + 1}";
                    var cell = new Cell
                    {
                        Level = floor - first, Count = site.Floors - first, Distance = distance,
                        Delay = CollapseSequence.Delay(site, bay, row),
                        Layer = CollapseSequence.LayerHeight(site, bay, row),
                        Side = left ? -1 : 1, End = row == 0 ? -1 : 1,
                        Twist = (variant % 21 - 10) * .1f,
                        Pivot = centre + Vector3.up * 1.6f
                    };

                    // One ceiling slab per room. The two exterior faces hinge independently.
                    bool top = floor == site.Floors - 1;
                    var slab = top ? roof[bay, row] : new BlockMesh();
                    slab.Box(Paint.Stone, x, bottom + 3.10f, z, width, .20f, length);
                    slab.Box(Paint.Interior, x, bottom + 2.94f, z, width - .16f, .12f, length - .16f);
                    cell.Slab = Make(id, group, slab, cell.Pivot);
                    if (top) roof[bay, row] = null;

                    cell.SideFoot = new Vector3(x + cell.Side * (width * .5f - .09f), bottom, z);
                    if (distance == 0)
                    {
                        var panel = walls[(bay, floor, left ? 1 : 3, row)];
                        panel.Box(wall, cell.SideFoot.x, bottom + 1.5f, z, .18f, 3, length);
                        cell.SideWall = Make(id + " - Side", group, panel, cell.SideFoot);
                    }
                    else
                    {
                        var support = new BlockMesh();
                        support.Box(Paint.Concrete, cell.SideFoot.x, bottom + 1.5f, z, .24f, 3, .28f);
                        support.Box(Paint.Interior, cell.SideFoot.x, bottom + 1.5f, z, .1f, 3, length - .2f);
                        cell.SideWall = Make(id + " - Pier", group, support, cell.SideFoot);
                    }
                    if (row == 0 || row == rows - 1)
                    {
                        var panel = walls[(bay, floor, row == 0 ? 0 : 2, row)];
                        cell.EndFoot = new Vector3(x, bottom, z + cell.End * (length * .5f - .09f));
                        panel.Box(wall, x, bottom + 1.5f, cell.EndFoot.z, width, 3, .18f);
                        cell.EndWall = Make(id + " - End", group, panel, cell.EndFoot);
                    }

                    var pile = new BlockMesh();
                    RuinGeometry.Landing(pile, wall, width, length, variant, top, cell.Layer);
                    cell.Debris = Make(id, rubble, pile, Vector3.zero);
                    cell.Debris.localPosition = new Vector3(x, first * 3.2f + .84f + cell.Level * cell.Layer, z);
                    cells.Add(cell);
                }
            }
            walls.Clear();
        }

        public void Evaluate(double elapsed, DamageStage stage)
        {
            bool partial = stage == DamageStage.PartialCollapse;
            bool active = partial && elapsed < CollapseSequence.Duration;
            if (!active && !group.activeSelf && rubble.activeSelf == partial) return;
            if (rubble.activeSelf != partial) rubble.SetActive(partial);
            if (group.activeSelf != active) group.SetActive(active);
            if (!partial) return;
            foreach (var cell in cells)
            {
                double time = elapsed - cell.Delay;
                float t = (float)CollapseSequence.Progress(time, cell.Distance, cell.Level, cell.Count);
                bool landed = t >= 1;
                Show(cell.Debris, landed);
                Show(cell.Slab, !landed);
                Show(cell.SideWall, !landed);
                if (cell.EndWall) Show(cell.EndWall, !landed);

                // The foot follows the slab below. As clearance closes, rotate rigid panels
                // inward instead of scaling the windows and balcony rails flat.
                float below = cell.Level == 0 ? 0 :
                    (float)CollapseSequence.Progress(time, cell.Distance, cell.Level - 1, cell.Count);
                float spacing = 3.2f - cell.Layer;
                float drop = ((cell.Level + 1) * spacing - .24f) * t;
                float baseDrop = cell.Level == 0 ? 0 : (cell.Level * spacing - .24f) * below;
                float clearance = Mathf.Clamp01(1 - (drop - baseDrop) / 3.2f);
                float fold = Mathf.Acos(clearance) * Mathf.Rad2Deg;
                float swing = Mathf.Sin(t * Mathf.PI);
                var tilt = Quaternion.Euler((6 + 19 * cell.Twist) * swing, cell.Twist * 13 * swing,
                    -cell.Side * (11 - 12 * cell.Twist) * swing);
                var slip = new Vector3(cell.Side * .29f, 0, cell.Twist * .31f) * swing;
                cell.Slab.SetLocalPositionAndRotation(cell.Pivot + slip - Vector3.up * drop, tilt);
                cell.SideWall.SetLocalPositionAndRotation(cell.SideFoot - Vector3.up * baseDrop,
                    Quaternion.Euler(0, 0, cell.Side * fold));
                if (cell.EndWall)
                    cell.EndWall.SetLocalPositionAndRotation(cell.EndFoot - Vector3.up * baseDrop,
                        Quaternion.Euler(-cell.End * fold, 0, 0));
            }
        }

        private static void Show(Transform part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }
    }
}
