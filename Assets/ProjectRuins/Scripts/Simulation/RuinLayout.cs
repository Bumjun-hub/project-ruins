using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    // The foundation mesh and the seed bank use the same footprints, in site-local metres.
    public sealed class RuinLayout
    {
        public const float Deck = .3f, Skin = .18f, Column = .32f;
        public readonly struct Block
        {
            public readonly float X, Z, Rx, Rz, Height, Phase;
            public readonly int Tint;
            private readonly uint ring;

            internal Block(float x, float z, float rx, float rz, ref uint state)
            {
                X = x; Z = z; Rx = rx; Rz = rz;
                Height = (.19f + Next(ref state) * Next(ref state) * .84f) * (rx + rz);
                Tint = Next(ref state) < .18f ? 0 : Next(ref state) < .5f ? 1 : 2;
                Phase = Next(ref state) * (float)Math.PI;
                ring = state;
                // Preserve the original twelve samples for the six corners.
                for (int i = 0; i < 12; i++) Next(ref state);
            }

            public void Rim(Span<(float scale, float height)> points)
            {
                if (points.Length < 6) throw new ArgumentException("Six rim points required.", nameof(points));
                uint state = ring;
                for (int i = 0; i < 6; i++)
                    points[i] = (.52f + .4f * Next(ref state), Height * (.27f + .69f * Next(ref state)));
            }
        }

        private static float Next(ref uint state)
        {
            state = unchecked(1664525u * state + 1013904223u);
            return (state >> 8) / 16777216f;
        }

        public static float ColumnAxis(int index, int count, float pitch)
        {
            const float inset = Skin + Column / 2;
            return (index - count * .5f) * pitch + (index == 0 ? inset : index == count ? -inset : 0);
        }

        private readonly List<Block> blocks = new();
        private readonly (float x, float z)[] posts = new (float, float)[15];
        private readonly float width, depth;
        public IReadOnlyList<Block> Blocks => blocks;
        public (float x, float z) Post(int column, int row)
        {
            if ((uint)column >= 5) throw new ArgumentOutOfRangeException(nameof(column));
            if ((uint)row >= 3) throw new ArgumentOutOfRangeException(nameof(row));
            return posts[column * 3 + row];
        }

        public RuinLayout(Site site)
        {
            if (site.Floors <= 0) throw new ArgumentException("Expected a building.", nameof(site));
            width = site.Width - 1.4f;
            depth = site.Depth - 1.4f;
            int side = (site.Variant & 1) == 0 ? 1 : -1;
            for (int i = 0; i < 5; i++)
            for (int j = 0; j < 3; j++)
                posts[i * 3 + j] = site.Id == CollapseSequence.Pilot
                    ? (ColumnAxis(side > 0 ? 5 - i : i, 5, width / 5), ColumnAxis(j * 2, 5, depth / 5))
                    : (side * (2 - i) * width / 5, (j - 1) * (depth / 2 - 1.2f));

            uint state = (uint)site.Variant;
            float extent = width * .5f;
            for (int attempt = 0; attempt < 2400 && blocks.Count < 360; attempt++)
            {
                float size = attempt < 240 ? 1.55f : attempt < 800 ? .71f : .28f;
                float rx = Math.Min(extent * .85f, size * (.29f + Next(ref state) * .71f));
                float rz = size * (.23f + .66f * Next(ref state));
                float x = (2 * Next(ref state) - 1) * (extent - rx);
                float z = (Next(ref state) - .5f) * (depth - .56f - 2 * rz) - .25f;
                if (Open(x, z, rx, rz)) blocks.Add(new Block(x, z, rx, rz, ref state));
            }
        }

        private bool Open(float x, float z, float rx, float rz)
        {
            foreach (var p in posts)
                if (Math.Abs(x - p.x) < rx + .23f && Math.Abs(z - p.z) < rz + .23f) return false;
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (Math.Abs(x - b.X) < rx + b.Rx && Math.Abs(z - b.Z) < rz + b.Rz) return false;
            }
            return true;
        }

        public bool CanRoot(float x, float z, float radius) =>
            radius > 0 && Math.Abs(x) + radius < width * .5f && Math.Abs(z) + radius < depth * .5f &&
            z + radius < depth * .5f - .5f && Open(x, z, radius, radius);
    }
}
