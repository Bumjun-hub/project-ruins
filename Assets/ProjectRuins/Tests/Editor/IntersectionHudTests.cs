using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using ProjectRuins.Cinematics;
using ProjectRuins.Simulation;
using ProjectRuins.UI;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace ProjectRuins.Tests
{
    public sealed class IntersectionHudTests
    {
        private IntersectionWorld world;
        private VisualElement root;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            world = Object.FindAnyObjectByType<IntersectionWorld>();
            root = world.GetComponentInChildren<UIDocument>().rootVisualElement;
        }

        private void Press(string name)
        {
            var button = root.Q<Button>(name);
            Assert.That(button.enabledInHierarchy, Is.True, name);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        [UnityTest]
        public IEnumerator NeighborhoodOpensAndClosesFromTheExistingCameraMenu()
        {
            var original = Camera.main.transform.position;
            Press("camera");
            Press("view6");
            yield return null;
            Assert.NotNull(world.NorthRoad);
            Assert.AreEqual(33, Camera.main.transform.position.z);
            Assert.AreEqual(1, world.GetComponentsInChildren<UIDocument>().Length);
            Press("camera");
            Press("view0");
            yield return null;
            Assert.IsNull(world.NorthRoad);
            Assert.AreEqual(original, Camera.main.transform.position);
        }

        [UnityTest]
        public IEnumerator TransportComparisonAndViews()
        {
            var clock = world.Clock;
            var camera = Camera.main;
            var start = camera.transform.position;
            var rotation = camera.transform.rotation;
            Assert.That(root.Q<Button>("compare").enabledSelf, Is.False);
            root.Q<Slider>("timeline").value = 54.25f;
            Assert.That(clock.Year, Is.EqualTo(54));
            Press("rate25");
            Press("reverse");
            Press("play");
            Assert.That(clock.YearsPerSecond, Is.EqualTo(-25));
            yield return null;
            yield return null;
            Assert.That(clock.Year, Is.LessThan(54));
            double before = clock.Year;
            Press("compare");
            Assert.That(clock.IsPlaying, Is.False);
            Assert.That(clock.Year, Is.Zero);
            Assert.That(root.Q<Slider>("timeline").enabledInHierarchy, Is.False);
            Press("compare");
            Assert.That(clock.Year, Is.EqualTo(before));
            Assert.That(clock.IsPlaying, Is.True);
            Assert.That(clock.YearsPerSecond, Is.EqualTo(-25));
            Press("play");
            Press("jump0");
            Assert.That(root.Q<Button>("play").enabledSelf, Is.False);
            Press("reverse");
            Press("jump1000");
            Assert.That(root.Q<Button>("play").enabledSelf, Is.False);
            Press("jump25");
            Press("compare");
            Press("compare");
            Assert.That(clock.Year, Is.EqualTo(25));
            Assert.That(clock.IsPlaying, Is.False);
            for (int i = 1; i <= 4; i++)
            {
                Press("camera");
                Press("view" + (i % 4));
                if (i < 4) Assert.That(camera.transform.position, Is.Not.EqualTo(start));
            }
            Assert.That(camera.transform.position, Is.EqualTo(start));
            Assert.That(Quaternion.Angle(camera.transform.rotation, rotation), Is.LessThan(.1f));
            Press("hide");
            Assert.That(root.Q("hud").style.display.value, Is.EqualTo(DisplayStyle.None));
            clock.Seek(100);
            world.GetComponent<IntersectionHud>().ToggleHidden();
            Assert.That(root.Q<Label>("year").text, Is.EqualTo("100"));
        }

        [UnityTest]
        public IEnumerator IndicatorsFollowClimateTimeAndRegeneration()
        {
            Press("jump50");
            Press("climate");
            Press("Tropical");
            Assert.That(world.Climate, Is.EqualTo(ClimateModel.Preset(ClimatePreset.Tropical)));
            CheckIndicators();
            root.Q<Slider>("channel2").value = .08f;
            Assert.That(world.Climate.Rain, Is.EqualTo((double).08f));
            Assert.That(world.Climate.Humidity, Is.EqualTo(.96));
            CheckIndicators();
            world.SetClimate(DecayEnvironment.Baseline);
            Assert.That(root.Q<Slider>("channel2").value, Is.EqualTo(.5f));
            world.Generate(471);
            yield return null;
            Assert.That(root.Q<Label>("seed").text, Does.Contain("471"));
            CheckIndicators();
            Press("jump1000");
            CheckIndicators();
            Press("jump0");
            CheckIndicators();
        }

        [UnityTest]
        public IEnumerator CinematicShortcutsHideAndRestoreWithoutStoppingTime()
        {
            // The batch editor has no focused Game view and otherwise routes key events to the editor.
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            var background = InputSystem.settings.backgroundBehavior;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Press("play");
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.EnableDevice(keyboard);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
                InputSystem.Update();
                Assert.That(keyboard.hKey.isPressed, Is.True, "The virtual H event must reach the player.");
                yield return null;
                yield return null;
                Assert.That(root.Q("hud").style.display.value, Is.EqualTo(DisplayStyle.None));
                double hiddenYear = world.Clock.Year;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                InputSystem.Update();
                Assert.That(keyboard.escapeKey.isPressed, Is.True);
                yield return null;
                yield return null;
                Assert.That(root.Q("hud").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(world.Clock.Year, Is.GreaterThan(hiddenYear));
            }
            finally
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = routing;
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator TimelapseRestoresPlaybackAndCamera()
        {
            var camera = Camera.main;
            var clock = world.Clock;
            Press("jump50");
            Press("camera");
            Press("view5");
            var start = camera.transform.position;
            Assert.That(start.y, Is.EqualTo(30));
            Press("camera");
            Press("view4");
            Assert.That(camera.transform.position, Is.EqualTo(start));
            Press("compare");
            Assert.IsFalse(root.Q<Button>("cinema").enabledInHierarchy);
            Press("compare");
            Press("play");
            var director = new CinematicCamera(world, camera);
            director.Begin(new TimelapseShot(ShotPath.Orbit, ShotYears.Century, 10), false);
            Assert.IsFalse(clock.IsPlaying);
            director.Tick(12);
            Assert.That(clock.Year, Is.Zero);
            director.Tick(.1);
            Assert.That(clock.Year, Is.EqualTo(100));
            Assert.That(camera.transform.position, Is.Not.EqualTo(start));
            director.Tick(.1);
            Assert.IsFalse(director.Running);
            Assert.That(camera.transform.position, Is.EqualTo(start));
            Assert.That(clock.Year, Is.EqualTo(50));
            Assert.IsTrue(clock.IsPlaying);
            Press("play");
            Press("cinema");
            Assert.IsTrue(root.Q<Button>("shake").ClassListContains("active"));
            Press("paths2");
            Assert.IsFalse(root.Q<Button>("shake").enabledInHierarchy);
            Press("paths3");
            Press("shake");
            Press("sound");
            Press("grade");
            Press("portrait");
            Assert.IsFalse(root.Q<Button>("shake").ClassListContains("active"));
            Assert.IsFalse(root.Q<Button>("sound").ClassListContains("active"));
            Assert.IsFalse(root.Q<Button>("grade").ClassListContains("active"));
            Assert.AreEqual("세로 9:16", root.Q<Button>("portrait").text);
            Press("paths0");
            Press("ranges2");
            Press("paths1");
            Press("duration1");
            Press("watch");
            yield return null;
            Assert.That(root.Q("hud").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.AreEqual(76, camera.fieldOfView);
            Assert.That(clock.Year, Is.GreaterThan(50));
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            var background = InputSystem.settings.backgroundBehavior;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.EnableDevice(keyboard);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                InputSystem.Update();
                yield return null;
                Assert.That(clock.Year, Is.EqualTo(50));
                Assert.IsFalse(clock.IsPlaying);
                Assert.That(camera.transform.position, Is.EqualTo(start));
                Assert.That(root.Q("hud").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            }
            finally
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = routing;
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.RemoveDevice(keyboard);
            }
        }

        private void CheckIndicators()
        {
            var sites = world.GetComponentsInChildren<WorldSite>();
            var surfaces = sites.Where(v => DecayModel.PrimaryMaterial(v.Placement.Kind).HasValue).ToArray();
            var metals = surfaces.Where(v => v.Placement.Kind is SiteKind.Car or SiteKind.Signal or
                SiteKind.Lamp or SiteKind.Shelter or SiteKind.Bin).ToArray();
            var buildings = sites.Where(v => v.Placement.Floors > 0).ToDictionary(v => v.Id);
            var candidates = VegetationPlan.Generate(world.Seed).Where(p => p.Kind != PlantKind.StreetTree).ToArray();
            int active = candidates.Count(p => p.Growth(world.Clock.Year, world.Climate) > .002f &&
                (p.Kind != PlantKind.Vine || buildings[p.SupportId].Stage < DamageStage.PartialCollapse ||
                    (buildings[p.SupportId].Stage == DamageStage.PartialCollapse && !p.LostOnCollapse)));
            double wear = surfaces.Average(s => s.State.Wear);
            double rust = metals.Average(s => s.State.Corrosion);
            int collapsed = buildings.Values.Count(s => s.Stage is DamageStage.PartialCollapse or DamageStage.Ruins);

            Assert.That(world.ActivePlants, Is.EqualTo(active));
            Assert.That(world.PlantCandidates, Is.EqualTo(candidates.Length));
            Assert.That(world.AverageWear, Is.EqualTo(wear).Within(1e-12));
            Assert.That(world.AverageCorrosion, Is.EqualTo(rust).Within(1e-12));
            Assert.That(world.CollapsedCount, Is.EqualTo(collapsed));
            string Metric(int i) => root.Q<Label>("metric" + i).text;
            Assert.That(Metric(0), Is.EqualTo(System.Math.Round(active / (double)candidates.Length * 100) + "%"));
            Assert.That(Metric(1), Is.EqualTo(System.Math.Round(wear * 100) + "%"));
            Assert.That(Metric(2), Is.EqualTo(System.Math.Round(rust * 100) + "%"));
            Assert.That(Metric(3), Is.EqualTo($"{collapsed}/{buildings.Count}"));
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
