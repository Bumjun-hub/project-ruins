using System;

namespace ProjectRuins.Simulation
{
    // Axes are already mapped to the building's local frame. Drop is a fraction
    // of the available travel, since each stack has a different layer depth.
    public readonly struct PlatePose
    {
        public readonly float Drop, X, Z, Qx, Qy, Qz, Qw;

        internal PlatePose(float drop, float x, float z, float qx, float qy, float qz)
        {
            Drop = drop;
            X = x;
            Z = z;
            Qx = qx;
            Qy = qy;
            Qz = qz;
            Qw = MathF.Sqrt(Math.Max(0, 1 - qx * qx - qy * qy - qz * qz));
        }
    }

    internal static partial class ShopMotion
    {
        internal static Track[] Stack(int count, bool alternate) => count switch
        {
            1 => alternate ? Stack11 : Stack10,
            2 => alternate ? Stack21 : Stack20,
            3 => alternate ? Stack31 : Stack30,
            4 => alternate ? Stack41 : Stack40,
            _ => throw new ArgumentOutOfRangeException(nameof(count))
        };

        internal sealed class Track
        {
            private const int Stride = 6;
            private readonly short[] keys;
            public readonly int Release, Contact;
            public int End => 2 * (keys.Length / Stride - 1);

            public Track(int release, int contact, short[] keys)
            {
                this.keys = keys;
                Release = release;
                Contact = contact;
                if (keys.Length % Stride != 0 || release < 0 || release >= contact || contact >= End)
                    throw new ArgumentException("Invalid baked plate track.");
            }

            public PlatePose Sample(double frame, int side, int depth)
            {
                if (frame <= Release) return new PlatePose(0, 0, 0, 0, 0, 0);
                // The first release can fall between two keys. Hold the rest pose until then.
                double key = Math.Min(frame, End) * .5;
                int index = Math.Min((int)key, End / 2 - 1);
                double first = Math.Max(Release, index * 2);
                float blend = (float)((2 * key - first) / (2 * index + 2 - first));
                float Read(int channel)
                {
                    int i = index * Stride + channel;
                    return keys[i] + (keys[i + Stride] - keys[i]) * blend;
                }

                // Blender (x,y,z) -> (side*x,z,depth*y). Quaternion vector parts
                // transform as axial vectors, including the handedness change.
                return new PlatePose(Read(0) / 10000, side * Read(1) / 1000, depth * Read(2) / 1000,
                    -depth * Read(3) / 32767, -side * depth * Read(5) / 32767, -side * Read(4) / 32767);
            }
        }
    }
}
