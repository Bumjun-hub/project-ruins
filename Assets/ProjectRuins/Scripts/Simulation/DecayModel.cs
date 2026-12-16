using System;

namespace ProjectRuins.Simulation
{
    public enum DecayMaterial { Asphalt, Concrete, PaintedSteel, Steel, Wood, Glass }

    public readonly struct DecayState
    {
        public readonly double Wear, Corrosion;

        public DecayState(double wear, double corrosion)
        {
            Wear = Unit(wear, nameof(wear));
            Corrosion = Unit(corrosion, nameof(corrosion));
        }

        internal static double Unit(double value, string name)
        {
            if (!(value >= 0 && value <= 1)) throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }

    // All four inputs are normalized artistic controls, not physical measurements.
    public readonly struct DecayEnvironment : IEquatable<DecayEnvironment>
    {
        public static readonly DecayEnvironment Baseline = new DecayEnvironment(.5, .5, .5, .5);
        public readonly double Heat, Humidity, Rain, Wind;

        public bool Equals(DecayEnvironment other) => Heat == other.Heat && Humidity == other.Humidity &&
            Rain == other.Rain && Wind == other.Wind;

        public override bool Equals(object obj) => obj is DecayEnvironment c && Equals(c);
        public override int GetHashCode() => HashCode.Combine(Heat, Humidity, Rain, Wind);

        public DecayEnvironment(double heat, double humidity, double rain, double wind)
        {
            Heat = DecayState.Unit(heat, nameof(heat));
            Humidity = DecayState.Unit(humidity, nameof(humidity));
            Rain = DecayState.Unit(rain, nameof(rain));
            Wind = DecayState.Unit(wind, nameof(wind));
        }
    }

    /// <summary>Immutable per-surface inputs. Evaluate always starts at year zero.</summary>
    public sealed class DecayModel
    {
        public const int Version = 1;
        public DecayMaterial Material { get; }
        public DecayState Initial { get; }
        private readonly double wearRate, corrosionRate;

        public DecayModel(int seed, string id, DecayMaterial material, DecayState initial = default,
            int rulesVersion = Version)
        {
            if (rulesVersion != Version) throw new ArgumentOutOfRangeException(nameof(rulesVersion));
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Expected a stable ID.", nameof(id));
            Material = material;
            Initial = initial;
            // Years to halve the remaining unaffected fraction at nominal exposure.
            (double wearYears, double rustYears) = material switch
            {
                DecayMaterial.Asphalt => (35, 0),
                DecayMaterial.Concrete => (120, 0),
                DecayMaterial.PaintedSteel => (55, 45),
                DecayMaterial.Steel => (75, 25),
                DecayMaterial.Wood => (18, 0),
                DecayMaterial.Glass => (160, 0),
                _ => throw new ArgumentOutOfRangeException(nameof(material))
            };
            if (rustYears == 0 && initial.Corrosion != 0)
                throw new ArgumentException("Rust requires metal.", nameof(initial));

            double Variation(string channel) => .8 + .4 *
                IntersectionPlan.Sample(seed, id + "/decay/" + rulesVersion + "/" + channel) / uint.MaxValue;
            wearRate = Variation("wear") / wearYears;
            corrosionRate = rustYears == 0 ? 0 : Variation("rust") / rustYears;
        }

        public DecayState Evaluate(double year) => Evaluate(year, DecayEnvironment.Baseline);

        public DecayState Evaluate(double year, DecayEnvironment environment)
        {
            if (double.IsNaN(year) || double.IsInfinity(year)) throw new ArgumentOutOfRangeException(nameof(year));
            year = Math.Clamp(year, SimulationClock.MinYear, SimulationClock.MaxYear);
            if (year == 0) return Initial;
            double wear = ClimateModel.WearRate(environment);
            double rust = ClimateModel.RustRate(environment);
            return new DecayState(Advance(Initial.Wear, wearRate * year * wear),
                Advance(Initial.Corrosion, corrosionRate * year * rust));
        }

        private static double Advance(double initial, double exposure) =>
            initial + (1 - initial) * (1 - Math.Pow(.5, exposure));

        // Primary surface only. Living trees belong to the vegetation rules.
        public static DecayMaterial? PrimaryMaterial(SiteKind kind) => kind switch
        {
            SiteKind.Junction or SiteKind.Road => DecayMaterial.Asphalt,
            SiteKind.Pavement or SiteKind.Shop or SiteKind.Apartment => DecayMaterial.Concrete,
            SiteKind.Car or SiteKind.Signal or SiteKind.Lamp => DecayMaterial.PaintedSteel,
            SiteKind.Shelter or SiteKind.Bin => DecayMaterial.Steel,
            SiteKind.Bench => DecayMaterial.Wood,
            SiteKind.Tree => null,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
