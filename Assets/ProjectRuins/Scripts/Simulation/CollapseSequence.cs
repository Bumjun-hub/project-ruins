using System;

namespace ProjectRuins.Simulation
{
    // A visual timeline in world years, independent of frame rate and traversal order.
    public static class CollapseSequence
    {
        public const string Pilot = "E-corner";
        public const int Version = 4;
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

        // Shared by the moving mesh, street response and the roof sampled by glass.
        public static Fall ForCell(Site site, int bay, int row, int floor)
        {
            double delay = Delay(site, bay, row);
            int first = StructurePlan.RemainingFloors(site, bay);
            int count = site.Floors - first;
            if (floor < first || floor >= site.Floors) throw new ArgumentOutOfRangeException(nameof(floor));
            int side = (site.Variant & 1) == 0 ? -1 : 1;
            int distance = side < 0 ? bay : StructurePlan.Bays(site) - 1 - bay;
            if (site.Id != Pilot) return new Fall(distance, floor - first, count, delay);

            // A stack must share one solve and one time scale across all its floors.
            int variant = CellVariant(site, bay, row, first);
            var stack = ShopMotion.Stack(count, (variant & 1) != 0);
            return new Fall(stack, floor - first, side, (variant & 2) == 0 ? -1 : 1,
                delay + Duration * (.06 + .19 * distance));
        }

        // Model time is in world years. Fracture, contact and settling can be sampled in any order.
        public readonly struct Fall
        {
            public readonly double Release, Impact, Settled;
            private readonly int storeys;
            private readonly ShopMotion.Track track;
            private readonly double origin, yearsPerFrame;
            private readonly int side, depth;
            public bool Baked => track != null;

            internal Fall(ShopMotion.Track[] stack, int level, int side, int depth, double origin) : this()
            {
                this.side = side;
                this.depth = depth;
                this.origin = origin;
                track = stack[level];
                yearsPerFrame = (1.4 + .34 * stack.Length) / stack[^1].End;
                Release = origin + track.Release * yearsPerFrame;
                Impact = origin + track.Contact * yearsPerFrame;
                Settled = origin + track.End * yearsPerFrame;
            }

            public Fall(int distance, int level, int count, double delay) : this()
            {
                if (distance < 0 || distance > 2) throw new ArgumentOutOfRangeException(nameof(distance));
                if (count < 1 || level < 0 || level >= count) throw new ArgumentOutOfRangeException(nameof(level));
                if (!double.IsFinite(delay) || delay < 0 || delay > Duration * .16)
                    throw new ArgumentOutOfRangeException(nameof(delay));

                storeys = level + 1;
                Release = delay + Duration * (.06 + .19 * distance + .027 * level / count);
                Impact = Release + Duration * .32 * Math.Sqrt(storeys / (double)count);
                Settled = Impact;
            }

            public PlatePose SamplePlate(double elapsed)
            {
                if (!Baked) throw new InvalidOperationException("This cell uses analytic motion.");
                if (!double.IsFinite(elapsed)) throw new ArgumentOutOfRangeException(nameof(elapsed));
                if (elapsed <= Release) return track.Sample(0, side, depth);
                if (elapsed >= Settled) return track.Sample(track.End, side, depth);
                return track.Sample((elapsed - origin) / yearsPerFrame, side, depth);
            }

            public double Displacement(double elapsed)
            {
                if (!double.IsFinite(elapsed)) throw new ArgumentOutOfRangeException(nameof(elapsed));
                if (Baked) return SamplePlate(elapsed).Drop;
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
