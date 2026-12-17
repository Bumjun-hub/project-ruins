using System;

namespace ProjectRuins.Simulation
{
    // One session is advanced by the host. Loaded areas only observe changes.
    public sealed class CitySession
    {
        public SimulationClock Clock { get; } = new();
        public DecayEnvironment Climate { get; private set; } = DecayEnvironment.Baseline;
        public int Seed { get; private set; }
        public event Action ClimateChanged;

        public CitySession(int seed) => Seed = seed;
        public void SetClimate(DecayEnvironment value)
        {
            if (Climate.Equals(value)) return;
            Climate = value;
            ClimateChanged?.Invoke();
        }

        public void SetSeed(int seed) => Seed = seed;
        public void Advance(double seconds) => Clock.Advance(seconds);
    }
}
