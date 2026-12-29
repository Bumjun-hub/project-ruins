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
            var garden = UnityEngine.Object.FindAnyObjectByType<NeighborhoodWorld>();
            if (garden) { garden.StartCoroutine(RunGarden(garden)); return; }
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            if (!world) { Application.Quit(1); return; }
            world.StartCoroutine(Run(world));
        }

        private static void Require(bool ok, string action)
        {
            if (!ok) throw new InvalidOperationException("Player check failed: " + action);
        }

        private static IEnumerator RunGarden(NeighborhoodWorld world)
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

                Require(!Debug.isDebugBuild && eye && world.View.Lots.Count == 8 && clock.Year == 0, "startup");
                Press("street");
                yield return null;
                var initial = Frame(eye, out var opening);
                Press("jumps7");
                yield return null;
                var late = Frame(eye, out _);
                Require(clock.Year == 1000 && world.View.Saplings > 0 && initial != late, "late garden");
                Debug.Log($"[EP02] seed={world.Seed} trees={world.View.Saplings} frames={initial}/{late}");
                Press("climates2");
                Require(world.Climate.Equals(ClimateModel.Preset(ClimatePreset.Tropical)), "climate");
                Press("climates0");
                Press("jumps3");
                Press("roof");
                var position = eye.transform.position;
                var rect = eye.rect;
                var fov = eye.fieldOfView;
                Press("vertical");
                yield return null;
                Require(eye.fieldOfView == 76 && root.Q("hud").style.display.value == DisplayStyle.None, "portrait");
                bool stereo = false;
                foreach (var source in Resources.FindObjectsOfTypeAll<AudioSource>())
                    if (source.clip && source.clip.name == "EP.02 Street" && source.gameObject.activeInHierarchy)
                        stereo = source.clip.channels == 2 && source.clip.samples == 15 * StreetSound.SampleRate;
                Require(stereo, "ambience");
                double end = Time.realtimeSinceStartupAsDouble + 23;
                bool lateGarden = false;
                while (root.Q("hud").style.display.value == DisplayStyle.None && Time.realtimeSinceStartupAsDouble < end)
                {
                    lateGarden |= clock.Year > 500;
                    yield return null;
                }
                Require(lateGarden && clock.Year == 65 && !clock.IsPlaying && eye.transform.position == position &&
                    eye.rect == rect && eye.fieldOfView == fov, "restore");
                Press("street");
                Press("jumps0");
                yield return null;
                Frame(eye, out var restored);
                CheckRestoredImage(opening, restored, "street");
                Debug.Log("[EP02] PASS render garden climate roof stereo portrait restore");
                passed = true;
            }
            finally { Application.Quit(passed ? 0 : 1); }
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
                var fov = eye.fieldOfView;
                var rect = eye.rect;
                var collider = world.PilotShop.GetComponent<MeshCollider>();
                var intact = collider.sharedMesh;
                Require(intact.isReadable && !world.PilotShop.transform.Find("LOD1")
                    .GetComponent<MeshFilter>().sharedMesh.isReadable, "mesh retention");
                var initial = Frame(eye, out var opening);
                Press("jump1000");
                // Instanced draws live until the end of the frame. Sample each state on its own frame.
                yield return null;
                Require(clock.Year == 1000 && world.CollapsedCount == 8 && world.ActivePlants > 0, "late state");
                var late = Frame(eye, out var ruins);
                Require(initial != late && world.PlantBatches > 0, "render");
                Require(collider.sharedMesh != intact && collider.sharedMesh.isReadable, "rubble collider");
                Debug.Log($"[EP01] seed={world.Seed} plants={world.ActivePlants} frames={initial}/{late}");
                Press("compare");
                yield return null;
                Require(clock.Year == 0 && collider.sharedMesh == intact, "compare collider");
                Frame(eye, out var restored);
                CheckRestoredImage(opening, restored, "compare");
                Press("compare");
                yield return null;
                Require(clock.Year == 1000, "restore");
                Press("climate");
                Press("Arid");
                Require(world.Climate.Equals(ClimateModel.Preset(ClimatePreset.Arid)), "climate");
                Press("Temperate");
                Press("climate");
                Press("camera");
                Press("view6");
                Require(world.NorthRoad != null, "north link");
                Press("camera");
                Press("view5");
                Require(world.NorthRoad == null && eye.transform.position != start, "drone");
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
                Press("portrait");
                Press("watch");
                yield return null;
                Require(clock.Year >= world.PilotShop.Structure.CollapseYear &&
                    root.Q("hud").style.display.value == DisplayStyle.None && eye.fieldOfView == 76, "collapse preview");
                bool soundtrack = false;
                foreach (var source in Resources.FindObjectsOfTypeAll<AudioSource>())
                    if (source.clip && source.clip.name == "EP.01 Street" && source.gameObject.activeInHierarchy)
                        soundtrack = source.clip.channels == StreetSound.Channels &&
                            source.clip.samples == 10 * StreetSound.SampleRate;
                Require(soundtrack, "stereo mix");
                double end = Time.realtimeSinceStartupAsDouble + 20;
                bool sawDamage = false;
                while (root.Q("hud").style.display.value == DisplayStyle.None &&
                    Time.realtimeSinceStartupAsDouble < end)
                {
                    sawDamage |= world.PilotShop.Stage == DamageStage.PartialCollapse;
                    yield return null;
                }
                Require(clock.Year == 25 && eye.transform.position == start &&
                    eye.fieldOfView == fov && eye.rect == rect && sawDamage &&
                    root.Q("hud").style.display.value != DisplayStyle.None, "preview restore");
                Press("jump1000");
                yield return null;
                Frame(eye, out var replay);
                CheckRestoredImage(ruins, replay, "post-preview");
                Debug.Log("[EP01] PASS render compare climate north camera play reverse seek collapse stereo portrait restore");
                passed = true;
            }
            finally { Application.Quit(passed ? 0 : 1); }
        }

        // Screen-space sampling varies between frames even at rest. The package test separately
        // compares the exact RGBA hashes of matching frame numbers across two launches.
        private static void CheckRestoredImage(Color32[] original, Color32[] current, string label)
        {
            long error = 0;
            int outliers = 0;
            for (int i = 0; i < original.Length; i++)
            {
                int r = Math.Abs(original[i].r - current[i].r);
                int g = Math.Abs(original[i].g - current[i].g);
                int b = Math.Abs(original[i].b - current[i].b);
                error += r + g + b;
                if (Math.Max(r, Math.Max(g, b)) > 16) outliers++;
            }
            double mean = error / (3d * original.Length);
            Debug.Log($"[Ruins] {label} RGB mean={mean:F5} outliers={outliers}/{original.Length}");
            Require(mean < .15 && outliers < original.Length * .001, label + " image");
        }

        private static Hash128 Frame(Camera eye, out Color32[] image)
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
                image = pixels.GetPixels32();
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
