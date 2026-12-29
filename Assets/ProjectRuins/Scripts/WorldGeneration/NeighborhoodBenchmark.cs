#if RUINS_BENCHMARK || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using ProjectRuins.Cinematics;
using ProjectRuins.Simulation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace ProjectRuins.WorldGeneration
{
    public sealed class NeighborhoodBenchmark : MonoBehaviour
    {
#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ruinsNeighborhood") < 0) return;
            var host = new GameObject("Neighborhood QA");
            DontDestroyOnLoad(host);
            host.AddComponent<NeighborhoodBenchmark>();
        }
#endif
        private IEnumerator Start()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            bool complete = false;
            try
            {
                yield return null;
                var garden = FindAnyObjectByType<NeighborhoodWorld>();
                var eye = Camera.main;
                Debug.Log($"QA02 {Application.unityVersion} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} " +
                    $"{QualitySettings.names[QualitySettings.GetQualityLevel()]} LOD={QualitySettings.lodBias} {eye.pixelWidth}x{eye.pixelHeight}");
                if (!garden || garden.Seed != 1707 || eye.pixelWidth != 1920 || eye.pixelHeight != 1080)
                    throw new InvalidOperationException("Expected EP.02, seed 1707, 1920x1080.");
                using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                var samples = new double[120];
                var timing = new FrameTiming[1];
                Debug.Log("QA02 pass,view,mean,p95,max,gpu,draws,unityMiB,gfxMiB");
                IntersectionWorld city = null;
                for (int scene = 0; scene < 2; scene++)
                {
                    if (scene == 1)
                    {
                        yield return SceneManager.LoadSceneAsync(1);
                        yield return null;
                        city = FindAnyObjectByType<IntersectionWorld>();
                        eye = Camera.main;
                        if (!city || city.Seed != 1707) throw new InvalidOperationException("Expected EP.01 seed 1707.");
                    }
                    var clock = city ? city.Clock : garden.Clock;
                    clock.Pause();
                    for (int pass = 1; pass <= 2; pass++)
                    {
                        foreach (var view in city ? new[] { "Intersection", "Connected", "ConnectedSeek", "Return" } :
                            new[] { "Street", "Roof", "Forest", "GardenSeek" })
                        {
                            bool linked = view.StartsWith("Connected", StringComparison.Ordinal);
                            bool seek = view.EndsWith("Seek", StringComparison.Ordinal);
                            clock.Seek(view == "Forest" ? 1000 : view == "Street" ? 0 : 65);
                            if (city && city.NorthRoad == null && linked)
                            {
                                var timer = Stopwatch.StartNew();
                                city.ObserveNorth(new Vector3(0, 2, 33));
                                Debug.Log($"QA02 attach {timer.Elapsed.TotalMilliseconds:F2}ms");
                            }
                            if (city && !linked) city.ObserveNorth(Vector3.zero);
                            if (city && (city.NorthRoad != null) != linked)
                                throw new InvalidOperationException("Unexpected north link.");
                            if (city && !linked)
                            {
                                eye.transform.position = new Vector3(-4, 10, -29);
                                eye.transform.LookAt(new Vector3(1, 3.9f, 0));
                                eye.fieldOfView = 57;
                            }
                            else
                            {
                                var region = city ? city.NorthRoad : garden.View;
                                var shot = new NeighborhoodShot(region.Lots[3], false);
                                var pose = shot.Mark(view == "Roof" ? GardenView.Roof : GardenView.Street);
                                eye.transform.SetPositionAndRotation(region.Root.TransformPoint(pose.position),
                                    region.Root.rotation * pose.rotation);
                                eye.fieldOfView = shot.Fov;
                            }
                            long start = Stopwatch.GetTimestamp();
                            double total = 0, gpu = 0, calls = 0;
                            int valid = 0;
                            for (int i = -40; i < samples.Length; i++)
                            {
                                if (seek) clock.Seek(65 + Math.Max(i, 0)*.5);
                                FrameTimingManager.CaptureFrameTimings();
                                yield return null;
                                long end = Stopwatch.GetTimestamp();
                                double ms = (end-start)*1000d / Stopwatch.Frequency;
                                start = end;
                                if (i < 0) continue;
                                total += samples[i] = ms;
                                calls += draws.LastValue;
                                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0)
                                {
                                    gpu += timing[0].gpuFrameTime;
                                    valid++;
                                }
                            }
                            if (calls <= 0) throw new InvalidOperationException("Expected a visible window.");
                            Array.Sort(samples);
                            const double mib = 1d/1048576;
                            Debug.Log(FormattableString.Invariant($"QA02 {pass},{view},{total/samples.Length:F2},{samples[113]:F2},{samples[^1]:F2},{(valid > 0 ? gpu/valid : -1):F2},{calls/samples.Length:F0},{Profiler.GetTotalAllocatedMemoryLong()*mib:F1},{Profiler.GetAllocatedMemoryForGraphicsDriver()*mib:F1}"));
                            if (pass == 1)
                            {
                                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", view+".png"));
                                yield return null;
                            }
                        }
                    }
                }
                complete = true;
            }
            finally { if (!Application.isEditor) Application.Quit(complete ? 0 : 1); }
        }
    }
}
#endif
