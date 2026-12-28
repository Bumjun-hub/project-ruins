using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    // Clockwise quarter turns from +Z, in metres relative to the region origin.
    public enum Heading { North, East, South, West }

    public readonly struct RoadPort
    {
        public readonly string RoadId;
        public readonly Heading Direction;
        public readonly float X, Y, Z, Grade, Width, WalkWidth, Curb;
        public readonly int Lanes;

        public RoadPort(string roadId, Heading direction, float x, float z, float y = 0, float grade = 0,
            float width = 16, int lanes = 4, float walkWidth = 3, float curb = IntersectionPlan.CurbHeight)
        {
            if (string.IsNullOrWhiteSpace(roadId) || (uint)direction > 3 ||
                !float.IsFinite(x) || !float.IsFinite(z) || !float.IsFinite(y) || !float.IsFinite(grade) ||
                !float.IsFinite(width) || width <= 0 || lanes < 1 || !float.IsFinite(walkWidth) || walkWidth < 0 ||
                !float.IsFinite(curb) || curb < 0) throw new ArgumentException("Invalid road port.");
            RoadId = roadId;
            Direction = direction;
            X = x;
            Y = y;
            Z = z;
            Grade = grade;
            Width = width;
            Lanes = lanes;
            WalkWidth = walkWidth;
            Curb = curb;
        }

        public RoadPort Placed(float x, float y, float z, int turns)
        {
            float u = X, v = Z;
            for (int i = 0; i < (turns & 3); i++) (u, v) = (v, -u);
            return new RoadPort(RoadId, (Heading)(((int)Direction + turns) & 3), x + u, z + v, y + Y,
                Grade, Width, Lanes, WalkWidth, Curb);
        }

        public void RequireMate(RoadPort other)
        {
            if (RoadId == null || other.RoadId == null || ((int)Direction ^ (int)other.Direction) != 2 ||
                Math.Abs(X - other.X) > .001f || Math.Abs(Y - other.Y) > .001f || Math.Abs(Z - other.Z) > .001f ||
                Grade != -other.Grade || Width != other.Width || Lanes != other.Lanes ||
                WalkWidth != other.WalkWidth || Curb != other.Curb)
                throw new ArgumentException("Road ends must meet with opposite headings and matching sections.");
        }
    }

    public sealed class RegionPlan
    {
        public string Id { get; }
        public int Version { get; }
        private readonly Dictionary<Heading, RoadPort> ports = new();
        public RoadPort this[Heading direction] => ports[direction];

        public RegionPlan(string id, int version, params RoadPort[] ends)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Contains("/") || version < 1 || ends == null || ends.Length == 0)
                throw new ArgumentException("Invalid region.");
            Id = id;
            Version = version;
            var roads = new HashSet<string>();
            foreach (var port in ends)
                if (port.RoadId == null || !roads.Add(port.RoadId) || !ports.TryAdd(port.Direction, port))
                    throw new ArgumentException("Missing or duplicate road port.");
        }

        public string PortId(Heading direction) => Id + "." + "NESW"[(int)ports[direction].Direction];

        public string Qualify(string localId) => !string.IsNullOrWhiteSpace(localId) && !localId.Contains("/")
            ? Id + "/" + localId : throw new ArgumentException(nameof(localId));

        public int SeedFor(int citySeed) => Id == CityPlan.IntersectionId ? citySeed :
            (int)(IntersectionPlan.Sample(citySeed, Id) & 0x7fffffff);
    }

    public static class CityPlan
    {
        public const string IntersectionId = "EP01";
        public const float NeighborhoodLength = 60;
        public const float NeighborhoodHalfWidth = 29;
        private const float Edge = IntersectionPlan.Radius;
        public static readonly RegionPlan Intersection = new(IntersectionId, IntersectionPlan.Version,
            new RoadPort("N-road", Heading.North, 0, Edge), new RoadPort("S-road", Heading.South, 0, -Edge),
            new RoadPort("E-road", Heading.East, Edge, 0), new RoadPort("W-road", Heading.West, -Edge, 0));
        public static readonly RegionPlan Neighborhood = new("EP02", 1,
            new RoadPort("approach", Heading.South, 0, -NeighborhoodLength / 2));
        public static float NeighborhoodCentre => Intersection[Heading.North].Z - Neighborhood[Heading.South].Z;

        public static bool InsideNeighborhood(float x, float z)
        {
            var port = Intersection[Heading.North];
            return Math.Abs(x - port.X) <= NeighborhoodHalfWidth &&
                z >= port.Z && z <= port.Z + NeighborhoodLength;
        }

        public static void Validate(params RegionPlan[] regions)
        {
            var ids = new HashSet<string>();
            foreach (var region in regions)
                if (region == null || !ids.Add(region.Id)) throw new ArgumentException("Missing or duplicate region ID.");
        }
    }
}
