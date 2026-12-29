using System;

namespace ProjectRuins.Simulation
{
    // Creative timelines. The initial lot, year and climate are the entire input.
    public readonly struct HouseDamage
    {
        public readonly int BrokenGroups;
        public readonly float Door, Porch, Fence, Roof, Furniture;
        public readonly bool Abandoned;

        private HouseDamage(double glassAge, double structuralAge, double gardenAge)
        {
            BrokenGroups = glassAge < 9 ? 0 : glassAge < 18 ? 1 : glassAge < 31 ? 2 : glassAge < 47 ? 3 : 4;
            Door = Ramp(structuralAge, 14, 33);
            Porch = Ramp(structuralAge, 35, 58);
            Fence = Ramp(gardenAge, 17, 41);
            Roof = Ramp(structuralAge, 48, 96);
            Furniture = Ramp(gardenAge, 10, 26);
            Abandoned = gardenAge >= 43;
        }

        private static float Ramp(double age, double start, double end) =>
            (float)Math.Clamp((age - start) / (end - start), 0, 1);

        public static HouseDamage Evaluate(GardenLot lot, double year, DecayEnvironment climate)
        {
            if (lot.Id == null) throw new ArgumentException("Missing garden lot.", nameof(lot));
            if (!double.IsFinite(year) || year < 0 || year > SimulationClock.MaxYear)
                throw new ArgumentOutOfRangeException(nameof(year));
            double Variation(int shift) => .8 + .4 * ((lot.Variant >> shift) & 255) / 255;
            return new HouseDamage(year * ClimateModel.GlassRate(climate) * Variation(0),
                year * ClimateModel.StructureRate(climate) * Variation(8),
                year * ClimateModel.WearRate(climate) * Variation(16));
        }
    }
}
