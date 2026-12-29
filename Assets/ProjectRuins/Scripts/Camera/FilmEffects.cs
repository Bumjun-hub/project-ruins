using System;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ProjectRuins.Cinematics
{
    [Flags]
    public enum FilmOptions
    {
        None = 0, Shake = 1, Sound = 2, Grade = 4, Portrait = 8,
        Standard = Shake | Sound | Grade
    }

    // Resources only live for the duration of a take. Never modify the scene's shared volume profile.
    public sealed class FilmEffects : IDisposable
    {
        public FilmOptions Options { get; }
        public bool Portrait => (Options & FilmOptions.Portrait) != 0;
        public ImpactTimeline Timeline { get; }
        private readonly Camera camera;
        private readonly Rect originalRect;
        private readonly float originalFov;
        private readonly float[] pcm;
        private GameObject host;
        private VolumeProfile profile;
        private ColorAdjustments grade;
        private AudioSource source;
        private AudioClip clip;
        private bool started, disposed;

        public FilmEffects(IntersectionWorld world, Camera camera, double[] years, string focus,
            FilmOptions options, bool preview)
            : this(camera, world ? world.Seed : throw new ArgumentNullException(nameof(world)), world.Climate,
                new ImpactTimeline(world.Seed, world.Climate, years, focus), options, preview, "EP.01") { }

        public FilmEffects(NeighborhoodWorld world, Camera camera, NeighborhoodShot shot, bool preview)
            : this(camera, world.View.Seed, world.Climate, new ImpactTimeline(shot.Frames),
                FilmOptions.Sound | (shot.Portrait ? FilmOptions.Portrait : FilmOptions.None), preview, "EP.02") { }

        private FilmEffects(Camera camera, int seed, DecayEnvironment climate, ImpactTimeline timeline,
            FilmOptions options, bool preview, string episode)
        {
            if (!camera) throw new ArgumentException("Missing camera.");
            if ((options & ~(FilmOptions.Standard | FilmOptions.Portrait)) != 0)
                throw new ArgumentOutOfRangeException(nameof(options));
            Options = options;
            Timeline = timeline;
            this.camera = camera;
            originalRect = camera.rect;
            originalFov = camera.fieldOfView;
            try
            {
                if (Portrait)
                {
                    camera.fieldOfView = 76;
                    if (preview)
                    {
                        float ratio = (9f / 16) / camera.aspect;
                        float w = Mathf.Min(1, ratio), h = Mathf.Min(1, 1 / ratio);
                        camera.rect = new Rect((1-w)/2, (1-h)/2, w, h);
                    }
                }
                host = new GameObject(episode + " Film") { hideFlags = HideFlags.HideAndDontSave };
                if ((options & FilmOptions.Grade) != 0)
                {
                    profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    profile.hideFlags = HideFlags.HideAndDontSave;
                    grade = profile.Add<ColorAdjustments>();
                    var volume = host.AddComponent<Volume>();
                    volume.isGlobal = true;
                    volume.priority = 100;
                    volume.sharedProfile = profile;
                }
                if ((options & FilmOptions.Sound) == 0) return;
                pcm = StreetSound.Render(Timeline, seed, climate);
                if (!preview || !Application.isPlaying) return;
                if (!Object.FindAnyObjectByType<AudioListener>()) host.AddComponent<AudioListener>();
                source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                clip = AudioClip.Create(episode + " Street", pcm.Length / StreetSound.Channels,
                    StreetSound.Channels, StreetSound.SampleRate, false);
                if (!clip.SetData(pcm, 0)) throw new InvalidOperationException("Could not prepare film sound.");
                source.clip = clip;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public ReadOnlySpan<float> Audio(int frame) => pcm == null ? ReadOnlySpan<float>.Empty :
            pcm.AsSpan(frame * StreetSound.Stride, StreetSound.Stride);

        public Pose Apply(Pose basePose, int frame)
        {
            if (disposed) throw new ObjectDisposedException(nameof(FilmEffects));
            var cue = Timeline[frame];
            if (grade)
            {
                // Retain the morning ACES curve. Airborne dust warms and softens the highlights.
                float dust = cue.Dust;
                grade.postExposure.Override(.23f - .13f * dust);
                grade.contrast.Override(6 - 12 * dust);
                grade.saturation.Override(-14 - 10 * dust);
                grade.colorFilter.Override(new Color(1, .99f - .035f * dust, .972f - .08f * dust));
            }
            if (source)
            {
                int sample = frame * StreetSound.SamplesPerFrame;
                if (!started || Math.Abs(source.timeSamples - sample) > 3 * StreetSound.SamplesPerFrame)
                {
                    source.timeSamples = sample;
                    if (!source.isPlaying) source.Play();
                    started = true;
                }
            }
            if ((Options & FilmOptions.Shake) == 0 || (cue.Lift == 0 && cue.Pitch == 0 && cue.Roll == 0))
                return basePose;
            return new Pose(basePose.position + basePose.rotation * (Vector3.up * cue.Lift),
                basePose.rotation * Quaternion.Euler(cue.Pitch, cue.Roll * .36f, cue.Roll));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (camera && Portrait)
            {
                camera.rect = originalRect;
                camera.fieldOfView = originalFov;
            }
            if (source) source.Stop();
            if (host) host.SetActive(false);
            Release(host);
            Release(clip);
            Release(grade);
            Release(profile);
        }

        private static void Release(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
