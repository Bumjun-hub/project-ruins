using System;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.Cinematics
{
    public enum ShotPath { Approach, Orbit, Hold, Collapse }
    public enum ShotYears { Millennium, Century, Rewind, Fall, Return, Restore }

    // Preview and export sample the same closed interval, including both endpoints.
    public readonly struct TimelapseShot
    {
        public const int Version = 2;
        public const int Fps = ImpactTimeline.Fps;
        public readonly ShotPath Path;
        public readonly ShotYears Years;
        public readonly int Seconds;
        public readonly string BuildingId;
        private readonly double collapseYear;
        private readonly Pose closeUp;
        public int FrameCount => Seconds * Fps;

        public TimelapseShot(ShotPath path, ShotYears years, int seconds)
        {
            if (path < ShotPath.Approach || path > ShotPath.Hold) throw new ArgumentOutOfRangeException(nameof(path));
            if (years < ShotYears.Millennium || years > ShotYears.Rewind) throw new ArgumentOutOfRangeException(nameof(years));
            if (seconds < 1 || seconds > 60) throw new ArgumentOutOfRangeException(nameof(seconds));
            BuildingId = null;
            collapseYear = 0;
            closeUp = default;
            Path = path;
            Years = years;
            Seconds = seconds;
        }

        public TimelapseShot(Site site, StructurePlan plan, ShotYears years, int seconds)
            : this(ShotPath.Hold, ShotYears.Century, seconds)
        {
            if (site.Floors == 0 || plan == null) throw new ArgumentException("Missing building or structure plan.");
            if (years < ShotYears.Fall || years > ShotYears.Restore) throw new ArgumentOutOfRangeException(nameof(years));
            BuildingId = site.Id;
            Path = ShotPath.Collapse;
            Years = years;
            collapseYear = plan.CollapseYear;
            float side = (site.Variant & 1) == 0 ? -1 : 1;
            // Look back towards the intersection when framing the outer residential plots.
            var turn = Quaternion.Euler(0, 90 * site.Turn, 0);
            var origin = new Vector3(site.X, 0, site.Z);
            bool apartment = site.Kind == SiteKind.Apartment;
            var target = apartment
                ? new Vector3(-2, site.FacadeHeight * .55f, 3)
                : new Vector3(side * 3, site.FacadeHeight * .55f, -4);
            var eye = apartment
                ? new Vector3(side > 0 ? 29 : -2, site.FacadeHeight * 1.23f, side > 0 ? 29 : 37)
                : side > 0 ? new Vector3(1, Math.Max(16, site.FacadeHeight), -23)
                : new Vector3(-11, site.FacadeHeight * 1.04f, -26);
            closeUp = new Pose(origin + turn * eye, turn * Quaternion.LookRotation(target - eye));
        }

        public (double year, Pose pose) Sample(int frame, Pose anchor)
        {
            if (frame < 0 || frame >= FrameCount) throw new ArgumentOutOfRangeException(nameof(frame));
            double fraction = frame / (double)(FrameCount - 1);
            if (Years == ShotYears.Rewind) fraction = (FrameCount - 1 - frame) / (double)(FrameCount - 1);
            if (Path == ShotPath.Collapse)
            {
                int reverse = FrameCount - 1 - frame;
                if (Years == ShotYears.Restore) fraction = reverse / (double)(FrameCount - 1);
                if (Years == ShotYears.Return) fraction = Math.Min(frame, reverse) / (double)(FrameCount / 2 - 1);
                return (collapseYear + fraction * CollapseSequence.Duration, closeUp);
            }
            // Give the first century enough screen time for the changes in the street to read.
            double year = Years == ShotYears.Century ? fraction * 100 :
                SimulationClock.MaxYear * fraction * fraction * fraction;
            if (Path == ShotPath.Hold) return (year, anchor);

            float u = (float)fraction;
            float t = u * u * (3 - 2 * u);
            Vector3 eye, target;
            if (Path == ShotPath.Approach)
            {
                eye = Curve(new Vector3(-3, 2.4f, -29), new Vector3(-4, 3, -14),
                    new Vector3(3, 9, -4), new Vector3(7, 15, 4), t);
                target = Curve(new Vector3(1, 4, 6), new Vector3(2, 5, 10),
                    new Vector3(14, 3, 13), new Vector3(13, 0, 12), t);
            }
            else
            {
                float angle = Mathf.Lerp(-.31f, 1.85f, t);
                eye = new Vector3(Mathf.Sin(angle) * 22, 27 + 6 * Mathf.Sin(t * Mathf.PI), -Mathf.Cos(angle) * 22);
                target = new Vector3(0, 1, 0);
            }
            return (year, new Pose(eye, Quaternion.LookRotation(target - eye, Vector3.up)));
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float s = 1 - t;
            return a * (s * s * s) + b * (3 * s * s * t) + c * (3 * s * t * t) + d * (t * t * t);
        }
    }
}
