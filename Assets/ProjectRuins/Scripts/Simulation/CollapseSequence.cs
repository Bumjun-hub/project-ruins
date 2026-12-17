using System;

namespace ProjectRuins.Simulation
{
    // A visual timeline in world years, independent of frame rate and traversal order.
    public static class CollapseSequence
    {
        public const string Pilot = "E-corner";
        public const int Version = 3;
        public const double Duration = 8;

        public static int Rows(Site site)
        {
            int rows = (int)((site.Depth - 1.4f) / 2.85f);
            if (site.Floors == 0 || rows < 2) throw new ArgumentException("Expected a building with multiple rows.", nameof(site));
            return rows;
        }

        public static int CellVariant(Site site, int bay, int row, int floor)
        {
            if (bay < 0 || bay >= StructurePlan.Bays(site)) throw new ArgumentOutOfRangeException(nameof(bay));
            if (row < 0 || row >= Rows(site)) throw new ArgumentOutOfRangeException(nameof(row));
            if (floor < 1 || floor >= site.Floors) throw new ArgumentOutOfRangeException(nameof(floor));
            return (int)(IntersectionPlan.Sample(site.Variant, $"fall/{bay}/{row}/{floor}") & 0x7fffffff);
        }

        // A compacted layer has a stable depth for each vertical stack.
        public static float LayerHeight(Site site, int bay, int row) =>
            .27f + (CellVariant(site, bay, row, 1) % 13) * .019f;

        // Failure spreads away from a seeded weak point, not uniformly along the entire elevation.
        public static double Delay(Site site, int bay, int row)
        {
            int rows = Rows(site);
            if (bay < 0 || bay >= StructurePlan.Bays(site)) throw new ArgumentOutOfRangeException(nameof(bay));
            if (row < 0 || row >= rows) throw new ArgumentOutOfRangeException(nameof(row));
            int origin = (site.Variant >> 4) % rows;
            int index = CellVariant(site, bay, row, 1);
            double jitter = (index % 101) / 100d;
            double wave = Math.Abs(row - origin) / (double)(rows - 1);
            return Duration * (.087 * wave + .066 * jitter);
        }

        // Model time is in world years. Fracture, contact and settling can be sampled in any order.
        public readonly struct Fall
        {
            public readonly double Release, Impact;
            private readonly int storeys;

            public Fall(int distance, int level, int count, double delay)
            {
                if (distance < 0 || distance > 2) throw new ArgumentOutOfRangeException(nameof(distance));
                if (count < 1 || level < 0 || level >= count) throw new ArgumentOutOfRangeException(nameof(level));
                if (!double.IsFinite(delay) || delay < 0 || delay > Duration * .16)
                    throw new ArgumentOutOfRangeException(nameof(delay));

                storeys = level + 1;
                Release = delay + Duration * (.06 + .19 * distance + .027 * level / count);
                Impact = Release + Duration * .32 * Math.Sqrt(storeys / (double)count);
            }

            public double Displacement(double elapsed)
            {
                if (!double.IsFinite(elapsed)) throw new ArgumentOutOfRangeException(nameof(elapsed));
                if (elapsed <= Release) return 0;
                if (elapsed >= Impact) return 1;
                double t = (elapsed - Release) / (Impact - Release);
                // Lose speed at each floor crossing, then accelerate through the next opening.
                double travel = t * t * storeys;
                double crossed = Math.Floor(travel);
                double fraction = travel - crossed;
                return (crossed + fraction * (.61 + .39 * fraction)) / storeys;
            }
        }

        public static double Progress(double sinceCollapse, int distance, int level, int count) =>
            new Fall(distance, level, count, 0).Displacement(sinceCollapse);
    }
}
