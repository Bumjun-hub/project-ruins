using System;

namespace ProjectRuins.Simulation
{
    // Lot centres use the neighbourhood origin. The houses face the road at X = 0.
    public readonly struct GardenLot
    {
        public readonly string Id;
        public readonly int Variant;
        public readonly float X, Z;
        public const float Fence = 11.25f;
        public const float TreeOffset = 3.7f;
        public float TreeZ => (Variant & 4) == 0 ? TreeOffset : -TreeOffset;
        // House-local metres. West lots rotate by half a turn with their furniture.
        public bool OnPatio(float x, float z, float margin = 0) =>
            x >= -6.78f-margin && x <= -4.38f+margin &&
            Math.Abs(z) >= 1.56f-margin && Math.Abs(z) <= 4.56f+margin && z*TreeZ < 0;

        public float Eaves => .45f + Floors * 3;
        public int Floors => 1 + (Variant & 1);

        internal GardenLot(int seed, int side, int row)
        {
            Id = (side < 0 ? "W-" : "E-") + (row + 1);
            Variant = (int)(IntersectionPlan.Sample(seed, Id) & 0x7fffffff);
            X = side * (20 + Variant % 3);
            Z = (row - 1.5f) * 15;
        }

        public float Growth(double year, DecayEnvironment climate)
        {
            if (!double.IsFinite(year) || year < 0 || year > SimulationClock.MaxYear)
                throw new ArgumentOutOfRangeException(nameof(year));
            double pace = (.15 + 1.7 * ClimateModel.Moisture(climate)) * (.7 + .6 * climate.Heat);
            return (float)(1 - Math.Exp(-year * pace / (42 + Variant % 54)));
        }
    }

    public static class NeighborhoodPlan
    {
        public static GardenLot[] Generate(int regionSeed)
        {
            var lots = new GardenLot[8];
            for (int row = 0; row < 4; row++)
            {
                lots[2 * row] = new GardenLot(regionSeed, -1, row);
                lots[2 * row + 1] = new GardenLot(regionSeed, 1, row);
            }
            return lots;
        }
    }
}
