using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace ProjectRuins.Editor
{
    public static class BenchmarkBuild
    {
        // For local QA only. Leave Build Profiles and the normal scene list alone.
        public static void Build()
        {
            if (!ApplicationIsReady()) throw new InvalidOperationException("Use batch mode with Windows active.");
            bool timing = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { IntersectionScene.ScenePath },
                    locationPathName = "Builds/QA/ProjectRuinsQA.exe",
                    target = BuildTarget.StandaloneWindows64,
                    extraScriptingDefines = new[] { "RUINS_BENCHMARK" },
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("QA build failed: " + report.summary.result);
            }
            finally { PlayerSettings.enableFrameTimingStats = timing; }
        }

        private static bool ApplicationIsReady() => UnityEngine.Application.isBatchMode &&
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64;
    }
}
