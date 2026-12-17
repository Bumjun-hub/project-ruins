using System;

namespace ProjectRuins.Simulation
{
    // A visual timeline in world years, independent of frame rate and traversal order.
    public static class CollapseSequence
    {
        public const string Pilot = "E-corner";
        public const int Version = 1;
        public const double Duration = 8;

        public static double Progress(double sinceCollapse, int distance, int level, int count)
        {
            if (!double.IsFinite(sinceCollapse)) throw new ArgumentOutOfRangeException(nameof(sinceCollapse));
            if (distance < 0 || distance > 2) throw new ArgumentOutOfRangeException(nameof(distance));
            if (count < 1 || level < 0 || level >= count) throw new ArgumentOutOfRangeException(nameof(level));

            // The first bay falls as a stack. Each floor reaches the rubble in turn.
            double start = .06 + .22 * distance;
            double travel = .42 * Math.Sqrt((level + 1d) / count);
            double t = Math.Clamp((sinceCollapse / Duration - start) / travel, 0, 1);
            return t * t;
        }
    }
}
