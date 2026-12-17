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
        public static void Build()
        {
            if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("Run in batch mode with Windows x64 active.");

            foreach (string name in new[] { "Bench", "Bin", "Lamp", "Shelter", "Signal", "Sedan", "SUV" })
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

            const string folder = "Builds/EP01-Windows";
            if (Directory.Exists(folder))
                throw new IOException("Archive the previous EP.01 build first: " + folder);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName;
            bool analytics = AnalyticsSettings.initializeOnStartup;
            try
            {
                // This standalone experience never requests analytics consent or initializes the service.
                AnalyticsSettings.initializeOnStartup = false;
                PlayerSettings.companyName = "Project Ruins";
                PlayerSettings.productName = "The Last Intersection";
                var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { IntersectionScene.ScenePath },
                    locationPathName = folder + "/ProjectRuins.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.CompressWithLz4
                });
                if (build.summary.result != BuildResult.Succeeded ||
                    (build.summary.options & BuildOptions.Development) != 0)
                    throw new InvalidOperationException("EP.01 release failed: " + build.summary.result);
                Debug.Log($"[EP01] Windows x64 {build.summary.options}, {build.summary.totalSize} bytes");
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
