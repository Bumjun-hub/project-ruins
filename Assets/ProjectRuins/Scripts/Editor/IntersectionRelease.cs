using System;
using System.IO;
using UnityEditor;
using UnityEditor.Analytics;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectRuins.Editor
{
    public static class IntersectionRelease
    {
        // One scene and a fresh directory. Never reuse the development player's data.
        public static void Build() => BuildPlayer(false);
        public static void BuildNeighborhood() => BuildPlayer(true);

        private static void BuildPlayer(bool neighborhood)
        {
            if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("Run in batch mode with Windows x64 active.");

            if (!neighborhood) foreach (string name in new[] { "Bench", "Bin", "Lamp", "Shelter", "Signal", "Sedan", "SUV" })
            {
                var record = AssetDatabase.LoadAssetAtPath<AssetRecord>($"{AssetCatalog.Records}/{name}.asset");
                if (!record || record.usage != AssetUse.Production)
                    throw new InvalidOperationException($"Missing production record: {name}");
                var report = AssetValidation.Check(record);
                if (report.Errors.Count != 0)
                    throw new InvalidOperationException(name + ": " + string.Join(", ", report.Errors));
            }
            var plants = Resources.Load<Material>("RuinsPlantInstances");
            if (!plants || !plants.enableInstancing || plants.shader != Resources.Load<Shader>("RuinsVegetation"))
                throw new InvalidOperationException("Missing vegetation instancing material.");

            string episode = neighborhood ? "EP02" : "EP01";
            string folder = $"Builds/{episode}-Windows";
            if (Directory.Exists(folder))
                throw new IOException("Archive the previous build first: " + folder);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName;
            bool analytics = AnalyticsSettings.initializeOnStartup;
            try
            {
                // This standalone experience never requests analytics consent or initializes the service.
                AnalyticsSettings.initializeOnStartup = false;
                PlayerSettings.companyName = "Project Ruins";
                PlayerSettings.productName = neighborhood ? "Silent Neighborhood" : "The Last Intersection";
                var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { neighborhood ? NeighborhoodScene.ScenePath : IntersectionScene.ScenePath },
                    locationPathName = folder + "/ProjectRuins.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.CompressWithLz4
                });
                if (build.summary.result != BuildResult.Succeeded ||
                    (build.summary.options & BuildOptions.Development) != 0)
                    throw new InvalidOperationException(episode + " release failed: " + build.summary.result);
                Debug.Log($"[{episode}] Windows x64 {build.summary.options}, {build.summary.totalSize} bytes");
            }
            finally
            {
                AnalyticsSettings.initializeOnStartup = analytics;
                PlayerSettings.productName = product;
                PlayerSettings.companyName = company;
            }
        }
    }
}
