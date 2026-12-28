using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    public enum PlantKind { Weed, Vine, Sapling, StreetTree }

    public readonly struct Plant
    {
        public readonly string Id;
        public readonly PlantKind Kind;
        public readonly PlantHabitat Habitat;
        public bool InRubble => Kind == PlantKind.Weed && SupportId != null;
        private readonly (double, double, double, double) structure;
        public readonly float X, Y, Z, Yaw, Width, Height;
        public readonly float LeanX, LeanZ;
        public readonly string SupportId;
        public readonly bool LostOnCollapse;
        private readonly float arrival, duration, moistureNeed;

        internal Plant(string id, PlantKind kind, PlantHabitat habitat, float x, float y, float z, float yaw,
            float width, float height, float arrival, float duration, float moistureNeed,
            float leanX = 0, float leanZ = 0, string supportId = null, bool lostOnCollapse = false,
            (double, double, double, double) structure = default)
        {
            Id = id;
            SupportId = supportId;
            LostOnCollapse = lostOnCollapse;
            Kind = kind;
            Habitat = habitat;
            this.structure = structure;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Width = width;
            Height = height;
            LeanX = leanX;
            LeanZ = leanZ;
            this.arrival = arrival;
            this.duration = duration;
            this.moistureNeed = moistureNeed;
        }

        // A climate edit changes the curve. Seeking only changes its sample time.
        public readonly struct GrowthCurve
        {
            private readonly double start, speed, suitability;
            private readonly float arrival, duration;

            internal GrowthCurve(double start, double speed, double suitability, float arrival, float duration)
            {
                this.start = start;
                this.speed = speed;
                this.suitability = suitability;
                this.arrival = arrival;
                this.duration = duration;
            }

            public float Sample(double year)
            {
                if (!double.IsFinite(year)) throw new ArgumentOutOfRangeException(nameof(year));
                double age = Math.Clamp(year, SimulationClock.MinYear, SimulationClock.MaxYear) - start;
                if (age <= 0 || suitability == 0) return 0;
                double t = Math.Clamp((age * speed - arrival) / duration, 0, 1);
                return (float)(suitability * t * (2 - t));
            }
        }

        public float Growth(double year, DecayEnvironment climate) => ForClimate(climate).Sample(year);

        // Each candidate keeps its anchor. Water limits establishment and mature size separately.
        public GrowthCurve ForClimate(DecayEnvironment climate)
        {
            double start = InRubble ? StructurePlan.Milestones(structure, climate).ruin : 0;
            double water = Math.Clamp(climate.Humidity * .4 + climate.Rain * .6 +
                (Habitat.Retention - .4) * .29, 0, 1);
            double speed = (.34 + 1.32 * water) * (1 - .75 * Math.Abs(climate.Heat - .5))
                * (1.1 - .2 * climate.Wind) * Habitat.LightFactor;
            double suitability = Math.Clamp((water + .22 - moistureNeed) * 5, 0, 1);
            if (Kind == PlantKind.Vine)
            {
                // The next section cannot start until this one reaches its full length.
                speed *= suitability;
                suitability = 1;
            }
            return new GrowthCurve(start, speed, suitability, arrival, duration);
        }
    }

    public static class VegetationPlan
    {
        public const int Version = 4;
        // Retain the original random channels when adjusting the path along a wall.
        private const int SampleVersion = 1;

        // Stable candidate keys keep unrelated patches independent of enumeration order.
        private static float Sample(int seed, string id, string channel) =>
            (IntersectionPlan.Sample(seed, id + "/vegetation/" + SampleVersion + "/" + channel) >> 8) / 16777216f;

        public static List<Plant> Generate(int seed) => Build(seed, IntersectionPlan.Generate(seed));

        public static List<Plant> Build(int seed, IReadOnlyList<Site> sites)
        {
            if (sites == null) throw new ArgumentNullException(nameof(sites));
            IntersectionPlan.Validate(sites);
            var plants = new List<Plant>(6800);
            var buildings = new List<Site>(8);
            var fixtures = new List<CornerFixture>();
            foreach (var site in sites)
            {
                if (site.Floors > 0) buildings.Add(site);
                if (site.Kind == SiteKind.Pavement) fixtures.AddRange(CornerPlan.Fixtures(site));
            }
            float R(string id, string key) => Sample(seed, id, key);
            PlantHabitat Ground(string id, float x, float z, PlantKind kind) =>
                PlantHabitat.Ground(buildings, x, z, R(id, "species"), kind);
            bool Clear(float x, float z, float margin)
            {
                if (Math.Max(Math.Abs(x), Math.Abs(z)) + margin >= IntersectionPlan.Radius) return false;
                foreach (var item in fixtures)
                    if (item.Contains(x, z, margin)) return false;
                for (int i = 0; i < sites.Count; i++)
                {
                    Site site = sites[i];
                    if (site.Surface) continue;
                    if (Math.Abs(site.X - x) < site.HalfX + margin &&
                        Math.Abs(site.Z - z) < site.HalfZ + margin) return false;
                }
                return true;
            }

            void Weed(string id, float x, float z, float delay)
            {
                if (!Clear(x, z, .07f)) return;
                float lateral = Math.Min(Math.Abs(x), Math.Abs(z));
                if (Math.Abs(lateral - 8) < .06f) return;
                float y = lateral > 8 ? IntersectionPlan.CurbHeight : 0;
                float size = .44f + .88f * R(id, "scale");
                var habitat = Ground(id, x, z, PlantKind.Weed);
                float need = habitat.Species == PlantSpecies.Fern ? .34f + .46f * R(id, "water") : .85f * R(id, "water");
                plants.Add(new Plant(id, PlantKind.Weed, habitat, x, y, z, 360 * R(id, "rotation"),
                    size, size * (.58f + R(id, "height")), delay, 3 + 17 * R(id, "duration"), need));
            }

            foreach (var site in sites)
            {
                if (site.Kind == SiteKind.Tree)
                {
                    plants.Add(new Plant(site.Id, PlantKind.StreetTree, Ground(site.Id, site.X, site.Z, PlantKind.StreetTree),
                        site.X, IntersectionPlan.CurbHeight,
                        site.Z, 0, .13f + .14f * R(site.Id,"width"), .22f + .33f * R(site.Id,"height"),
                        0, 65 + 90 * R(site.Id,"duration"), .24f * R(site.Id,"water")));
                }
                if (site.Kind == SiteKind.Shop || site.Kind == SiteKind.Apartment)
                {
                    SeedRubble(seed, site, plants);
                    // Each runner is a chain of metre-sized sections, rooted on the wall.
                    for (int face = 0; face < 4; face++)
                    {
                        int nx = face == 0 ? 1 : face == 2 ? -1 : 0;
                        int nz = face == 1 ? 1 : face == 3 ? -1 : 0;
                        float radius = nx == 0 ? site.HalfZ : site.HalfX;
                        float facade = (nx == 0 ? site.HalfX : site.HalfZ) * 2 - 1.4f;
                        int divisions = (int)(facade / 2.85f);
                        float pitch = facade / divisions;
                        for (int k = 0; k < 12; k++)
                        {
                            string root = site.Id + "/wall/" + face + "/" + k;
                            var habitat = PlantHabitat.Wall(nx, nz, R(root, "species"));
                            // Keep the stem on solid piers, allowing the leaf tips to spread over the frame.
                            int seam = 1 + (int)(R(root,"position") * (divisions - 1));
                            float pier = pitch * seam - facade * .5f;
                            float offset = pier + (R(root,"root") - .5f) * .22f;
                            float limit = site.FacadeHeight * (.28f + .72f * R(root,"height"));
                            float start = 3 + 55 * (float)Math.Pow(R(root,"arrival"), 2);
                            float pace = 1.6f + 4 * R(root,"pace");
                            float need = .82f * R(root,"water");
                            float phase = R(root,"phase") * 6.28f;
                            float tangent = offset;
                            bool lost = false;
                            int bays = StructurePlan.Bays(site);
                            float WallHeight(float along)
                            {
                                float dx = nx * radius + nz * along;
                                float dz = nz * radius - nx * along;
                                float x = site.Turn switch { 0 => dx, 1 => -dz, 2 => -dx, _ => dz };
                                int bay = Math.Clamp((int)((x / (site.Width - 1.4f) + .5f) * bays), 0, bays - 1);
                                return StructurePlan.RemainingFloors(site, bay) * 3.2f + .6f;
                            }
                            float depth = radius - .43f;
                            for (int layer = 0; layer < (int)limit; layer++)
                            {
                                string id = root + "/" + layer;
                                float drift = layer < 3 ? .135f : habitat.Species == PlantSpecies.Ivy ? .22f : .31f;
                                float next = pier + drift * (float)Math.Sin(phase + layer * .74f)
                                    + .091f * (R(id,"sway") - .5f);
                                float nextDepth = radius - (layer == 2 ? -.08f : layer == 3 ? .26f :
                                    layer < 2 ? .43f : .46f);
                                float outward = nextDepth - depth;
                                float across = next - tangent;
                                // Once severed, higher segments cannot reconnect above the break.
                                lost |= layer + 1 > Math.Min(WallHeight(tangent), WallHeight(next));
                                plants.Add(new Plant(id, PlantKind.Vine, habitat, site.X + nx * depth + nz * tangent,
                                    IntersectionPlan.CurbHeight + layer, site.Z + nz * depth - nx * tangent,
                                    90 * (1 - face), .42f + .58f * R(id,"width"), 1, start + layer * pace, pace, need,
                                    nx * outward + nz * across, nz * outward - nx * across, site.Id, lost));
                                tangent = next;
                                depth = nextDepth;
                            }
                        }
                    }
                }
            }

            // Colonies start along gutters, paving joints and isolated breaks in the road.
            for (int side = 0; side < 8; side++)
            for (int k = 0; k < 64; k++)
            {
                string id = "verge/" + side + "/" + k;
                float along = (8.35f + k * .55f) * ((side & 2) == 0 ? 1 : -1);
                for (int j = 0; j < 4; j++)
                {
                    string key = id + "/" + j;
                    float edge = (j == 0 ? 7.89f : 7.88f - R(key,"distance") * (j - 1) * .78f)
                        * ((side & 1) == 0 ? 1 : -1);
                    float a = along + .29f * R(key,"offset");
                    Weed(key, side < 4 ? a : edge, side < 4 ? edge : a,
                        .28f + 16 * R(id,"arrival") + j * j * 3.7f);
                }
            }

            for (int k = 0; k < 610; k++)
            {
                string root = "patch/" + k;
                float x = R(root,"x") * 86 - 43;
                float z = R(root,"z") * 86 - 43;
                bool road = Math.Min(Math.Abs(x), Math.Abs(z)) < 8;
                float start = (road ? 15 : 1) + (road ? 99 : 42) * R(root,"arrival");
                if (k >= 460) start += 110 + 260 * R(root, "late");
                for (int j = 0; j < 15; j++)
                {
                    string id = root + "/" + j;
                    float dx = x + (R(id,"x") - .5f) * .52f * j;
                    float dz = z + (R(id,"z") - .5f) * .52f * j;
                    if (!road && Math.Min(Math.Abs(dx), Math.Abs(dz)) > 8)
                        dz = (float)Math.Round(dz / .8f) * .8f;
                    Weed(id, dx, dz, start + j * 2.8f);
                }
            }

            for (int ix = -8; ix <= 8; ix++)
            for (int iz = -8; iz <= 8; iz++)
            {
                string id = "sapling/" + ix + "/" + iz;
                float x = ix * 5 + 3.6f * (R(id,"x") - .5f);
                float z = iz * 5 + 3.6f * (R(id,"z") - .5f);
                if (!Clear(x,z,1.25f) || R(id,"density") > .72f) continue;
                float edge = Math.Min(Math.Abs(x), Math.Abs(z));
                if (Math.Abs(edge - 8) < .32f) continue;
                float start = 12 + R(id,"arrival") * 94 + Math.Max(0, 8 - edge) * 17;
                float height = .53f + .74f * R(id,"height");
                plants.Add(new Plant(id, PlantKind.Sapling, Ground(id, x, z, PlantKind.Sapling),
                    x, edge > 8 ? IntersectionPlan.CurbHeight : 0,
                    z, 360 * R(id,"angle"), .65f + .46f * height, height, start,
                    50 + 80 * R(id,"duration"), R(id,"water") * .9f));
            }
            return plants;
        }

        private static void SeedRubble(int seed, Site site, List<Plant> plants)
        {
            var layout = new RuinLayout(site);
            var schedule = StructurePlan.SampleBaseline(seed, site);
            // Try the sheltered edges of larger blocks first. One grid key per patch.
            var occupied = new HashSet<(int, int)>();
            for (int i = 0; i < layout.Blocks.Count && occupied.Count < 86; i++)
            {
                var block = layout.Blocks[i];
                string id = site.Id + "/gap/" + i;
                float R(string key) => Sample(seed, id, key);
                float sign = R("side") < .5f ? -1 : 1;
                float x = block.X + sign * (block.Rx + .096f);
                float z = block.Z + (R("z") - .5f) * block.Rz;
                if (!layout.CanRoot(x, z, .061f) || !occupied.Add(((int)Math.Floor(x * 2), (int)Math.Floor(z * 2))))
                    continue;
                float shade = Math.Min(1, block.Height * .82f);
                var habitat = PlantHabitat.Herbs(.92f - .74f * shade, .52f + .43f * shade, R("species"));
                for (int turn = 0; turn < site.Turn; turn++) (x, z) = (z, -x);
                plants.Add(new Plant(id, PlantKind.Weed, habitat, site.X + x, IntersectionPlan.CurbHeight + RuinLayout.Deck,
                    site.Z + z, 360 * R("yaw"), .54f + .5f * R("size"), .86f + .73f * R("height"),
                    1 + 37 * R("arrival"), 8 + 25 * R("duration"), .26f + .58f * R("water"),
                    supportId: site.Id, structure: schedule));
            }
        }
    }
}
