#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using ProjectRuins.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectRuins.WorldGeneration
{
    // Exercise the packaged scene through the same controls a user sees.
    internal static class ReleaseCheck
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (!Application.isBatchMode || Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ruinsCheck") < 0)
                return;
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            if (!world) { Application.Quit(1); return; }
            world.StartCoroutine(Run(world));
        }

        private static void Require(bool ok, string action)
        {
            if (!ok) throw new InvalidOperationException("EP.01 check failed: " + action);
        }

        private static IEnumerator Run(IntersectionWorld world)
        {
            bool passed = false;
            try
            {
                yield return null;
                yield return null;
                var clock = world.Clock;
                var eye = Camera.main;
                var root = world.GetComponentInChildren<UIDocument>().rootVisualElement;
                void Press(string name)
                {
                    var button = root.Q<Button>(name);
                    Require(button != null && button.enabledInHierarchy, name);
                    using var evt = NavigationSubmitEvent.GetPooled();
                    evt.target = button;
                    button.SendEvent(evt);
                }

                Require(!Debug.isDebugBuild && eye && world.BuildingCount == 8 && clock.Year == 0, "startup");
                var start = eye.transform.position;
                var initial = Frame(eye);
                Press("jump1000");
                Require(clock.Year == 1000 && world.CollapsedCount == 8 && world.ActivePlants > 0, "late state");
                var late = Frame(eye);
                Require(initial != late && world.PlantBatches > 0, "render");
                Debug.Log($"[EP01] seed={world.Seed} plants={world.ActivePlants} frames={initial}/{late}");
                Press("compare");
                Require(clock.Year == 0, "compare");
                Press("compare");
                Require(clock.Year == 1000, "restore");
                Press("climate");
                Press("Arid");
                Require(world.Climate.Equals(ClimateModel.Preset(ClimatePreset.Arid)), "climate");
                Press("Temperate");
                Press("climate");
                Press("camera");
                Press("view5");
                Require(eye.transform.position != start, "drone");
                Press("camera");
                Press("view0");
                Require(eye.transform.position == start, "camera restore");
                Press("jump50");
                Press("rate100");
                Press("play");
                yield return null;
                Press("play");
                double year = clock.Year;
                Require(year > 50 && !clock.IsPlaying && clock.YearsPerSecond == 100, "play");
                Press("reverse");
                Press("play");
                yield return null;
                if (clock.IsPlaying) Press("play");
                Require(clock.Year < year && clock.YearsPerSecond == -100, "reverse");
                root.Q<Slider>("timeline").value = 25;
                Require(clock.Year == 25, "seek");
                Press("cinema");
                Press("paths3");
                Press("duration0");
                Press("watch");
                yield return null;
                Require(clock.Year >= world.PilotShop.Structure.CollapseYear &&
                    root.Q("hud").style.display.value == DisplayStyle.None, "collapse preview");
                double end = Time.realtimeSinceStartupAsDouble + 20;
                while (root.Q("hud").style.display.value == DisplayStyle.None &&
                    Time.realtimeSinceStartupAsDouble < end) yield return null;
                Require(clock.Year == 25 && eye.transform.position == start &&
                    root.Q("hud").style.display.value != DisplayStyle.None, "preview restore");
                Debug.Log("[EP01] PASS render compare climate camera play reverse seek collapse restore");
                passed = true;
            }
            finally { Application.Quit(passed ? 0 : 1); }
        }

        private static Hash128 Frame(Camera eye)
        {
            var target = RenderTexture.GetTemporary(960, 540, 24);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            var previous = eye.targetTexture;
            var active = RenderTexture.active;
            try
            {
                eye.targetTexture = target;
                eye.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                return Hash128.Compute(pixels.GetRawTextureData<byte>());
            }
            finally
            {
                eye.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }
    }
}
#endif
