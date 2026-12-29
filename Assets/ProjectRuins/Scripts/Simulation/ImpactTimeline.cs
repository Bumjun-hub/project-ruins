using System;

namespace ProjectRuins.Simulation
{
    // Sample world events onto the output clock once. No dependence on playback speed or render order.
    public sealed class ImpactTimeline
    {
        public const int Fps = 30;
        public readonly struct Cue
        {
            public readonly float Release, Impact, Dust, Pitch, Roll, Lift;
            internal Cue(float release, float impact, float dust, float pitch, float roll, float lift)
            {
                Release = release;
                Impact = impact;
                Dust = dust;
                Pitch = pitch;
                Roll = roll;
                Lift = lift;
            }
        }

        private readonly Cue[] cues;
        public int Count => cues.Length;
        public Cue this[int frame] => cues[frame];

        // Ambient wind and rainfall only, without events from EP.01 buildings.
        public ImpactTimeline(int frames)
        {
            if (frames < 2 || frames > Fps * 60) throw new ArgumentOutOfRangeException(nameof(frames));
            cues = new Cue[frames];
        }

        public ImpactTimeline(int seed, DecayEnvironment climate, double[] years, string focus = null)
        {
            if (years == null || years.Length < 2 || years.Length > Fps * 60)
                throw new ArgumentException("Invalid film length.", nameof(years));
            int forward = years.Length;
            for (int i = 0; i < years.Length; i++)
            {
                if (!double.IsFinite(years[i]) || years[i] < 0 || years[i] > SimulationClock.MaxYear)
                    throw new ArgumentOutOfRangeException(nameof(years));
                if (i > 0 && years[i] < years[i-1] && forward == years.Length) forward = i;
                if (i >= forward && years[i] > years[i-1])
                    throw new ArgumentException("Expected a shot with at most one return.", nameof(years));
            }
            cues = new Cue[years.Length];
            // Return shots hold the apex for two identical frames. The second belongs to restoration.
            if (forward < years.Length && forward > 1 && years[forward-1] == years[forward-2]) forward--;
            var releases = new int[forward];
            var contacts = new int[forward];
            bool found = false;
            foreach (var site in IntersectionPlan.Generate(seed))
            {
                if (site.Floors == 0 || focus != null && site.Id != focus) continue;
                found = true;
                double start = new StructurePlan(seed, site, climate).CollapseYear;
                if (start >= years[forward-1] || start + CollapseSequence.Duration < years[0]) continue;
                int rows = CollapseSequence.Rows(site);
                for (int bay = 0; bay < StructurePlan.Bays(site); bay++)
                for (int row = 0; row < rows; row++)
                for (int floor = StructurePlan.RemainingFloors(site, bay); floor < site.Floors; floor++)
                {
                    var fall = CollapseSequence.ForCell(site, bay, row, floor);
                    Mark(start + fall.Release, releases);
                    Mark(start + fall.Impact, contacts);
                }
            }
            if (!found) throw new ArgumentException("Unknown building.", nameof(focus));

            // A take may compress many floors into one frame. Saturate their combined energy.
            float dust = 0;
            float gain = focus == null ? .65f : 1;
            for (int i = 0; i < forward; i++)
            {
                float hit = gain * (1 - MathF.Exp(-.38f * contacts[i]));
                float crack = gain * (1 - MathF.Exp(-.32f * releases[i]));
                dust = Math.Min(1, dust * .925f + hit * .41f);
                float pitch = 0, roll = 0, lift = 0;
                for (int k = 0; k <= Math.Min(i, 14); k++)
                {
                    float t = k / (float)Fps;
                    float energy = (k == 0 ? hit : cues[i-k].Impact) * MathF.Exp(-10 * t);
                    pitch += energy * MathF.Cos(51 * t);
                    roll += energy * MathF.Sin(37 * t + .49f);
                    lift -= energy * MathF.Cos(42 * t);
                }
                float fade = forward == years.Length ? 1 : Math.Min(1, (forward - 1 - i) / 9f);
                cues[i] = new Cue(crack, hit, dust * fade, .49f * Bound(pitch), .31f * Bound(roll), .054f * Bound(lift));
            }

            static float Bound(float v) => Math.Max(-1, Math.Min(1, v));

            void Mark(double year, int[] counts)
            {
                if (year <= years[0] || year > years[forward-1]) return;
                int low = 1, high = forward - 1;
                while (low < high)
                {
                    int mid = (low + high) / 2;
                    if (years[mid] < year) low = mid + 1;
                    else high = mid;
                }
                counts[low]++;
            }
        }
    }
}
