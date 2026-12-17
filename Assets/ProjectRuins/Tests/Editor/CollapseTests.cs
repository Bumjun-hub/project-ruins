using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Cinematics;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ProjectRuins.Tests
{
    public class CollapseTests
    {
        [Test]
        public void StaggeredImpactsAndBounds()
        {
            Assert.AreEqual(0, CollapseSequence.Progress(-1, 0, 0, 3));
            Assert.AreEqual(1, CollapseSequence.Progress(8, 2, 2, 3));
            Assert.Greater(CollapseSequence.Progress(2, 0, 0, 3), 0);
            Assert.AreEqual(0, CollapseSequence.Progress(2, 1, 0, 3));
            Assert.AreEqual(1, CollapseSequence.Progress(3, 0, 0, 3));
            Assert.Less(CollapseSequence.Progress(3, 0, 2, 3), 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => CollapseSequence.Progress(double.NaN, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CollapseSequence.Progress(2, 0, 1, 1));
        }

        [Test]
        public void ImpactTimingResistsEachFloorAndLeavesTimeToSettle()
        {
            var fall = new CollapseSequence.Fall(2, 5, 6, 1.22);
            Assert.AreEqual(0, fall.Displacement(fall.Release));
            Assert.AreEqual(1, fall.Displacement(fall.Impact));
            Assert.Less(fall.Impact + .36, CollapseSequence.Duration);
            double last = 0;
            for (int i = 1; i <= 300; i++)
            {
                double progress = fall.Displacement(CollapseSequence.Duration * i / 300);
                Assert.That(progress, Is.InRange(last, 1d));
                last = progress;
            }
            double contact = fall.Release + (fall.Impact - fall.Release) * Math.Sqrt(.5);
            Assert.AreEqual(.5, fall.Displacement(contact), 1e-6);
            Assert.Less(fall.Displacement(contact + .001) - .5, .5 - fall.Displacement(contact - .001));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CollapseSequence.Fall(1, 0, 2, double.NaN));
        }

        [Test]
        public void ImpactShaderIsAvailableToThePlayer()
        {
            var shader = Resources.Load<Shader>("RuinsImpact");
            Assert.IsTrue(shader && shader.isSupported && !UnityEditor.ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void EveryRowLandsBottomFirstWithinTheShot()
        {
            foreach (var site in IntersectionPlan.Generate(1716).Where(s => s.Floors > 0))
            for (int bay = 0; bay < StructurePlan.Bays(site); bay++)
            for (int row = 0; row < CollapseSequence.Rows(site); row++)
            {
                int count = site.Floors - StructurePlan.RemainingFloors(site, bay);
                int distance = (site.Variant & 1) == 0 ? bay : StructurePlan.Bays(site) - 1 - bay;
                double delay = CollapseSequence.Delay(site, bay, row);
                int last = -1;
                for (int level = 0; level < count; level++)
                {
                    int frame = Enumerable.Range(0, 301).First(i =>
                        CollapseSequence.Progress(i / 300d * CollapseSequence.Duration - delay, distance, level, count) == 1);
                    Assert.Greater(frame, last);
                    Assert.Less(frame, 300);
                    last = frame;
                }
            }
        }

        [TestCase(1707)]
        [TestCase(1713)]
        [TestCase(1716)]
        [TestCase(-1)]
        public void FilmReversesEverySample(int seed)
        {
            foreach (var building in IntersectionPlan.Generate(seed).Where(s => s.Floors > 0))
            foreach (ClimatePreset preset in Enum.GetValues(typeof(ClimatePreset)))
            {
                var plan = new StructurePlan(seed, building, ClimateModel.Preset(preset));
                TimelapseShot Make(ShotYears years) => new TimelapseShot(building, plan, years, 10);
                var fall = Make(ShotYears.Fall);
                var back = Make(ShotYears.Restore);
                var both = Make(ShotYears.Return);
                var begin = fall.Sample(0, Pose.identity);
                Assert.AreEqual(plan.CollapseYear, begin.year);
                var front = Quaternion.Inverse(Quaternion.Euler(0, building.Turn * 90, 0)) *
                    (begin.pose.position - new Vector3(building.X, 0, building.Z));
                Assert.Greater(Mathf.Abs(front.z), building.Depth * .5f);
                Assert.AreEqual(building.Id, fall.BuildingId);
                Assert.AreEqual(begin.pose, fall.Sample(299, Pose.identity).pose);
                Assert.AreEqual(plan.CollapseYear + CollapseSequence.Duration, both.Sample(149, Pose.identity).year);
                for (int i = 0; i < 300; i++)
                {
                    Assert.AreEqual(fall.Sample(i, Pose.identity), back.Sample(299-i, Pose.identity));
                    Assert.AreEqual(both.Sample(i, Pose.identity), both.Sample(299-i, Pose.identity));
                }
            }
        }

        [UnityTest]
        public IEnumerator SeekingAndClimateRestoreOriginalPieces()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            var shop = world.PilotShop;
            double start = shop.Structure.CollapseYear;
            var pieces = shop.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.transform.parent.name == "Collapse").ToArray();
            var site = shop.Placement;
            int count = Enumerable.Range(0, StructurePlan.Bays(site))
                .Sum(b => site.Floors - StructurePlan.RemainingFloors(site, b));
            int rows = CollapseSequence.Rows(site);
            Assert.AreEqual(count * (2 * rows + 2), pieces.Length);
            bool Hidden() => pieces.All(p => !p.gameObject.activeInHierarchy);
            var clock = world.Clock;
            clock.Seek(start - .01);
            Assert.IsTrue(Hidden());
            clock.Seek(start);
            Assert.IsTrue(pieces.All(p => p.gameObject.activeInHierarchy));
            var original = pieces.Select(p => p.transform.localPosition).ToArray();
            clock.Seek(start + 2);
            var poses = pieces.Select(p => (p.transform.localPosition, p.transform.localRotation, p.sharedMesh)).ToArray();
            Assert.IsTrue(pieces.Where((p, i) => p.transform.localPosition.y < original[i].y).Any());
            Assert.IsTrue(pieces.Any(p => Quaternion.Angle(p.transform.localRotation, Quaternion.identity) > 1));
            clock.Seek(start + CollapseSequence.Duration);
            Assert.IsTrue(Hidden());
            clock.Seek(1000);
            Assert.IsTrue(Hidden());
            clock.Seek(start + 2);
            world.SetClimate(ClimateModel.Preset(ClimatePreset.StormCoast));
            world.SetClimate(DecayEnvironment.Baseline);
            Assert.AreEqual(poses, pieces.Select(p => (p.transform.localPosition, p.transform.localRotation, p.sharedMesh)).ToArray());
            Assert.AreEqual(shop.GetComponent<MeshFilter>().sharedMesh, shop.GetComponent<MeshCollider>().sharedMesh);
            clock.Seek(0);
            Assert.IsTrue(Hidden());
        }

        [UnityTest]
        public IEnumerator EachBuildingCarriesItsFacadeAndLandsInsideItsOwnBays()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            var buildings = world.GetComponentsInChildren<WorldSite>().Where(v => v.Structure != null).ToArray();
            Assert.AreEqual(8, buildings.Length);
            foreach (var view in buildings)
            {
                var site = view.Placement;
                Assert.AreSame(view, world.Building(site.Id));
                var group = view.transform.Find("Collapse");
                var piles = view.transform.Find("Landings");
                var pieces = group.GetComponentsInChildren<MeshFilter>(true);
                var impact = view.transform.Find("Slab impacts").GetComponent<MeshRenderer>();
                var props = new MaterialPropertyBlock();
                var root = view.GetComponent<MeshFilter>();
                double start = view.Structure.CollapseYear;
                void Seek(double offset) => world.Clock.Seek(start + offset);
                Seek(-.01);
                Assert.IsFalse(group.gameObject.activeSelf || piles.gameObject.activeSelf || impact.enabled);
                var slot = root.sharedMesh.uv2[0];
                var before = root.sharedMesh;
                // A missing or duplicated pane at the transition changes this count.
                int Glass(MeshFilter filter)
                {
                    var mats = filter.GetComponent<MeshRenderer>().sharedMaterials;
                    int total = 0;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i].name is "Pane" or "SkyPane" or "EntryGlass" or "Glass")
                            total += (int)filter.sharedMesh.GetIndexCount(i);
                    return total;
                }
                int glass = Glass(root);
                Seek(0);
                Assert.AreEqual(glass, Glass(root) + pieces.Sum(Glass), site.Id);
                Assert.IsTrue(pieces.All(p => p.gameObject.activeInHierarchy));
                Assert.AreEqual(0, piles.GetComponentsInChildren<MeshFilter>().Length);
                int bays = StructurePlan.Bays(site);
                int rows = CollapseSequence.Rows(site);
                float width = (site.Width - 1.4f) / bays;
                float length = (site.Depth - 1.4f) / rows;
                int levels = 0;
                for (int bay = 0; bay < bays; bay++)
                {
                    int first = StructurePlan.RemainingFloors(site, bay);
                    levels += site.Floors - first;
                    for (int floor = first; floor < site.Floors; floor++)
                    for (int row = 0; row < rows; row++)
                    {
                        string name = $"Bay {bay} - Row {row} - Floor {floor + 1}";
                        var part = group.Find(name);
                        var landing = piles.Find(name);
                        Assert.That(part.localPosition.y, Is.EqualTo(.6f + (floor + 1) * 3.2f).Within(.001f));
                        Assert.That(part.localPosition.x, Is.EqualTo((bay + .5f - bays * .5f) * width).Within(.001f));
                        Assert.That(part.localPosition.z, Is.EqualTo((row + .5f - rows * .5f) * length).Within(.001f));
                        Assert.That(landing.localPosition.x, Is.EqualTo(part.localPosition.x).Within(.001f));
                        Assert.That(landing.localPosition.z, Is.EqualTo(part.localPosition.z).Within(.001f));
                        var bounds = landing.GetComponent<MeshFilter>().sharedMesh.bounds;
                        Assert.That(landing.localPosition.y + bounds.min.y,
                            Is.EqualTo(first * 3.2f + .84f + (floor - first) * CollapseSequence.LayerHeight(site, bay, row)).Within(.001f));
                        Assert.LessOrEqual(Mathf.Abs(bounds.center.x) + bounds.extents.x, width / 2);
                        Assert.LessOrEqual(Mathf.Abs(bounds.center.z) + bounds.extents.z, length / 2);
                    }
                }
                Assert.IsTrue(pieces.All(p => p.sharedMesh.uv2.All(uv => uv == slot)));
                Assert.AreEqual(levels * (2 * rows + 2), pieces.Length);
                Assert.AreEqual(levels * rows, piles.childCount);
                var events = new System.Collections.Generic.List<Vector4>();
                impact.GetComponent<MeshFilter>().sharedMesh.GetUVs(1, events);
                Assert.IsTrue(events.Count > 0 && events.All(e => e.x > 0 && e.x < CollapseSequence.Duration
                    && e.y > 0 && e.z > 0));
                var outerBay = (site.Variant & 1) == 0 ? 0 : bays - 1;
                var fall = new CollapseSequence.Fall(0, 0, site.Floors - 1, CollapseSequence.Delay(site, outerBay, 0));
                var firstLanding = piles.Find($"Bay {outerBay} - Row 0 - Floor 2");
                var rest = firstLanding.localPosition;
                Seek(fall.Impact - .01);
                Assert.IsFalse(firstLanding.gameObject.activeInHierarchy);
                Seek(fall.Impact + .12);
                Assert.IsTrue(firstLanding.gameObject.activeInHierarchy);
                Assert.Greater(firstLanding.localPosition.y, rest.y);
                Seek(fall.Impact + .4);
                Assert.AreEqual(rest, firstLanding.localPosition);
                Seek(2);
                impact.GetPropertyBlock(props);
                Assert.AreEqual(2, props.GetFloat("_Elapsed"));
                Assert.IsTrue(impact.enabled);
                var transforms = pieces.Select(p => p.transform).Concat(piles.Cast<Transform>()).ToArray();
                var pose = transforms.Select(p => (p.localPosition, p.localRotation, p.localScale, p.gameObject.activeSelf)).ToArray();
                Assert.IsTrue(transforms.All(p => p.localScale == Vector3.one));
                Assert.IsTrue(pieces.Any(p => Quaternion.Angle(p.transform.localRotation, Quaternion.identity) > 1));
                int outer = (site.Variant & 1) == 0 ? 0 : bays - 1;
                var heights = Enumerable.Range(0, rows).Select(row =>
                    group.Find($"Bay {outer} - Row {row} - Floor {site.Floors}").localPosition.y);
                Assert.Greater(heights.Max() - heights.Min(), .15f);
                Seek(4);
                Assert.IsTrue(piles.Cast<Transform>().Any(p => p.gameObject.activeInHierarchy));
                Assert.IsTrue(pieces.Any(p => p.gameObject.activeInHierarchy));
                Seek(CollapseSequence.Duration);
                Assert.IsFalse(group.gameObject.activeSelf || impact.enabled);
                Assert.IsTrue(piles.Cast<Transform>().All(p => p.gameObject.activeInHierarchy && p.localScale == Vector3.one));
                world.Clock.Seek(view.Structure.RuinYear);
                Assert.IsFalse(piles.gameObject.activeSelf);
                Seek(2);
                impact.GetPropertyBlock(props);
                Assert.AreEqual(2, props.GetFloat("_Elapsed"));
                Assert.AreEqual(pose, transforms.Select(p => (p.localPosition, p.localRotation, p.localScale, p.gameObject.activeSelf)).ToArray());
                Seek(-.01);
                Assert.AreSame(before, root.sharedMesh);
            }
        }

        [UnityTest]
        public IEnumerator HudSelectsTheShotForTheCurrentClimate()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = UnityEngine.Object.FindAnyObjectByType<IntersectionWorld>();
            var root = world.GetComponentInChildren<UIDocument>().rootVisualElement;
            void Press(string id)
            {
                var button = root.Q<Button>(id);
                using var evt = NavigationSubmitEvent.GetPooled();
                evt.target = button;
                button.SendEvent(evt);
            }
            world.SetClimate(ClimateModel.Preset(ClimatePreset.Tropical));
            Press("cinema");
            Press("paths3");
            Assert.AreEqual("붕괴 후 복원", root.Q<Button>("ranges1").text);
            Press("ranges2");
            Press("paths0");
            Assert.AreEqual("0 → 1000년", root.Q<Button>("ranges0").text);
            Press("paths3");
            Assert.IsTrue(root.Q<Button>("ranges0").ClassListContains("active"));
            Press("directions2");
            Press("types1");
            var target = world.Building("W-residence");
            Assert.IsTrue(root.Q<Button>("types1").ClassListContains("active"));
            Press("watch");
            yield return null;
            Assert.AreEqual(DisplayStyle.None, root.Q("hud").style.display.value);
            Assert.That(world.Clock.Year, Is.InRange(target.Structure.CollapseYear,
                target.Structure.CollapseYear + CollapseSequence.Duration));
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
