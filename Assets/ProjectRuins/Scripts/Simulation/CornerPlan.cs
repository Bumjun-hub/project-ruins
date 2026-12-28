using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    public enum FixtureKind { CycleStand, Cabinet, Bollard, Rail }

    // Small fixtures belong to a pavement. Their footprints reserve root clearance,
    // without introducing extra sites, collision surfaces or camera obstacles.
    public readonly struct CornerFixture
    {
        public readonly FixtureKind Kind;
        public readonly float X, Z, HalfX, HalfZ;
        public readonly float LocalX, LocalZ;
        public readonly int Turn;
        public readonly int Variant;

        internal CornerFixture(Site block, FixtureKind kind, float x, float z, float w, float d, int turn, int index)
        {
            Kind = kind;
            LocalX = x - 26;
            LocalZ = z - 26;
            Turn = turn;
            for (int i = 0; i < block.Turn; i++) (x, z) = (z, -x);
            X = x;
            Z = z;
            HalfX = ((block.Turn + turn) % 2 == 0 ? w : d) / 2;
            HalfZ = ((block.Turn + turn) % 2 == 0 ? d : w) / 2;
            Variant = (int)(IntersectionPlan.Sample(block.Variant, $"corner/{kind}/{index}") & int.MaxValue);
        }

        public bool Contains(float x, float z, float margin) =>
            Math.Abs(X - x) < HalfX + margin && Math.Abs(Z - z) < HalfZ + margin;
    }

    public static class CornerPlan
    {
        public static IEnumerable<CornerFixture> Fixtures(Site block)
        {
            if (block.Kind != SiteKind.Pavement || (uint)block.Turn > 3)
                throw new ArgumentException("Expected a pavement in the intersection.", nameof(block));
            int q = block.Turn;
            bool stop = q % 2 == 0;
            // Keep the tactile pads (9.5–11.9 m) and all four road ports unobstructed.
            yield return new CornerFixture(block, FixtureKind.Cabinet, 12.73f, 8.74f, .86f, .57f, 0, 0);
            yield return new CornerFixture(block, FixtureKind.Bollard, 8.51f, 12.18f, .28f, .28f, 0, 0);
            yield return new CornerFixture(block, FixtureKind.Bollard, 12.12f, 8.4f, .25f, .25f, 0, 1);
            yield return new CornerFixture(block, FixtureKind.Rail, 8.46f, 15, 2.1f, .22f, 1, 0);
            if (q == 0)
                yield return new CornerFixture(block, FixtureKind.CycleStand, 20.9f, 10.08f, 2, .72f, 1, 0);
            else if (stop)
                yield return new CornerFixture(block, FixtureKind.CycleStand, 23.1f, 11.85f, 2, .72f, 2, 0);
            else
                yield return new CornerFixture(block, FixtureKind.CycleStand, q == 1 ? 26.2f : 21.8f,
                    10.06f, 2, .72f, q == 1 ? 0 : 2, 0);
        }
    }
}
