using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    // Artistic response to the first and last floor impacts, sampled in world years.
    public readonly struct StreetHit
    {
        public readonly float X, Z, Strength;
        public readonly double Arrival, Last;

        internal StreetHit(float x, float z, float strength, double arrival, double last)
        {
            X = x;
            Z = z;
            Strength = strength;
            Arrival = arrival;
            Last = last;
        }

        public (float damage, float sway, float dust) Sample(double elapsed)
        {
            if (!double.IsFinite(elapsed)) throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (elapsed <= Arrival || Strength == 0) return default;
            double age = elapsed - Arrival;
            double tail = elapsed - Last;
            static double Wave(double t) => t <= 0 || t >= 2 ? 0 :
                Math.Sin(t * 10.5) * Math.Exp(-1.95 * t) * (1 - t * .5);
            float sway = (float)(Wave(age) + .78 * Wave(tail)) * Strength;
            float damage = Strength * (float)(.68 * Math.Clamp(age / .32, 0, 1) + .32 * Math.Clamp(tail / .24, 0, 1));
            float dust = Strength * (float)(Math.Min(age * 3, 1) * Math.Clamp(1 - tail / 24, 0, 1));
            return (damage, sway, dust);
        }
    }

    public readonly struct StreetSpill
    {
        public readonly float X, Y, Z, EndX, EndY, EndZ;
        public readonly double Start, Contact;
        public readonly int Variant;

        internal StreetSpill(float x, float y, float z, float endX, float endZ, double start, int variant)
        {
            X = x; Y = y; Z = z;
            EndX = endX; EndZ = endZ;
            EndY = Math.Min(Math.Abs(endX), Math.Abs(endZ)) > 8 ? IntersectionPlan.CurbHeight : 0;
            Start = start;
            Contact = start + .31 * Math.Sqrt(y - EndY);
            Variant = variant;
        }
    }

    public sealed class StreetImpactPlan
    {
        public const int Version = 1;
        private readonly List<(float x, float z, float nx, float nz, float height, int count,
            double first, double last, int variant)> edges = new();
        private readonly List<StreetSpill> spills = new();
        private readonly List<Site> blockers = new();
        public IReadOnlyList<StreetSpill> Spills => spills;
        public string Id { get; }

        public StreetImpactPlan(Site site, IReadOnlyList<Site> sites)
        {
            if (sites == null) throw new ArgumentNullException(nameof(sites));
            if (site.Floors == 0) throw new ArgumentException("Expected a building.", nameof(site));
            Id = site.Id;
            foreach (var other in sites)
                if (other.Floors > 0 && other.Id != Id) blockers.Add(other);
            int bays = StructurePlan.Bays(site), rows = CollapseSequence.Rows(site);
            float width = site.Width - 1.4f, depth = site.Depth - 1.4f;
            int side = (site.Variant & 1) == 0 ? -1 : 1;
            for (int bay = 0; bay < bays; bay++)
            {
                int distance = side < 0 ? bay : bays - 1 - bay;
                int first = StructurePlan.RemainingFloors(site, bay);
                int count = site.Floors - first;
                if (count == 0) continue;
                for (int row = 0; row < rows; row++)
                {
                    if (distance > 0 && row != 0 && row != rows - 1) continue;
                    double delay = CollapseSequence.Delay(site, bay, row);
                    double start = new CollapseSequence.Fall(distance, 0, count, delay).Impact;
                    double end = new CollapseSequence.Fall(distance, count - 1, count, delay).Impact;
                    int variant = CollapseSequence.CellVariant(site, bay, row, first);
                    void Edge(float x, float z, float nx, float nz)
                    {
                        for (int i = 0; i < site.Turn; i++)
                        {
                            (x, z) = (z, -x);
                            (nx, nz) = (nz, -nx);
                        }
                        edges.Add((site.X + x, site.Z + z, nx, nz,
                            first * 3.2f + .84f + IntersectionPlan.CurbHeight, count, start, end, variant));
                    }
                    if (distance == 0) Edge(side * width / 2, ((row + .5f) / rows - .5f) * depth, side, 0);
                    if (row == 0 || row == rows - 1)
                    {
                        int sign = row == 0 ? -1 : 1;
                        Edge(((bay + .5f) / bays - .5f) * width, sign * depth / 2, 0, sign);
                    }
                }
            }
            Scatter(sites);
        }

        // Clip the source-to-target segment against intervening building footprints.
        private bool Blocked(float x, float z, float dx, float dz)
        {
            static bool Clip(float p, float d, float radius, ref float near, ref float far)
            {
                if (Math.Abs(d) < .0001f) return Math.Abs(p) <= radius;
                float a = (-radius - p) / d, b = (radius - p) / d;
                near = Math.Max(near, Math.Min(a, b));
                far = Math.Min(far, Math.Max(a, b));
                return near <= far;
            }
            foreach (var site in blockers)
            {
                float near = 0, far = 1;
                if (Clip(x - site.X, dx, site.HalfX - .7f, ref near, ref far) &&
                    Clip(z - site.Z, dz, site.HalfZ - .7f, ref near, ref far)) return true;
            }
            return false;
        }

        public StreetHit At(float x, float z)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z)) throw new ArgumentOutOfRangeException(nameof(x));
            StreetHit best = default;
            foreach (var e in edges)
            {
                float dx = x - e.x, dz = z - e.z;
                float facing = dx * e.nx + dz * e.nz;
                if (facing <= 0) continue;
                float distance = MathF.Sqrt(dx * dx + dz * dz);
                float range = 14 + 1.6f * e.count;
                float strength = (1 - distance / range) * (.54f + .46f * facing / distance);
                if (strength <= best.Strength || Blocked(e.x, e.z, dx, dz)) continue;
                double travel = .31 * Math.Sqrt(e.height) + distance * .032;
                best = new StreetHit(dx / distance, dz / distance, strength, e.first + travel, e.last + travel);
            }
            return best;
        }

        private void Scatter(IReadOnlyList<Site> sites)
        {
            foreach (var e in edges)
            {
                var rng = new Random(e.variant);
                for (int i = 0; i < 6; i++)
                {
                    float reach = 2.1f + (float)rng.NextDouble() * (4 + e.count);
                    float drift = (float)rng.NextDouble() * 2.8f - 1.4f;
                    float dx = reach * e.nx + drift * e.nz, dz = reach * e.nz - drift * e.nx;
                    float x = e.x + dx, z = e.z + dz;
                    if (Math.Max(Math.Abs(x), Math.Abs(z)) > IntersectionPlan.Radius - .7f ||
                        Math.Abs(Math.Min(Math.Abs(x), Math.Abs(z)) - 8) < .7f || Blocked(e.x, e.z, dx, dz))
                        continue;
                    bool clear = true;
                    for (int j = 0; j < sites.Count; j++)
                    {
                        var other = sites[j];
                        if (!other.Surface && Math.Abs(x - other.X) < other.HalfX + .65f &&
                            Math.Abs(z - other.Z) < other.HalfZ + .65f) { clear = false; break; }
                    }
                    foreach (var prior in spills)
                        if (Math.Abs(prior.EndX - x) < 1.15f && Math.Abs(prior.EndZ - z) < 1.15f) clear = false;
                    if (!clear) continue;
                    // The outer lip breaks away during the drop, before the first slab settles.
                    double start = e.first - CollapseSequence.Duration * .32 * .40 / Math.Sqrt(e.count);
                    spills.Add(new StreetSpill(e.x, e.height, e.z, x, z, start, e.variant));
                    break;
                }
            }
        }
    }
}
