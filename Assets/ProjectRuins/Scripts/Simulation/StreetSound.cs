using System;

namespace ProjectRuins.Simulation
{
    // Original non-musical foley. One interleaved stereo buffer serves both preview and encoding.
    public static class StreetSound
    {
        public const int SampleRate = 48000;
        public const int Channels = 2;
        public const int SamplesPerFrame = SampleRate / ImpactTimeline.Fps;
        public const int Stride = SamplesPerFrame * Channels;

        private struct Noise
        {
            private uint state;
            public Noise(uint seed) => state = seed | 1;
            public float Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state >> 8) * (1f / 8388608) - 1;
            }
        }

        private struct Air
        {
            private float breeze, slow, rain, tick;
            public float Sample(float noise, float wind, float wet)
            {
                breeze += .065f * (noise - breeze);
                slow += .011f * (breeze - slow);
                rain += .38f * (noise - rain);
                tick = noise > .9991f ? .082f : tick * .993f;
                return wind * (.91f * slow + .21f * breeze) +
                    wet * (.022f + tick) * (rain - breeze);
            }
        }

        public static float[] Render(ImpactTimeline timeline, int seed, DecayEnvironment climate)
        {
            if (timeline == null) throw new ArgumentNullException(nameof(timeline));
            var pcm = new float[timeline.Count * Stride];
            var rng = new Noise(unchecked((uint)seed * 2654435761u + 173));
            Air left = default, right = default;
            float body = 0, snap = 0, debris = 0, rattle = 0;
            float bass = 0, low = 0, grain = 0, phase = 0, gust = 0;
            int total = pcm.Length / Channels;
            for (int frame = 0; frame < timeline.Count; frame++)
            {
                var cue = timeline[frame];
                body = Math.Min(1, body + cue.Impact);
                snap = Math.Min(1, snap + cue.Release * .85f + cue.Impact * .49f);
                debris = Math.Min(1, debris + cue.Impact * .59f);
                float wind = (.17f + .36f * (float)climate.Wind) *
                    (.82f + .18f * MathF.Sin(frame * .055f) + .14f * MathF.Cos(frame * .021f));
                for (int i = frame * SamplesPerFrame; i < (frame+1) * SamplesPerFrame; i++)
                {
                    float noise = rng.Next(), a = rng.Next(), b = rng.Next();
                    gust += .00023f * (noise - gust);
                    float air = wind * (1 + gust * 8);
                    float l = left.Sample(a, air, (float)climate.Rain);
                    float r = right.Sample(b, air, (float)climate.Rain);

                    // Concrete impact, descending short thud, sharp fractures and late stone scatter.
                    low += .042f * (noise - low);
                    bass += .009f * (low - bass);
                    grain += .27f * (noise - grain);
                    if (a > .9988f) rattle = debris;
                    phase += .0051f + .0058f * body;
                    if (phase > 6.2831853f) phase -= 6.2831853f;
                    float thud = body * (.28f * MathF.Sin(phase) + 2.9f * bass + .74f * low);
                    float rock = thud + snap * (.38f * grain + .085f * noise) + debris * .29f * low;
                    float grit = .032f * debris + .14f * rattle;
                    const float fade = SampleRate * .09f;
                    float gain = Math.Min(1, Math.Min(i, total-1-i) / fade);
                    pcm[i*2] = gain * Limit(l + rock + grit * a);
                    pcm[i*2+1] = gain * Limit(r + rock + grit * b);
                    body *= .99988f;
                    snap *= .99925f;
                    debris *= .999954f;
                    rattle *= .997f;
                }
            }
            return pcm;
        }

        private static float Limit(float value) => value / (1 + .78f * Math.Abs(value));
    }
}
