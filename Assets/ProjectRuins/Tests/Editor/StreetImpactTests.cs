using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectRuins.Tests
{
    public class StreetImpactTests
    {
        [Test]
        public void ImpactTravelsOutwardAndStopsBehindOtherBuildings()
        {
            var shop = new Site("shop", SiteKind.Shop, 0, 0, 16, 17, 0, 2);
            var block = new Site("block", SiteKind.Apartment, -15, 0, 11, 23, 0, 1);
            var plan = new StreetImpactPlan(shop, new[] { shop });
            var near = plan.At(-9, 0);
            var far = plan.At(-22, 0);
            Assert.That(near.X, Is.LessThan(-.95f));
            Assert.That(far.Strength, Is.InRange(.01f, near.Strength - .1f));
            Assert.Less(near.Arrival, far.Arrival);
            Assert.Zero(plan.At(9, 0).Strength);
            Assert.Zero(plan.At(-42, 0).Strength);
            var blocked = new StreetImpactPlan(shop, new[] { shop, block });
            Assert.Zero(blocked.At(-22, 0).Strength);
            Assert.AreEqual(near.Strength, blocked.At(-9, 0).Strength);
            Assert.AreEqual((0f, 0f, 0f), near.Sample(near.Arrival));
            var peak = near.Sample(near.Arrival + .13);
            Assert.Positive(peak.sway);
            Assert.Positive(peak.dust);
            Assert.Less(peak.damage, near.Strength);
            Assert.AreEqual((near.Strength, 0f, 0f), near.Sample(near.Last + 25));
            Assert.AreEqual(peak, near.Sample(near.Arrival + .13));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => near.Sample(double.NaN));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => plan.At(float.PositiveInfinity, 0));
        }

        [Test]
        public void DebrisLandsOnClearGroundInAllFourOrientations()
        {
            foreach (int seed in new[] { 1707, 1713, 1716, 2026 })
            {
                var sites = IntersectionPlan.Generate(seed);
                foreach (var building in sites.Where(s => s.Floors > 0))
                {
                    var plan = new StreetImpactPlan(building, sites);
                    var reverse = new StreetImpactPlan(building, sites.AsEnumerable().Reverse().ToArray());
                    CollectionAssert.AreEqual(plan.Spills, reverse.Spills);
                    foreach (var spill in plan.Spills)
                    {
                        Assert.That(spill.Start, Is.InRange(0d, spill.Contact));
                        Assert.Less(spill.Contact, CollapseSequence.Duration);
                        var footprint = new Site("chunk", SiteKind.Bin, spill.EndX, spill.EndZ, 1.26f, 1.26f, 0, 0);
                        Assert.False(sites.Any(s => !s.Surface && s.Overlaps(footprint)));
                        var ground = sites.Single(s => s.Surface && s.Contains(footprint));
                        Assert.AreEqual(ground.Kind == SiteKind.Pavement ? IntersectionPlan.CurbHeight : 0, spill.EndY);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator StreetReactsAtContactAndRestoresOnSeekAndClimateChange()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(1716);
            world.SetClimate(DecayEnvironment.Baseline);
            world.Clock.Seek(0);
            var shop = world.Building("E-corner");
            var plan = new StreetImpactPlan(shop.Placement, IntersectionPlan.Generate(1716));
            var sites = world.GetComponentsInChildren<WorldSite>().ToDictionary(s => s.Id);
            var lamp = sites["E-lamp-c"].transform;
            var initial = lamp.localRotation;
            var tree = sites["E-tree-d"];
            var hit = plan.At(tree.Placement.X, tree.Placement.Z);
            Assert.Positive(hit.Strength);
            var group = shop.transform.parent.Find(shop.Id + " - street debris");
            Assert.That(group.childCount, Is.EqualTo(plan.Spills.Count).And.Positive);
            var chunk = group.GetChild(0);
            var spill = plan.Spills[0];
            Assert.False(chunk.gameObject.activeSelf);
            Vector4 State(Renderer renderer)
            {
                var values = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(values);
                return values.GetVector("_StreetImpact");
            }
            double start = shop.Structure.CollapseYear;
            double year = start + hit.Arrival + .13;
            world.Clock.Seek(year);
            var pulse = State(tree.GetComponent<MeshRenderer>());
            Assert.Less(pulse.x, -.05f);
            Assert.Positive(pulse.w);
            foreach (var lod in tree.GetComponentsInChildren<MeshRenderer>(true)) Assert.AreEqual(pulse, State(lod));
            world.Clock.Seek(start + spill.Contact);
            Assert.True(chunk.gameObject.activeSelf);
            var landing = new Vector3(spill.EndX, spill.EndY, spill.EndZ);
            Assert.That(Vector3.Distance(landing, chunk.localPosition), Is.LessThan(.001f));
            world.Clock.Seek(1000);
            Assert.AreEqual(landing, chunk.localPosition);
            Assert.AreEqual(Vector4.zero, State(tree.GetComponent<MeshRenderer>()));
            Assert.Greater(Quaternion.Angle(initial, lamp.localRotation), 3);
            var car = sites["E-inner-car"];
            Assert.Positive(State(car.GetComponent<MeshRenderer>()).z);
            world.Clock.Seek(year);
            Assert.AreEqual(pulse, State(tree.GetComponent<MeshRenderer>()));
            world.SetClimate(ClimateModel.Preset(ClimatePreset.Arid));
            Assert.False(chunk.gameObject.activeSelf);
            Assert.AreEqual(initial, lamp.localRotation);
            world.SetClimate(DecayEnvironment.Baseline);
            Assert.AreEqual(pulse, State(tree.GetComponent<MeshRenderer>()));
            world.Clock.Seek(0);
            Assert.False(chunk.gameObject.activeSelf);
            Assert.AreEqual(Vector4.zero, State(car.GetComponent<MeshRenderer>()));
            Assert.AreEqual(initial, lamp.localRotation);
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
