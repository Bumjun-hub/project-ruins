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
        public void TowerShotFitsTheFacadeAndRoofOnBothSidesOfTheStreet()
        {
            for (int seed = 1700; seed < 1750; seed++)
            {
                var site = IntersectionPlan.Generate(seed).Single(s => s.Id == CollapseSequence.Pilot);
                var shot = new TimelapseShot(site, new StructurePlan(seed, site), ShotYears.Fall, 10);
                var pose = shot.Sample(0, Pose.identity).pose;
                void InFrame(float x, float y, float z)
                {
                    var point = new Vector3(site.X + x, y + IntersectionPlan.CurbHeight, site.Z + z);
                    var local = Quaternion.Inverse(pose.rotation) * (point - pose.position);
                    float halfHeight = local.z * Mathf.Tan(57 * .5f * Mathf.Deg2Rad);
                    Assert.Less(Mathf.Abs(local.y), halfHeight, seed.ToString());
                    Assert.Less(Mathf.Abs(local.x), halfHeight * 16 / 9, seed.ToString());
                }
                foreach (int side in new[] { -1, 1 })
                {
                    InFrame(side * 7.3f, 0, -7.8f);
                    InFrame(side * 7.14f, site.FacadeHeight + 1.25f, -7.58f);
                }
                InFrame(4.52f, site.FacadeHeight + 2.61f, -.5f);
            }
        }

        [TestCase(1707)]
        [TestCase(1713)]
        [TestCase(1716)]
        [TestCase(-1)]
        public void FilmReversesEverySample(int seed)
        {
            var shop = IntersectionPlan.Generate(seed).Single(s => s.Id == CollapseSequence.Pilot);
            foreach (ClimatePreset preset in Enum.GetValues(typeof(ClimatePreset)))
            {
                var plan = new StructurePlan(seed, shop, ClimateModel.Preset(preset));
                TimelapseShot Make(ShotYears years) => new TimelapseShot(shop, plan, years, 10);
                var fall = Make(ShotYears.Fall);
                var back = Make(ShotYears.Restore);
                var both = Make(ShotYears.Return);
                Assert.AreEqual(plan.CollapseYear, fall.Sample(0, Pose.identity).year);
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
                .Where(f => f.gameObject != shop.gameObject).ToArray();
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
            Press("watch");
            yield return null;
            Assert.AreEqual(DisplayStyle.None, root.Q("hud").style.display.value);
            Assert.That(world.Clock.Year, Is.InRange(world.PilotShop.Structure.CollapseYear,
                world.PilotShop.Structure.CollapseYear + CollapseSequence.Duration));
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
