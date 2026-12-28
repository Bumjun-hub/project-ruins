using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class StreetImpactView
    {
        private sealed class Source
        {
            public StreetImpactPlan Plan;
            public WorldSite Building;
            public double Elapsed;
            public double FirstSway = double.PositiveInfinity, EndSway = double.NegativeInfinity;
            public MeshRenderer Dust;
            public readonly List<(StreetSpill spill, Transform root)> Chunks = new();
        }

        private sealed class Receiver
        {
            public WorldSite Site;
            public Vector3 Position;
            public Quaternion Rotation;
            public MeshRenderer[] Renderers;
            public readonly List<(Source source, StreetHit hit)> Hits = new();
            public Vector4 Previous;
            public Vector2 PreviousSway;
        }

        private readonly List<Source> sources = new();
        private readonly List<Receiver> objects = new();
        private readonly List<(Source source, StreetHit hit)>[] plants;
        public bool PlantsMoving { get; private set; }
        private readonly MaterialPropertyBlock properties = new();
        private static readonly int Impact = Shader.PropertyToID("_StreetImpact");
        private static readonly int Elapsed = Shader.PropertyToID("_Elapsed");

        public StreetImpactView(Transform parent, List<Site> sites, List<WorldSite> views, List<Plant> vegetation,
            Material[] palette, Material dust, List<Mesh> owned)
        {
            foreach (var view in views)
            {
                if (view.Placement.Floors == 0) continue;
                var source = new Source { Plan = new StreetImpactPlan(view.Placement, sites), Building = view };
                sources.Add(source);
                BuildSpills(source, parent, palette, dust, owned);
            }
            foreach (var view in views)
            {
                var site = view.Placement;
                if (site.Surface || site.Floors != 0) continue;
                var receiver = new Receiver
                {
                    Site = view, Position = view.transform.localPosition, Rotation = view.transform.localRotation,
                    Renderers = view.GetComponentsInChildren<MeshRenderer>(true)
                };
                foreach (var source in sources)
                {
                    var hit = source.Plan.At(site.X, site.Z);
                    if (hit.Strength > 0) receiver.Hits.Add((source, hit));
                }
                if (receiver.Hits.Count > 0) objects.Add(receiver);
            }

            plants = new List<(Source, StreetHit)>[vegetation.Count];
            for (int i = 0; i < vegetation.Count; i++)
            {
                var plant = vegetation[i];
                if (plant.Kind is PlantKind.Vine or PlantKind.StreetTree) continue;
                foreach (var source in sources)
                {
                    var hit = source.Plan.At(plant.X, plant.Z);
                    if (hit.Strength <= 0) continue;
                    (plants[i] ??= new()).Add((source, hit));
                    source.FirstSway = System.Math.Min(source.FirstSway, hit.Arrival);
                    source.EndSway = System.Math.Max(source.EndSway, hit.Last + StreetHit.SwayDuration);
                }
            }
        }

        private static void BuildSpills(Source source, Transform parent, Material[] palette, Material dust, List<Mesh> owned)
        {
            var bursts = new ImpactMesh();
            var group = new GameObject(source.Plan.Id + " - street debris") { hideFlags = HideFlags.DontSave };
            group.transform.SetParent(parent, false);
            foreach (var spill in source.Plan.Spills)
            {
                var part = new BlockMesh();
                var rng = new System.Random(spill.Variant);
                float Random() => (float)rng.NextDouble();
                // Flat undersides keep the broken concrete grounded after the last bounce.
                for (int j = 0; j < 9; j++)
                {
                    var centre = Quaternion.Euler(0, Random() * 360, 0) * Vector3.forward * (j == 0 ? 0 : .24f + Random() * .23f);
                    float radius = j == 0 ? .23f + .13f * Random() : .04f + Random() * .10f;
                    float height = radius * (.42f + Random() * .67f);
                    var tint = j % 3 == 0 ? Paint.Concrete : Paint.Stone;
                    Vector3 top = centre + Vector3.up * height;
                    var angle = Quaternion.Euler(0, Random() * 360, 0);
                    var a = centre + angle * Vector3.right * radius;
                    var capA = top + (a - centre) * .71f;
                    Vector3 first = a, capFirst = capA;
                    for (int k = 1; k <= 5; k++)
                    {
                        var axis = angle * Quaternion.Euler(0, k * 72, 0) * Vector3.right;
                        var b = k == 5 ? first : centre + axis * (radius * (.55f + Random() * .45f));
                        var capB = k == 5 ? capFirst : centre + (b - centre) * (.46f + Random() * .5f)
                            + Vector3.up * height * (.37f + Random() * .74f);
                        part.Quad(tint, a, b, capB, capA);
                        part.Triangle(tint, capA, capB, top);
                        part.Triangle(tint, b, a, centre);
                        a = b;
                        capA = capB;
                    }
                }
                var go = new GameObject("Fallen concrete") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(group.transform, false);
                var mesh = part.Finish(go.name, palette, 0, out var materials);
                owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                go.SetActive(false);
                source.Chunks.Add((spill, go.transform));
                var point = new Vector3(spill.EndX, spill.EndY + .14f, spill.EndZ);
                var dir = new Vector3(spill.EndX - spill.X, 0, spill.EndZ - spill.Z).normalized;
                bursts.Ground((float)spill.Contact, point, dir, spill.Variant);
            }
            if (!dust || source.Chunks.Count == 0) return;
            var cloud = bursts.Finish();
            owned.Add(cloud);
            group.AddComponent<MeshFilter>().sharedMesh = cloud;
            source.Dust = group.AddComponent<MeshRenderer>();
            source.Dust.sharedMaterial = dust;
            source.Dust.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public Vector2 Sway(int index)
        {
            Vector2 sum = default;
            if (plants[index] != null)
                foreach (var (source, hit) in plants[index])
                    if (source.Elapsed >= hit.Arrival && source.Elapsed < hit.Last + StreetHit.SwayDuration)
                        sum += new Vector2(hit.X, hit.Z) * hit.Sample(source.Elapsed).sway;
            return Vector2.ClampMagnitude(sum, 1);
        }

        public void Evaluate(double year)
        {
            PlantsMoving = false;
            foreach (var source in sources)
            {
                double time = year - source.Building.Structure.CollapseYear;
                double previous = source.Elapsed;
                source.Elapsed = time;
                PlantsMoving |= time >= source.FirstSway && time < source.EndSway;
                if (source.Dust)
                {
                    source.Dust.enabled = time >= 0 && time < CollapseSequence.Duration;
                    if (source.Dust.enabled)
                    {
                        properties.Clear();
                        properties.SetFloat(Elapsed, (float)time);
                        source.Dust.SetPropertyBlock(properties);
                    }
                }
                foreach (var (spill, root) in source.Chunks)
                {
                    bool visible = time >= spill.Start;
                    if (visible != root.gameObject.activeSelf) root.gameObject.SetActive(visible);
                    if (!visible)
                    {
                        if (previous >= spill.Start) root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        continue;
                    }
                    if (time >= spill.Contact + .28 && previous >= spill.Contact + .28) continue;
                    float t = Mathf.Clamp01((float)((time - spill.Start) / (spill.Contact - spill.Start)));
                    float rebound = Mathf.Clamp01((float)(time - spill.Contact) * 3.6f);
                    float lift = 4 * rebound * (1 - rebound);
                    var from = new Vector3(spill.X, spill.Y, spill.Z);
                    var to = new Vector3(spill.EndX, spill.EndY, spill.EndZ);
                    var p = Vector3.Lerp(from, to, t);
                    if (t >= 1) p = to;
                    p.y += (from.y - to.y + .65f) * t * (1 - t) + .19f * lift;
                    root.SetLocalPositionAndRotation(p, Quaternion.Euler(360 * t + 12 * lift, spill.Variant % 360 + 180 * t, 0));
                }
            }
            foreach (var target in objects) Apply(target);
        }

        private void Apply(Receiver target)
        {
            Vector2 sway = default, direction = default;
            float damage = 0, dust = 0;
            foreach (var (source, hit) in target.Hits)
            {
                var result = hit.Sample(source.Elapsed);
                var outward = new Vector2(hit.X, hit.Z);
                sway += outward * result.sway;
                dust = Mathf.Max(dust, result.dust);
                if (result.damage <= damage) continue;
                damage = result.damage;
                direction = outward;
            }
            var kind = target.Site.Placement.Kind;
            bool tree = kind == SiteKind.Tree;
            var data = tree ? new Vector4(sway.x, sway.y, 0, dust) : new Vector4(direction.x, direction.y, damage, dust);
            if (target.Previous.Equals(data) && target.PreviousSway.Equals(sway)) return;
            target.Previous = data;
            target.PreviousSway = sway;
            properties.Clear();
            properties.SetVector(Impact, data);
            foreach (var renderer in target.Renderers)
                renderer.SetPropertyBlock(data.Equals(Vector4.zero) ? null : properties);
            if (tree) return;

            var push = new Vector3(direction.x, 0, direction.y) * damage;
            var pulse = new Vector3(sway.x, 0, sway.y);
            float slide = kind switch { SiteKind.Bin => .65f, SiteKind.Bench => .25f, _ => 0 };
            float bend = kind switch { SiteKind.Signal => 9, SiteKind.Lamp => 16, _ => 0 };
            var motion = push * bend + pulse * (bend > 0 ? 7 : 1.6f);
            var rotation = Quaternion.Euler(motion.z, 0, -motion.x);
            target.Site.transform.SetLocalPositionAndRotation(target.Position + push * slide, rotation * target.Rotation);
        }
    }
}
