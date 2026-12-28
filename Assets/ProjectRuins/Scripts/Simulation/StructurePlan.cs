using System;

namespace ProjectRuins.Simulation
{
    public enum DamageStage { Intact, BrokenGlass, ExposedFacade, PartialCollapse, Ruins }

    // Fictional milestones for the intersection, in years since abandonment.
    public sealed class StructurePlan
    {
        public const int Version = 1;
        public double GlassYear { get; }
        public double FacadeYear { get; }
        public double CollapseYear { get; }
        public double RuinYear { get; }

        private readonly (double glass, double wall, double collapse, double remaining) baseline;

        public StructurePlan(int seed, Site site, int version = Version)
            : this(seed, site, DecayEnvironment.Baseline, version) { }

        public StructurePlan(int seed, Site site, DecayEnvironment climate, int version = Version)
            : this(SampleBaseline(seed, site, version), climate) { }

        internal static (double, double, double, double) SampleBaseline(int seed, Site site, int version = Version)
        {
            if (version != Version) throw new ArgumentOutOfRangeException(nameof(version));
            if (site.Floors == 0 || string.IsNullOrWhiteSpace(site.Id))
                throw new ArgumentException("Expected a building with a stable ID.", nameof(site));

            double Sample(string channel) =>
                IntersectionPlan.Sample(seed, site.Id + "/structure/" + Version + "/" + channel) / (double)uint.MaxValue;
            double strength = Sample("strength");
            double glass = Math.Round(4 + 10 * Sample("glass"));
            double wall = Math.Round(16 + 18 * Sample("wall"));
            double collapse = Math.Round(37 + 54 * strength + (site.Kind == SiteKind.Apartment ? 8 : 0));
            double remaining = Math.Round(45 + 140 * strength + 9 * site.Floors);

            return (glass, wall, collapse, remaining);
        }

        // Always rescale the original samples, never the last climate's rounded years.
        public StructurePlan ForClimate(DecayEnvironment climate) => new(baseline, climate);

        private StructurePlan((double glass, double wall, double collapse, double remaining) baseline,
            DecayEnvironment climate)
        {
            this.baseline = baseline;
            (GlassYear, FacadeYear, CollapseYear, RuinYear) = Milestones(baseline, climate);
        }

        internal static (double glass, double facade, double collapse, double ruin) Milestones(
            (double, double, double, double) baseline, DecayEnvironment climate)
        {
            var (glass, wall, collapse, remaining) = baseline;
            // Scale the intervals, not the absolute thresholds, so stages cannot overtake one another.
            double rate = ClimateModel.StructureRate(climate);
            double first = Math.Round(glass / ClimateModel.GlassRate(climate));
            double facade = first + Math.Round((wall - glass) / ClimateModel.WearRate(climate));
            double fall = facade + Math.Round((collapse - wall) / rate);
            return (first, facade, fall, fall + Math.Round(remaining / rate));
        }

        public DamageStage Evaluate(double year)
        {
            if (double.IsNaN(year) || double.IsInfinity(year))
                throw new ArgumentOutOfRangeException(nameof(year));
            if (year >= RuinYear) return DamageStage.Ruins;
            if (year >= CollapseYear) return DamageStage.PartialCollapse;
            if (year >= FacadeYear) return DamageStage.ExposedFacade;
            return year >= GlassYear ? DamageStage.BrokenGlass : DamageStage.Intact;
        }

        // Local X runs along the storefront. Both opposing facades share the same cut.
        public static int Bays(Site site) => (int)((site.Width - 1.4f) / 2.85f);

        public static int RemainingFloors(Site site, int bay)
        {
            int bays = Bays(site);
            int distance = (site.Variant & 1) == 0 ? bay : bays - 1 - bay;
            if (distance == 0) return 1;
            if (distance < (bays + 1) / 2) return Math.Max(2, site.Floors - 1 - site.Variant % 2);
            return site.Floors;
        }
    }
}
