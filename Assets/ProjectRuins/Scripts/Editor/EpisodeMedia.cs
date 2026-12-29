using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using ProjectRuins.Cinematics;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectRuins.Editor
{
    // Offline render. All shot boundaries and changes in the world use frame numbers.
    public static class EpisodeMedia
    {
        private const int Rate = TimelapseShot.Fps;
        private static readonly Vector3 Start = new(-4, 10, -29);
        private static readonly Vector3 Centre = new(1, 3.9f, 0);

        public static void Capture() => BeginCapture(Sequence());

        public static void CaptureNeighborhood() => BeginCapture(Neighborhood());

        private static void BeginCapture(IEnumerable<int> sequence)
        {
            if (!Application.isBatchMode || Application.isPlaying)
                throw new InvalidOperationException("Use the Editor in batch mode.");
            var frames = sequence.GetEnumerator();
            EditorApplication.update += Step;
            void Step()
            {
                try
                {
                    if (frames.MoveNext())
                    {
                        // Let Unity retire per-camera draw calls before rendering the next year.
                        EditorApplication.QueuePlayerLoopUpdate();
                        return;
                    }
                }
                catch (Exception error)
                {
                    EditorApplication.update -= Step;
                    Debug.LogException(error);
                    frames.Dispose();
                    EditorApplication.Exit(1);
                    return;
                }
                EditorApplication.update -= Step;
                frames.Dispose();
                EditorApplication.Exit(0);
            }
        }

        private static IEnumerable<int> Neighborhood()
        {
            EditorSceneManager.OpenScene(NeighborhoodScene.ScenePath);
            var world = UnityEngine.Object.FindAnyObjectByType<NeighborhoodWorld>();
            var eye = Camera.main;
            world.Clock.Pause();
            world.SetClimate(DecayEnvironment.Baseline);
            if (world.Seed != IntersectionPlan.DefaultSeed) world.Generate(IntersectionPlan.DefaultSeed);
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings",
                $"EP02-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}"));
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                yield return -1;
                foreach (bool portrait in new[] { false, true })
                {
                    var shot = new NeighborhoodShot(world.View.Lots[3], portrait);
                    int width = portrait ? 1080 : 1920, height = portrait ? 1920 : 1080;
                    string format = portrait ? "Vertical" : "Landscape";
                    eye.aspect = (float)width / height;
                    eye.fieldOfView = shot.Fov;
                    using var effects = new FilmEffects(world, eye, shot, false);
                    string settings = $"path={format},seconds={shot.Frames/NeighborhoodShot.Fps},cut=1";
                    using var take = new IntersectionMovie(null, Path.Combine(folder, format), width, height,
                        settings, effects, world);
                    for (int i = -4; i < shot.Frames; i++)
                    {
                        world.ApplyShot(shot, Math.Max(0, i));
                        if (i < 0) eye.Render();
                        else
                        {
                            string still = i == 0 ? "Year-0000.png" : i == shot.Frames-1 ? "Year-1000.png" :
                                i == shot.Frames/4 ? "Yard.png" : i == shot.Frames*13/30 ? "Door.png" :
                                i == shot.Frames*7/10 ? "Roof.png" : null;
                            take.Write(eye, i, still);
                            if (i % 150 == 0) Debug.Log($"[EP02] {format} frame {i}");
                        }
                        yield return i;
                    }
                    take.Complete();
                }
            }
            finally { ShaderUtil.allowAsyncCompilation = asyncShaders; }
            Debug.Log("[EP02] Media complete " + folder);
        }

        private static IEnumerable<int> Sequence()
        {
            EditorSceneManager.OpenScene(IntersectionScene.ScenePath);
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            var eye = Camera.main;
            world.Clock.Pause();
            world.SetClimate(DecayEnvironment.Baseline);
            if (world.Seed != IntersectionPlan.DefaultSeed) world.Generate(IntersectionPlan.DefaultSeed);
            var shop = world.PilotShop;
            var fall = new TimelapseShot(shop.Placement, shop.Structure, ShotYears.Fall, 6);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings",
                $"EP01-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}"));
            Directory.CreateDirectory(folder);
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                yield return -1;
                foreach (var frame in Render(false, 30)) yield return frame;
                foreach (var frame in Render(true, 15)) yield return frame;
            }
            finally { ShaderUtil.allowAsyncCompilation = asyncShaders; }
            Debug.Log("[EP01] Media complete " + folder);

            IEnumerable<int> Render(bool portrait, int seconds)
            {
                int width = portrait ? 1080 : 1920;
                int height = portrait ? 1920 : 1080;
                string format = portrait ? "Vertical" : "Portfolio";
                eye.aspect = (float)width / height;
                eye.fieldOfView = portrait ? 76 : 57;
                // Resolve shader variants and LODs at the opening pose before encoding frame zero.
                world.Clock.Seek(0);
                var opening = portrait ? Vertical(0, 1).Item2 : Landscape(0, fall).Item2;
                eye.transform.SetPositionAndRotation(opening.position, opening.rotation);
                var preview = RenderTexture.GetTemporary(width, height, 24);
                var original = eye.targetTexture;
                try
                {
                    eye.targetTexture = preview;
                    for (int i = 0; i < 4; i++)
                    {
                        eye.Render();
                        yield return -1;
                    }
                }
                finally
                {
                    eye.targetTexture = original;
                    RenderTexture.ReleaseTemporary(preview);
                }
                int last = Rate * seconds - 1;
                var years = new double[last+1];
                for (int i = 0; i <= last; i++)
                    years[i] = (portrait ? Vertical(i, last) : Landscape(i, fall)).Item1;
                var options = FilmOptions.Standard | (portrait ? FilmOptions.Portrait : FilmOptions.None);
                using var effects = new FilmEffects(world, eye, years, null, options, false);
                var settings = $"path={format},width={width},height={height},seconds={seconds},cut=3";
                using var take = new IntersectionMovie(world, Path.Combine(folder, format), width, height, settings, effects);
                double previous = 0;
                for (int i = 0; i <= last; i++)
                {
                    var (year, pose) = portrait ? Vertical(i, last) : Landscape(i, fall);
                    if (!double.IsFinite(year) || year < previous || year > 1000)
                        throw new InvalidOperationException($"Invalid year at {format} frame {i}");
                    previous = year;
                    world.Clock.Seek(year);
                    pose = effects.Apply(pose, i);
                    eye.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    string still = i == 0 ? "Year-0000.png" : i == last ? "Year-1000.png" :
                        i == Rate * 14 + 24 && !portrait ? "Collapse.png" : null;
                    take.Write(eye, i, still);
                    if (i % 150 == 0) Debug.Log($"[EP01] {format} frame {i}/{last}");
                    yield return i;
                }
                take.Complete();
            }
        }

        private static Pose Look(Vector3 eye, Vector3 target) =>
            new(eye, Quaternion.LookRotation(target - eye));

        private static (double, Pose) Vertical(int frame, int last)
        {
            double t = (double)frame / last;
            // Give the first century more than half of the reel, then accelerate.
            double year = 50 * t + 260 * Math.Pow(t, 3) + 690 * Math.Pow(t, 15);
            return (year, Look(new Vector3(-1.5f, 11, -29), new Vector3(.5f, 3.2f, 0)));
        }

        private static (double, Pose) Landscape(int frame, TimelapseShot fall)
        {
            double collapse = fall.Sample(0, default).year;
            double Segment(int first, int end) => (frame - first * Rate) / (double)((end - first) * Rate - 1);
            float Ease(double value) => Mathf.SmoothStep(0, 1, (float)value);
            if (frame < 5 * Rate)
            {
                double t = Segment(0, 5);
                return (12 * t, Look(Vector3.Lerp(Start, new Vector3(-3, 8, -25), Ease(t)), Centre));
            }
            if (frame < 9 * Rate)
            {
                double t = Segment(5, 9);
                return (12 + (collapse - 14) * t, Look(new Vector3(11, 1.57f, -1.5f + 1.2f * Ease(t)),
                    new Vector3(21, 1.75f, 3)));
            }
            if (frame < 11 * Rate)
            {
                double t = (frame - 9 * Rate) / (2d * Rate);
                var pose = fall.Sample(0, default).pose;
                pose.position -= pose.forward * (1.4f * (1 - Ease(t)));
                return (collapse - 2 + 2 * t, pose);
            }
            if (frame < 17 * Rate) return fall.Sample(frame - 11 * Rate, default);
            if (frame < 25 * Rate)
            {
                double t = Segment(17, 25);
                double settled = collapse + CollapseSequence.Duration;
                float angle = Mathf.Lerp(.68f, -.18f, Ease(t));
                var eye = new Vector3(23 * Mathf.Sin(angle), 30, -23 * Mathf.Cos(angle));
                return (settled + (185 - settled) * t, Look(eye, new Vector3(0, 1, 0)));
            }
            double end = Segment(25, 30);
            return (185 + 815 * end * end, Look(Start + new Vector3(0, 2, 3) * (1 - Ease(end)), Centre));
        }
    }
}
