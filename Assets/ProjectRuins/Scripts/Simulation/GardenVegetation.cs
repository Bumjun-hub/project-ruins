using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    // Coordinates below use unsigned distance from the street axis and signed distance
    // along a lot. The west frontage rotates 180 degrees, just like GardenHouse.
    public static class GardenVegetation
    {
        public static List<Plant> Build(IReadOnlyList<GardenLot> lots)
        {
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            var ids = new HashSet<string>();
            var plants = new List<Plant>(lots.Count * 560);
            foreach (var lot in lots)
            {
                if (lot.Id == null || !ids.Add(lot.Id)) throw new ArgumentException("Invalid garden lot.");
                Populate(lot, plants);
            }
            return plants;
        }

        private static void Populate(GardenLot lot, List<Plant> plants)
        {
            const float curb = IntersectionPlan.CurbHeight;
            const float lawn = curb + .05f;
            const float fence = GardenLot.Fence;
            int side = Math.Sign(lot.X);
            float house = Math.Abs(lot.X), front = house - 4;
            float Z(float along) => lot.Z + side * along;
            float Sample(string key, string channel) =>
                (IntersectionPlan.Sample(lot.Variant, key + channel) >> 8) / 16777216f;

            // Shade and retained rain differ between the planted bed, the wall and paving.
            void Herb(string id, float x, float z, float delay)
            {
                bool road = x < 8;
                bool paved = x < fence;
                bool path = !paved && x < house - 6.64f && Math.Abs(z) < .84f;
                // The paved sitting area is on the opposite side of the path from the tree.
                bool patio = lot.OnPatio(x-house,z);
                if (patio) delay += 48;
                float shade = Math.Clamp(1 - Math.Abs(front - x) / 4, 0, 1);
                float light = .96f - .56f * shade;
                float retention = road ? .13f : paved ? .21f : path || patio ? .3f : .6f + .25f * shade;
                var habitat = PlantHabitat.Herbs(light, retention, Sample(id, "species"));
                float scale = (.66f + .86f * Sample(id, "size")) * (road ? .78f : 1);
                float need = .16f + .49f * Sample(id, "water");
                float y = road ? 0 : paved ? curb : path ? curb+.13f : patio ? curb+.07f : lawn;
                plants.Add(new Plant(id, PlantKind.Weed, habitat, side*x, y,
                    Z(z), 360 * Sample(id, "angle"), scale, scale * (.74f + Sample(id, "reach")),
                    delay, 4 + 18 * Sample(id, "duration"), need));
            }

            // Each bed sends a widening fan out through the fence joints. A separate
            // cohort follows the shaded strip around the side of the house.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                string bed = lot.Id + "/bed/" + sign + "/";
                for (int cluster = 0; cluster < 16; cluster++)
                {
                    string key = bed + cluster + "/";
                    float z = 1.65f + 5 * Sample(key, "along");
                    float x = fence + 1.15f + (front - fence - 1.95f) * Sample(key, "depth");
                    float start = 1 + 12 * Sample(key, "start");
                    for (int j = 0; j < 6; j++)
                    {
                        string id = key + j;
                        float u = x + (Sample(id, "x") - .5f) * 1.42f;
                        float v = Math.Clamp(z + (Sample(id, "z") - .5f) * 1.68f, 1.44f, 7.32f);
                        Herb(id, u, sign*v, start + j * 1.8f);
                    }
                    if (cluster >= 8) continue;
                    for (int j = 0; j < 8; j++)
                    {
                        string id = lot.Id + "/walk/" + sign + "/" + cluster + "/" + j;
                        float reach = (j + Sample(id, "x")) * .357f;
                        float v = z + (Sample(id, "z") - .5f) * (1 + reach * .65f);
                        Herb(id, fence - .14f - reach, sign * Math.Min(7.32f, v), start + 15 + reach * 15);
                    }
                    // Only some fans cross the curb. Sparse cracks lead into the outer lane.
                    if (Sample(key, "crack") > .46f) continue;
                    float slope = Sample(key, "slope") - .5f;
                    float length = .65f + 3.25f * Sample(key, "length");
                    for (int j = 0; j < 12; j++)
                    {
                        string id = lot.Id + "/edge/" + sign + "/" + cluster + "/" + j;
                        float reach = (j + Sample(id, "x")) * length / 12;
                        float v = z + slope * reach + (Sample(id, "z") - .5f) * .36f;
                        Herb(id, 7.79f - reach, sign * Math.Clamp(v, .1f, 7.32f), start + 68 + reach * 30);
                    }
                }
                for (int j = 0; j < 46; j++)
                {
                    string id = lot.Id + "/side/" + sign + "/" + j;
                    float x = front + Sample(id, "x") * 9.4f;
                    Herb(id, x, sign * (5.05f + 2.25f * Sample(id, "z")), 9 + 4 * (x-front) + Sample(id, "start") * 21);
                }
                for (int j = 0; j < 8; j++)
                {
                    string id = lot.Id + "/path/" + sign + "/" + j;
                    float x = fence + .1f + (house - 6.85f - fence) * Sample(id, "x");
                    Herb(id, x, sign * (.08f + .73f * Sample(id, "z")), 34 + Sample(id, "start") * 46);
                }

                // Fence posts and masonry piers are permanent supports in this episode.
                for (int j = 0; j < 5; j++)
                    Climb("fence", j, -side, 0, fence-.085f, sign*(1.22f + j*1.31f), 1.08f, 3);
                for (int j = 0; j < 6; j++)
                {
                    float pier = j < 3 ? 1.25f + j*.25f : 4.18f + (j-3)*.21f;
                    Climb("front", j, -side, 0, front-.085f, sign*pier, lot.Eaves-.32f, 11);
                }
                for (int j = 0; j < 5; j++)
                {
                    float lateral = (j-2)*1.64f;
                    float peak = lot.Eaves + 2 - .5f*Math.Abs(lateral);
                    Climb("gable", j, 0, sign*side, house+lateral, sign*4.89f, peak-.22f, 19);
                }

                // Keep trunks off the porch, hedge, existing tree and neighbouring lots.
                Tree("side", 0, house-2.6f, sign*6.19f, 21, .56f);
                Tree("side", 1, house+2.2f, sign*6.55f, 48, .62f);
                Tree("walk", 0, 9.58f, sign*4.95f, 72, .29f);
                if (sign != Math.Sign(lot.TreeZ))
                    Tree("bed", 0, 14.3f, sign*5.58f, 14, .5f);

                void Tree(string zone, int index, float x, float z, float start, float retention)
                {
                    string id = lot.Id + "/tree/" + zone + "/" + sign + "/" + index;
                    float height = .95f + .87f * Sample(id, "height");
                    float light = zone == "side" ? .56f : .91f;
                    var habitat = PlantHabitat.Sapling(light, retention, Sample(id, "species"));
                    plants.Add(new Plant(id, PlantKind.Sapling, habitat, side*(x+Sample(id,"x")-.5f),
                        zone == "walk" ? curb : lawn, Z(z+Sample(id,"z")-.5f), 360*Sample(id,"yaw"),
                        .77f + .55f*height, height, start + 42*Sample(id,"start"), 52 + 75*Sample(id,"pace"),
                        .31f + .32f*Sample(id,"water"), side*(Sample(id,"lean")-.5f), .4f*sign));
                }

                void Climb(string zone, int index, int nx, int nz, float x, float z, float limit, float delay)
                {
                    string key = lot.Id + "/" + zone + "/" + sign + "/" + index;
                    var habitat = PlantHabitat.Wall(nx, nz, Sample(key, "species"));
                    float start = delay + 20*Sample(key, "start");
                    float pace = 2 + 3*Sample(key, "pace");
                    float need = .29f + .33f*Sample(key, "water");
                    float yaw = nx != 0 ? nx*90 : nz > 0 ? 0 : 180;
                    float reach = limit * (.53f + .47f*Sample(key, "reach"));
                    int sections = (int)Math.Ceiling(reach);
                    float step = reach / sections;
                    // Tangential offsets stay on the same wall, including the pitched gable.
                    float OnWall(float offset, float y)
                    {
                        if (nz != 0)
                        {
                            float half = Math.Clamp(2 * (lot.Eaves + 1.95f - y), 0, 3.94f);
                            float lateral = x - house;
                            return (Math.Clamp(lateral + side*nz*offset, -half, half) - lateral) * side*nz;
                        }
                        return Math.Clamp(z + offset, -4.74f, 4.74f) - z;
                    }
                    float drift = 0;
                    float direction = Sample(key, "direction") < .5f ? -1 : 1;
                    float phase = Sample(key, "phase") * 6.28f;
                    for (int j = 0; j < sections; j++)
                    {
                        string id = key + "/" + j;
                        float sway = (float)Math.Sin(phase + j * 1.2f);
                        float next = zone == "fence" ? .04f*sway :
                            OnWall(.29f*sway + direction*.075f*j, step*(j+1));
                        float rootX = side*x + nz*drift;
                        float rootZ = Z(z) - nx*drift;
                        float rootY = (zone == "fence" ? curb : lawn) + step*j;
                        float arrival = start + j*pace;
                        plants.Add(new Plant(id, PlantKind.Vine, habitat, rootX, rootY, rootZ,
                            yaw, .69f + .68f*Sample(id, "width"), step, arrival, pace, need,
                            nz*(next-drift), -nx*(next-drift), lot.Id));
                        // Branches use the parent's node and curve so no shoot precedes its stem.
                        if (j > 0 && j < sections-1 && Sample(id,"fork") < .52f)
                        {
                            float across = -direction * (.45f + .65f*Sample(id,"reach"));
                            across = OnWall(drift + across, step*(j+.64f)) - drift;
                            plants.Add(new Plant(key + "/fork-" + j + "/0", PlantKind.Vine, habitat,
                                rootX, rootY, rootZ, yaw, .85f, step*.64f, arrival + pace*.45f, pace, need,
                                nz*across, -nx*across, lot.Id));
                        }
                        drift = next;
                    }
                }
            }
        }
    }
}
