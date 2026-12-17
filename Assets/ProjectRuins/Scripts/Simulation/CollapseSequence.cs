using System;

namespace ProjectRuins.Simulation
{
    // A visual timeline in world years, independent of frame rate and traversal order.
    public static class CollapseSequence
    {
        public const string Pilot = "E-corner";
        public const int Version = 2;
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

        public static double Progress(double sinceCollapse, int distance, int level, int count)
        {
            if (!double.IsFinite(sinceCollapse)) throw new ArgumentOutOfRangeException(nameof(sinceCollapse));
            if (distance < 0 || distance > 2) throw new ArgumentOutOfRangeException(nameof(distance));
            if (count < 1 || level < 0 || level >= count) throw new ArgumentOutOfRangeException(nameof(level));

            // A brief loss of support precedes the accelerating drop. Higher slabs lag slightly.
            double start = .06 + .20 * distance + .037 * level / count;
            double travel = .345 * Math.Sqrt((level + 1d) / count);
            double t = Math.Clamp((sinceCollapse / Duration - start) / travel, 0, 1);
            return t * t;
        }
    }
}
