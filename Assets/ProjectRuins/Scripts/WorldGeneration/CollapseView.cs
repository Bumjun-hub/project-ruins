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
            public Vector3 Pivot, SideFoot, EndFoot, Rest;
            public Cell Below;
            public Pane SidePane, EndPane;
            public CollapseSequence.Fall Fall;
            public float Side, End, Twist, Layer, Travel;
        }

        // Both meshes belong to the world. Seeking swaps the glass submesh without
        // rebuilding window frames or changing the number of moving parts.
        private sealed class Pane
        {
            private readonly MeshFilter filter;
            private readonly Mesh whole, broken;
            public Pane(MeshFilter filter, int index, List<Mesh> owned)
            {
                this.filter = filter;
                whole = filter.sharedMesh;
                broken = Object.Instantiate(whole);
                broken.hideFlags = HideFlags.DontSave;
                broken.SetTriangles(System.Array.Empty<int>(), index, false);
                owned.Add(broken);
            }

            public void ShowGlass(bool visible)
            {
                var mesh = visible ? whole : broken;
                if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
            }
        }

        private static readonly int Elapsed = Shader.PropertyToID("_Elapsed");
        private readonly MaterialPropertyBlock properties = new();
        private MeshRenderer impacts;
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

        public void Build(Site site, Paint wall, int slot, Material[] palette, List<Mesh> owned, Material impactMaterial)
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

            var bursts = new ImpactMesh();
            Pane PrepareFace(Transform face, Vector3 foot, Vector3 normal, float span, double release, int variant)
            {
                var materials = face.GetComponent<MeshRenderer>().sharedMaterials;
                int pane = System.Array.FindIndex(materials, m =>
                    m == palette[(int)Paint.Pane] || m == palette[(int)Paint.SkyPane]);
                // A stripped opening has neither an intact pane nor glass left around the rim.
                if (pane < 0 && System.Array.IndexOf(materials, palette[(int)Paint.Glass]) < 0) return null;
                var surface = foot + normal * .09f + Vector3.up * 1.65f;
                bursts.Fracture((float)release, surface, normal, span * .68f, pane >= 0, variant);
                return pane < 0 ? null : new Pane(face.GetComponent<MeshFilter>(), pane, owned);
            }
            Cell previous = null;
            int bays = StructurePlan.Bays(site);
            float width = (site.Width - 1.4f) / bays;
            float length = depth / rows;
            bool left = (site.Variant & 1) == 0;
            bool framed = site.Id == CollapseSequence.Pilot;
            var frame = framed ? new ShopFrame(site) : default;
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
                        Below = floor == first ? null : previous,
                        Fall = CollapseSequence.ForCell(site, bay, row, floor),
                        Layer = CollapseSequence.LayerHeight(site, bay, row),
                        Side = left ? -1 : 1, End = row == 0 ? -1 : 1,
                        Twist = (variant % 21 - 10) * .1f,
                        Pivot = centre + Vector3.up * 1.6f
                    };

                    // One ceiling slab per room. The two exterior faces hinge independently.
                    bool top = floor == site.Floors - 1;
                    var slab = top ? roof[bay, row] : new BlockMesh();
                    var support = distance == 0 ? walls[(bay, floor, left ? 1 : 3, row)] : new BlockMesh();
                    if (framed) frame.Room(slab, support, bay, row, floor, false);
                    else
                    {
                        slab.Box(Paint.Stone, x, bottom + 3.10f, z, width, .20f, length);
                        slab.Box(Paint.Interior, x, bottom + 2.94f, z, width - .16f, .12f, length - .16f);
                    }
                    cell.Slab = Make(id, group, slab, cell.Pivot);
                    if (top) roof[bay, row] = null;

                    cell.SideFoot = new Vector3(x + cell.Side * (width * .5f - .09f), bottom, z);
                    if (!framed && distance == 0)
                    {
                        support.Box(wall, cell.SideFoot.x, bottom + 1.5f, z, .18f, 3, length);
                    }
                    else if (!framed)
                    {
                        support.Box(Paint.Concrete, cell.SideFoot.x, bottom + 1.5f, z, .24f, 3, .28f);
                        support.Box(Paint.Interior, cell.SideFoot.x, bottom + 1.5f, z, .1f, 3, length - .2f);
                    }
                    cell.SideWall = Make(id + (distance == 0 ? " - Side" : " - Pier"), group, support, cell.SideFoot);
                    if (row == 0 || row == rows - 1)
                    {
                        var panel = walls[(bay, floor, row == 0 ? 0 : 2, row)];
                        cell.EndFoot = new Vector3(x, bottom, z + cell.End * (length * .5f - .09f));
                        if (!framed) panel.Box(wall, x, bottom + 1.5f, cell.EndFoot.z, width, 3, .18f);
                        cell.EndWall = Make(id + " - End", group, panel, cell.EndFoot);
                    }

                    if (framed && impactMaterial)
                    {
                        if (distance == 0)
                            cell.SidePane = PrepareFace(cell.SideWall, cell.SideFoot, Vector3.right * cell.Side,
                                length, cell.Fall.Release, variant);
                        if (cell.EndWall)
                            cell.EndPane = PrepareFace(cell.EndWall, cell.EndFoot, Vector3.forward * cell.End,
                                width, cell.Fall.Release, variant ^ 0x31543);
                    }
                    int level = floor - first;
                    cell.Rest = new Vector3(x, first * 3.2f + .84f + level * cell.Layer, z);
                    cell.Travel = cell.Pivot.y - (cell.Rest.y + cell.Layer);
                    Vector3 normal = Vector3.right * cell.Side;
                    if (cell.EndWall) normal = (normal + Vector3.forward * cell.End).normalized;
                    var edge = cell.Pivot + normal * (width * .48f);
                    var contact = cell.Rest + normal * (width * .45f) + Vector3.up * cell.Layer;
                    if (framed)
                    {
                        var (position, rotation) = PlateAt(cell, cell.Fall.Impact);
                        // Use the downhill corner at first touch, not the centre of the final pile.
                        var up = Quaternion.Inverse(rotation) * Vector3.up;
                        var corner = new Vector3(-Mathf.Sign(up.x) * width * .5f, top ? -.21f : 0,
                            -Mathf.Sign(up.z) * length * .5f);
                        contact = position + rotation * corner;
                    }
                    bursts.Add(cell.Fall, edge, contact, normal, variant, level);
                    var pile = new BlockMesh();
                    RuinGeometry.Landing(pile, wall, width, length, variant, top, cell.Layer,
                        framed ? contact - cell.Rest : Vector3.zero, cell.SidePane != null || cell.EndPane != null);
                    cell.Debris = Make(id, rubble, pile, Vector3.zero);
                    cell.Debris.localPosition = cell.Rest;
                    cells.Add(cell);
                    previous = cell;
                }
            }
            walls.Clear();
            if (impactMaterial)
            {
                var go = new GameObject("Slab impacts") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(group.transform.parent, false);
                Mesh burstMesh = bursts.Finish();
                owned.Add(burstMesh);
                go.AddComponent<MeshFilter>().sharedMesh = burstMesh;
                impacts = go.AddComponent<MeshRenderer>();
                impacts.sharedMaterial = impactMaterial;
                impacts.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                impacts.enabled = false;
            }
        }

        public void Evaluate(double elapsed, DamageStage stage)
        {
            bool partial = stage == DamageStage.PartialCollapse;
            bool active = partial && elapsed < CollapseSequence.Duration;
            if (!active && !group.activeSelf && rubble.activeSelf == partial) return;
            if (rubble.activeSelf != partial) rubble.SetActive(partial);
            if (group.activeSelf != active) group.SetActive(active);
            if (impacts)
            {
                impacts.enabled = active;
                if (active)
                {
                    properties.SetFloat(Elapsed, (float)elapsed);
                    impacts.SetPropertyBlock(properties);
                }
            }
            if (!partial) return;
            foreach (var cell in cells)
            {
                bool landed = elapsed >= cell.Fall.Settled;
                cell.SidePane?.ShowGlass(elapsed < cell.Fall.Release);
                cell.EndPane?.ShowGlass(elapsed < cell.Fall.Release);
                Show(cell.Debris, landed);
                Show(cell.Slab, !landed);
                Show(cell.SideWall, !landed);
                if (cell.EndWall) Show(cell.EndWall, !landed);

                if (landed)
                {
                    // A short kick, then settle. Never lift the entire rubble pile together.
                    float phase = Mathf.Clamp01((float)(elapsed - cell.Fall.Settled) / .36f);
                    float kick = phase * (1 - phase) * (1 - phase);
                    cell.Debris.localPosition = cell.Rest + Vector3.up * (.64f * kick);
                    cell.Debris.localRotation = Quaternion.Euler(14 * kick * cell.Twist, 0, -11 * kick * cell.Side);
                }
                else cell.Debris.SetLocalPositionAndRotation(cell.Rest, Quaternion.identity);

                var (seat, tilt) = PlateAt(cell, elapsed);
                cell.Slab.SetLocalPositionAndRotation(seat, tilt);

                Hinge(cell, cell.SideWall, cell.SideFoot, Vector3.forward * cell.Side, elapsed);
                if (cell.EndWall) Hinge(cell, cell.EndWall, cell.EndFoot, Vector3.left * cell.End, elapsed);
            }
        }

        private static (Vector3 position, Quaternion rotation) PlateAt(Cell cell, double elapsed)
        {
            if (cell.Fall.Baked)
            {
                var pose = cell.Fall.SamplePlate(elapsed);
                return (cell.Pivot + new Vector3(pose.X, -cell.Travel * pose.Drop, pose.Z),
                    new Quaternion(pose.Qx, pose.Qy, pose.Qz, pose.Qw));
            }
            float t = (float)cell.Fall.Displacement(elapsed);
            float strain = Mathf.SmoothStep(0, 1, (float)(elapsed - cell.Fall.Release + .29) / .29f);
            float sag = strain * (1 - t);
            float swing = Mathf.Sin(t * Mathf.PI);
            float lean = swing + .095f * sag;
            var tilt = Quaternion.Euler((6 + 19 * cell.Twist) * lean, cell.Twist * 13 * swing,
                -cell.Side * (11 - 12 * cell.Twist) * lean);
            var slip = new Vector3(cell.Side * .29f, 0, cell.Twist * .31f) * swing;
            return (cell.Pivot + slip - Vector3.up * (cell.Travel * t + .075f * sag), tilt);
        }

        private static void Hinge(Cell cell, Transform wall, Vector3 foot, Vector3 axis, double elapsed)
        {
            // The two edges of a tilted slab close at different times. Take the actual
            // clear height at this face, using the lower storey already sampled this tick.
            Vector3 rim = foot - (cell.Pivot - 3.2f * Vector3.up);
            Vector3 support = foot;
            var below = cell.Below;
            if (below != null)
                support = elapsed < below.Fall.Settled
                    ? below.Slab.localPosition + below.Slab.localRotation * rim
                    : below.Rest + Vector3.up * below.Layer + rim;
            Vector3 ceiling = cell.Slab.localPosition + cell.Slab.localRotation * rim;
            float clearance = Mathf.Clamp01((ceiling.y - support.y) / 3.2f);
            float fold = Mathf.Acos(clearance) * Mathf.Rad2Deg * Mathf.SmoothStep(0, 1, (1 - clearance) * 6);
            // Once the joints shear, the foot slips towards the void and the face twists.
            float shear = 1 - Mathf.SmoothStep(0, 1, clearance);
            float twist = cell.Twist * shear;
            support += axis * (.24f * twist) + Vector3.Cross(axis, Vector3.up) * (.18f * shear);
            wall.SetLocalPositionAndRotation(support, Quaternion.AngleAxis(16 * twist, Vector3.up) *
                Quaternion.AngleAxis(fold, axis));
        }

        private static void Show(Transform part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }
    }
}
