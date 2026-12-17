using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    public enum SiteKind
    {
        Junction, Road, Pavement, Shop, Apartment, Car, Signal, Lamp, Shelter, Bench, Bin, Tree
    }

    // Local X is the frontage. Turn is a clockwise quarter turn as seen from above.
    public readonly struct Site
    {
        public readonly string Id;
        public readonly SiteKind Kind;
        public readonly float X, Z, Width, Depth;
        public readonly int Turn, Variant;
        public bool Surface => Kind == SiteKind.Junction || Kind == SiteKind.Road || Kind == SiteKind.Pavement;
        public float HalfX => (Turn % 2 == 0 ? Width : Depth) * .5f;
        public float HalfZ => (Turn % 2 == 0 ? Depth : Width) * .5f;
        public int Floors => Kind switch
        {
            SiteKind.Shop when Id == CollapseSequence.Pilot => 9,
            SiteKind.Shop => 3 + Variant % 3,
            SiteKind.Apartment => 5 + Variant % 3,
            _ => 0
        };
        public float FacadeHeight => Floors == 0 ? 0 : Floors * 3.2f + .6f;

        public Site(string id, SiteKind kind, float x, float z, float width, float depth, int turn, int variant)
        {
            Id = id;
            Kind = kind;
            X = x;
            Z = z;
            Width = width;
            Depth = depth;
            Turn = turn;
            Variant = variant;
        }

        public bool Overlaps(Site other) =>
            Math.Abs(X - other.X) < HalfX + other.HalfX &&
            Math.Abs(Z - other.Z) < HalfZ + other.HalfZ;

        public bool Contains(Site other) =>
            Math.Abs(X - other.X) + other.HalfX <= HalfX &&
            Math.Abs(Z - other.Z) + other.HalfZ <= HalfZ;
    }

    public static class IntersectionPlan
    {
        public const int Version = 2;
        public const int DefaultSeed = 1707;
        public const float Radius = 44;
        public const float CurbHeight = .15f;

        // Fixed integer mixing per slot avoids dependence on enumeration order or process hashes.
        internal static uint Sample(int seed, string key)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)seed;
                foreach (char c in key) h = (h ^ c) * 16777619u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                return h ^ (h >> 16);
            }
        }

        public static List<Site> Generate(int seed)
        {
            var sites = new List<Site>(90)
            {
                new Site("center", SiteKind.Junction, 0, 0, 16, 16, 0, 0)
            };
            for (int q = 0; q < 4; q++)
            {
                string prefix = "ESWN"[q] + "-";
                float Offset(string slot, float range) =>
                    (Sample(seed, prefix + slot + "/position") % 2001 - 1000f) * .001f * range;

                void Add(string slot, SiteKind kind, float x, float z, float w, float d, int turn = 0)
                {
                    string id = prefix + slot;
                    for (int i = 0; i < q; i++) (x, z) = (z, -x);
                    sites.Add(new Site(id, kind, x, z, w, d, (q + turn) % 4,
                        (int)(Sample(seed, id) & 0x7fffffff)));
                }

                Add("road", SiteKind.Road, 26, 0, 36, 16);
                Add("block", SiteKind.Pavement, 26, 26, 36, 36);
                Add("corner", SiteKind.Shop, 22.5f, 23.5f + Offset("corner", .8f), 16, 17);
                Add("residence", SiteKind.Apartment, 36.5f, 27 + Offset("residence", 1.25f), 11, 23);
                Add("inner-car", SiteKind.Car, 19 + Offset("inner-car", 3), 2, 4.6f, 1.95f, 2);
                Add("outer-car", SiteKind.Car, 33 + Offset("outer-car", 6), -6, 4.6f, 1.95f);

                Add("signal", SiteKind.Signal, 9, 9, 1.6f, 1.6f);
                Add("lamp-a", SiteKind.Lamp, 14, 9, 1.4f, 1.4f);
                Add("lamp-b", SiteKind.Lamp, 37, 9, 1.4f, 1.4f);
                Add("lamp-c", SiteKind.Lamp, 9, 23, 1.4f, 1.4f, 1);
                Add("lamp-d", SiteKind.Lamp, 9, 34, 1.4f, 1.4f, 1);
                if (q == 0 || q == 2)
                    Add("stop", SiteKind.Shelter, 24, 10, 5.4f, 2.1f);
                else
                    Add("bench", SiteKind.Bench, 24, 10, 2.2f, .8f);
                Add("bin", SiteKind.Bin, 28, 9, .7f, .7f);
                Add("bench-side", SiteKind.Bench, 10, 15, 2.2f, .8f, 1);

                void Tree(string id, float x, float z) => Add(id, SiteKind.Tree, x, z, 3.6f, 3.6f);
                Tree("tree-a", 18 + Offset("a", 1), 10.2f);
                Tree("tree-b", 32 + Offset("b", 1), 10.2f);
                Tree("tree-c", 41 + Offset("c", 1), 10.2f);
                Tree("tree-d", 10.2f, 19 + Offset("d", .7f));
                Tree("tree-e", 10.2f, 28 + Offset("e", 1));
                Tree("tree-f", 10.2f, 39 + Offset("f", 1));
                Tree("yard-a", 18 + Offset("yard-a", 2), 37);
                Tree("yard-b", 26 + Offset("yard-b", 2), 39);
            }
            return sites;
        }

        public static void Validate(IReadOnlyList<Site> sites)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < sites.Count; i++)
            {
                Site a = sites[i];
                if (string.IsNullOrWhiteSpace(a.Id) || !ids.Add(a.Id))
                    throw new InvalidOperationException($"Invalid or duplicate site ID: {a.Id}");
                if (!(a.Width > 0 && a.Depth > 0 && Math.Abs(a.X) + a.HalfX <= Radius &&
                      Math.Abs(a.Z) + a.HalfZ <= Radius) || a.Turn < 0 || a.Turn > 3)
                    throw new InvalidOperationException($"Invalid footprint: {a.Id}");

                bool supported = a.Surface;
                SiteKind expected = a.Kind == SiteKind.Car ? SiteKind.Road : SiteKind.Pavement;
                for (int j = 0; j < sites.Count; j++)
                {
                    Site b = sites[j];
                    if (i < j && a.Surface == b.Surface && a.Overlaps(b))
                        throw new InvalidOperationException($"Overlap: {a.Id}, {b.Id}");
                    if (b.Kind == expected && b.Contains(a)) supported = true;
                }
                if (!supported) throw new InvalidOperationException($"Outside {expected}: {a.Id}");
            }
        }
    }
}
