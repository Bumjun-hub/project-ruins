#if RUINS_BENCHMARK || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using ProjectRuins.Simulation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace ProjectRuins.WorldGeneration
{
    public static class IntersectionBenchmark
    {
        private enum Shot { Start, Middle, Late, Eye, Drone, Move, Normal, Fast, Reverse, Seek, Climate, Return }
        private const int Warmup = 40, Frames = 120;

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ruinsBenchmark") < 0) return;
            Application.runInBackground = true;
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            if (!world) { Application.Quit(1); return; }
            world.StartCoroutine(Run(world, Camera.main));
        }
#endif

        public static IEnumerator Run(IntersectionWorld world, Camera eye)
        {
            bool complete = false;
            int sync = QualitySettings.vSyncCount;
            int limit = Application.targetFrameRate;
            try
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return null;
                Debug.Log($"QA scene={Time.realtimeSinceStartupAsDouble:F3}s seed={world.Seed} " +
                    $"{Application.unityVersion} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} " +
                    $"{QualitySettings.names[QualitySettings.GetQualityLevel()]} LOD={QualitySettings.lodBias} " +
                    $"vSync={QualitySettings.vSyncCount} {eye.pixelWidth}x{eye.pixelHeight}");
                if (eye.pixelWidth != 1920 || eye.pixelHeight != 1080)
                    throw new InvalidOperationException("Expected 1920x1080");
                world.Clock.Pause();
                world.Generate(1707);
                eye.fieldOfView = 57;
                yield return null;
                ReportMeshes(world);
                using var year = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Ruins.Year");
                using var growth = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Ruins.Growth");
                using var instances = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Ruins.Instances");
                using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
                using var render = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread");
                using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
                using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
                using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
                using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
                using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                var timings = new FrameTiming[1];
                var samples = new double[Frames];
                Debug.Log("QA pass,shot,mean,p95,max,main,render,gpu,gcBytes,batches,setPass,tris,draws,unityMiB,gfxMiB,year,applyMs,growthMs,instanceMs,plantBatches");
                for (int pass = 1; pass <= 2; pass++)
                foreach (Shot shot in Enum.GetValues(typeof(Shot)))
                {
                    var clock = world.Clock;
                    clock.Pause();
                    world.SetClimate(DecayEnvironment.Baseline);
                    clock.Seek(shot switch
                    {
                        Shot.Start or Shot.Return => 0,
                        Shot.Middle or Shot.Normal or Shot.Fast => 50,
                        Shot.Reverse => 950,
                        _ => 1000
                    });
                    eye.transform.position = new Vector3(-4, 10, -29);
                    eye.transform.LookAt(new Vector3(1, 3.9f, 0));
                    if (shot == Shot.Eye)
                    {
                        eye.transform.position = new Vector3(11, 1.57f, -1.5f);
                        eye.transform.LookAt(new Vector3(21, 1.75f, 3));
                    }
                    if (shot == Shot.Drone)
                        eye.transform.SetPositionAndRotation(new Vector3(0, 30, -19), Quaternion.Euler(55, 0, 0));
                    if (shot is Shot.Normal or Shot.Fast or Shot.Reverse)
                    {
                        clock.SetRate(shot == Shot.Normal ? 1 : shot == Shot.Fast ? 100 : -100);
                        clock.Play();
                    }

                    double total = 0, gpu = 0;
                    long start = Stopwatch.GetTimestamp();
                    long plantBatches = 0;
                    long apply = 0, plants = 0, submit = 0;
                    long cpu = 0, thread = 0, alloc = 0, batch = 0, set = 0, tris = 0, draws = 0;
                    int gpuSamples = 0, renderSamples = 0;
                    double renderTime = 0;
                    for (int i = -Warmup; i < Frames; i++)
                    {
                        if (shot == Shot.Seek) clock.Seek((i & 1) * 1000);
                        if (shot == Shot.Climate)
                            world.SetClimate(ClimateModel.Preset((i & 1) == 0 ? ClimatePreset.Arid : ClimatePreset.Tropical));
                        if (shot == Shot.Move)
                            eye.transform.position = new Vector3(-4 + i * .08f, 10, -29 + i * .12f);
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        long end = Stopwatch.GetTimestamp();
                        double elapsed = (end - start) * 1000d / Stopwatch.Frequency;
                        start = end;
                        if (i < 0) continue;
                        samples[i] = elapsed;
                        total += samples[i];
                        plantBatches += world.PlantBatches;
                        apply += Value(year);
                        plants += Value(growth);
                        submit += Value(instances);
                        cpu += Value(main);
                        thread += Value(render);
                        alloc += Value(gc);
                        batch += Value(batches);
                        set += Value(passes);
                        tris += Value(triangles);
                        draws += Value(calls);
                        if (FrameTimingManager.GetLatestTimings(1, timings) == 0) continue;
                        if (timings[0].gpuFrameTime > 0)
                        {
                            gpu += timings[0].gpuFrameTime;
                            gpuSamples++;
                        }
                        if (timings[0].cpuRenderThreadFrameTime > 0)
                        {
                            renderTime += timings[0].cpuRenderThreadFrameTime;
                            renderSamples++;
                        }
                    }
                    if (draws <= 0 || tris <= 0)
                        throw new InvalidOperationException("No rendered frames. Check the graphics device and window visibility.");
                    Array.Sort(samples);
                    const double ms = 1e-6 / Frames;
                    const double mib = 1.0 / 1048576;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "QA {0},{1},{2:F3},{3:F3},{4:F3},{5:F3},{6:F3},{7:F3},{8},{9},{10},{11},{12},{13:F1},{14:F1},{15:F2},{16:F3},{17:F3},{18:F3},{19}",
                        pass, shot, total / Frames, samples[Frames * 95 / 100 - 1], samples[^1],
                        cpu * ms, renderSamples > 0 ? renderTime / renderSamples : thread * ms,
                        gpuSamples == 0 ? -1 : gpu / gpuSamples,
                        alloc / Frames, batch / Frames, set / Frames, tris / Frames, draws / Frames,
                        Profiler.GetTotalAllocatedMemoryLong() * mib, Profiler.GetAllocatedMemoryForGraphicsDriver() * mib, clock.Year,
                        apply * ms, plants * ms, submit * ms, plantBatches / Frames));
#if !UNITY_EDITOR
                    if (pass == 1 && shot is Shot.Start or Shot.Middle or Shot.Late or Shot.Eye or Shot.Drone)
                    {
                        string path = Path.Combine(Application.dataPath, "..", "QA-" + shot + ".png");
                        ScreenCapture.CaptureScreenshot(path);
                        yield return null;
                    }
#endif
                }
                complete = true;
            }
            finally
            {
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = limit;
                if (!Application.isEditor) Application.Quit(complete ? 0 : 1);
            }
        }

        private static void ReportMeshes(IntersectionWorld world)
        {
            long trees = 0, buildings = 0, horizon = 0;
            foreach (var mesh in world.GeneratedMeshes)
            {
                string name = mesh.name;
                long bytes = Profiler.GetRuntimeMemorySizeLong(mesh);
                if (name.EndsWith(" - backdrop", StringComparison.Ordinal)) horizon += bytes;
                else if (name.Contains("-tree-") || name.Contains("-yard-")) trees += bytes;
                else if (name.Contains("-corner") || name.Contains("-residence")) buildings += bytes;
            }
            Debug.Log($"QA meshBytes trees={trees} buildings={buildings} backdrop={horizon}");
        }

        private static long Value(ProfilerRecorder recorder) => recorder.Valid ? recorder.LastValue : -1;
    }
}
#endif
