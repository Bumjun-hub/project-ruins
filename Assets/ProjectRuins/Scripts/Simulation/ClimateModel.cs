using System;

namespace ProjectRuins.Simulation
{
    public enum ClimatePreset { Temperate, Arid, Tropical, Cold, StormCoast }

    // Normalized creative controls. Each choice describes the entire period since year zero.
    public static class ClimateModel
    {
        public const int Version = 1;

        public static DecayEnvironment Preset(ClimatePreset preset) => preset switch
        {
            ClimatePreset.Temperate => DecayEnvironment.Baseline,
            ClimatePreset.Arid => new DecayEnvironment(.90, .12, .04, .32),
            ClimatePreset.Tropical => new DecayEnvironment(.78, .96, .94, .48),
            ClimatePreset.Cold => new DecayEnvironment(.08, .42, .28, .55),
            ClimatePreset.StormCoast => new DecayEnvironment(.55, .88, .85, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(preset))
        };

        public static double Moisture(DecayEnvironment c) => (c.Humidity + c.Rain) * .5;
        public static double WearRate(DecayEnvironment c) => .5 + .2 * c.Heat + .5 * Moisture(c) + .3 * c.Wind;
        public static double RustRate(DecayEnvironment c) => Moisture(c) * (1.5 + c.Heat);

        // Glass responds mostly to wind. Later stages depend more on prolonged damp and rust.
        public static double GlassRate(DecayEnvironment c) => .5 + .7 * c.Wind + .2 * c.Rain + .1 * c.Heat;
        public static double StructureRate(DecayEnvironment c) => Math.Max(.4, .65 * WearRate(c) + .35 * RustRate(c));
    }
}
