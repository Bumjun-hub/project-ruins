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
            Assert.AreEqual(count, pieces.Length);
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
                var root = view.GetComponent<MeshFilter>();
                double start = view.Structure.CollapseYear;
                void Seek(double offset) => world.Clock.Seek(start + offset);
                Seek(-.01);
                Assert.IsFalse(group.gameObject.activeSelf || piles.gameObject.activeSelf);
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
                int expected = 0, landings = 0;
                for (int bay = 0; bay < bays; bay++)
                {
                    int first = StructurePlan.RemainingFloors(site, bay);
                    if (first == site.Floors) continue;
                    expected += site.Floors - first;
                    landings++;
                    var landing = piles.Find($"Landing {bay}");
                    var bounds = landing.GetComponent<MeshFilter>().sharedMesh.bounds;
                    float width = (site.Width - 1.4f) / bays;
                    Assert.That(landing.localPosition.x, Is.EqualTo((bay + .5f - bays * .5f) * width).Within(.001f));
                    Assert.That(landing.localPosition.y + bounds.min.y, Is.EqualTo(first * 3.2f + .84f).Within(.001f));
                    Assert.LessOrEqual(Mathf.Abs(bounds.center.x) + bounds.extents.x, width / 2);
                    Assert.LessOrEqual(Mathf.Abs(bounds.center.z) + bounds.extents.z, (site.Depth - 1.4f) / 2);
                    for (int floor = first; floor < site.Floors; floor++)
                    {
                        var part = group.Find($"Bay {bay} - Floor {floor + 1}");
                        Assert.That(part.localPosition.y, Is.EqualTo(2.2f + floor * 3.2f).Within(.001f));
                        Assert.IsTrue(part.GetComponent<MeshFilter>().sharedMesh.uv2.All(uv => uv == slot));
                    }
                }
                Assert.AreEqual(expected, pieces.Length);
                Assert.AreEqual(landings, piles.childCount);
                Seek(2);
                var transforms = pieces.Select(p => p.transform).Concat(piles.Cast<Transform>()).ToArray();
                var pose = transforms.Select(p => (p.localPosition, p.localRotation, p.localScale, p.gameObject.activeSelf)).ToArray();
                Assert.IsTrue(pieces.Any(p => p.transform.localScale.x < 1));
                Seek(CollapseSequence.Duration);
                Assert.IsFalse(group.gameObject.activeSelf);
                Assert.IsTrue(piles.Cast<Transform>().All(p => p.gameObject.activeInHierarchy && p.localScale == Vector3.one));
                world.Clock.Seek(view.Structure.RuinYear);
                Assert.IsFalse(piles.gameObject.activeSelf);
                Seek(2);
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
