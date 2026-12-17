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
    public sealed class ClimateTests
    {
        [Test]
        public void PresetsAreDistinctAndBaselineRetainsOriginalRates()
        {
            var presets = System.Enum.GetValues(typeof(ClimatePreset)).Cast<ClimatePreset>().ToArray();
            Assert.That(presets.Select(ClimateModel.Preset).Distinct().Count(), Is.EqualTo(presets.Length));
            var c = ClimateModel.Preset(ClimatePreset.Temperate);
            Assert.That(c, Is.EqualTo(DecayEnvironment.Baseline));
            Assert.That(ClimateModel.GlassRate(c), Is.EqualTo(1));
            Assert.That(ClimateModel.StructureRate(c), Is.EqualTo(1));
            Assert.That(ClimateModel.WearRate(c), Is.EqualTo(1));
            Assert.That(ClimateModel.RustRate(c), Is.EqualTo(1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ClimateModel.Preset((ClimatePreset)999));
            var corner = IntersectionPlan.Generate(1713).Single(s => s.Id == "E-corner");
            Assert.That(new StructurePlan(1713, corner, c).CollapseYear, Is.EqualTo(58));
        }

        [TestCase(1707)]
        [TestCase(1713)]
        public void ExtremeClimatesKeepMilestonesInOrder(int seed)
        {
            foreach (var site in IntersectionPlan.Generate(seed).Where(s => s.Floors > 0))
            for (int mask = 0; mask < 16; mask++)
            {
                int Bit(int n) => (mask >> n) & 1;
                var c = new DecayEnvironment(Bit(0), Bit(1), Bit(2), Bit(3));
                var p = new StructurePlan(seed, site, c);
                var rescaled = new StructurePlan(seed, site, ClimateModel.Preset(ClimatePreset.Arid))
                    .ForClimate(ClimateModel.Preset(ClimatePreset.Tropical)).ForClimate(c);
                Assert.AreEqual((p.GlassYear, p.FacadeYear, p.CollapseYear, p.RuinYear),
                    (rescaled.GlassYear, rescaled.FacadeYear, rescaled.CollapseYear, rescaled.RuinYear));
                var years = new[] { 0, p.GlassYear, p.FacadeYear, p.CollapseYear, p.RuinYear };
                Assert.That(years.Last(), Is.LessThanOrEqualTo(SimulationClock.MaxYear));
                for (int i = 1; i < years.Length; i++)
                {
                    Assert.That(years[i], Is.GreaterThan(years[i - 1]));
                    Assert.That(p.Evaluate(years[i]), Is.EqualTo((DamageStage)i));
                    Assert.That(p.Evaluate(years[i] - .001), Is.EqualTo((DamageStage)(i - 1)));
                }
            }
        }

        [UnityTest]
        public IEnumerator PresetsRefreshAllSystemsAndRestoreTheSameWorld()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            int seed = world.Seed;
            var sites = world.GetComponentsInChildren<WorldSite>();
            var buildings = sites.Where(s => s.Structure != null).ToArray();
            var road = sites.First(s => s.Placement.Kind == SiteKind.Road);
            string roadId = road.Id;
            var asphalt = road.GetComponent<MeshRenderer>().sharedMaterial;
            var map = (Texture2D)asphalt.GetTexture("_DecayMap");
            var tree = sites.First(s => s.Placement.Kind == SiteKind.Tree);
            var dry = ClimateModel.Preset(ClimatePreset.Arid);
            var wet = ClimateModel.Preset(ClimatePreset.Tropical);
            var normal = DecayEnvironment.Baseline;
            Mesh MeshOf(WorldSite s) => s.GetComponent<MeshFilter>().sharedMesh;
            int Collapsed() => buildings.Count(b => b.Stage >= DamageStage.PartialCollapse);
            int Slot(WorldSite s) => (int)MeshOf(s).uv2[0].x;

            world.SetClimate(wet);
            Assert.That(map.GetPixels().All(p => p == Color.clear), Is.True);
            Assert.That(Collapsed(), Is.Zero);
            world.SetClimate(normal);
            world.Clock.Seek(50);
            var baseline = map.GetPixels();
            var shapes = buildings.Select(MeshOf).ToArray();
            var counts = (world.WeedCount, world.VineSections, world.SaplingCount);
            var scale = tree.transform.localScale;
            world.SetClimate(dry);
            int dryBuildings = Collapsed();
            int dryWeeds = world.WeedCount;
            var dryPixels = map.GetPixels();
            Assert.That(dryPixels, Is.Not.EqualTo(baseline));
            world.SetClimate(wet);
            Assert.That(world.Clock.Year, Is.EqualTo(50));
            Assert.That(world.Seed, Is.EqualTo(seed));
            Assert.That(world.Clock.IsPlaying, Is.False);
            Assert.That(world.WeedCount, Is.GreaterThan(dryWeeds));
            Assert.That(Collapsed(), Is.GreaterThan(dryBuildings));
            Assert.That(map.GetPixels(), Is.Not.EqualTo(dryPixels));
            Assert.That(asphalt.GetFloat("_Moisture"), Is.EqualTo((float)ClimateModel.Moisture(wet)));
            Assert.That(map.GetPixel(Slot(road), 0).g, Is.EqualTo((float)new DecayModel(seed,
                road.Id + "/grate", DecayMaterial.Steel).Evaluate(50, wet).Corrosion));
            foreach (var b in buildings)
            {
                Assert.That(b.Stage, Is.EqualTo(new StructurePlan(seed, b.Placement, wet).Evaluate(50)));
                Assert.That(b.GetComponent<MeshCollider>().sharedMesh, Is.SameAs(MeshOf(b)));
                Assert.That(map.GetPixel(Slot(b), 0).b, Is.EqualTo((float)new DecayModel(seed,
                    b.Id + "/glass", DecayMaterial.Glass).Evaluate(50, wet).Wear));
            }

            world.SetClimate(normal);
            Assert.That(asphalt.GetTexture("_DecayMap"), Is.SameAs(map));
            Assert.That(map.GetPixels(), Is.EqualTo(baseline));
            Assert.That(buildings.Select(MeshOf).ToArray(), Is.EqualTo(shapes));
            Assert.That((world.WeedCount, world.VineSections, world.SaplingCount), Is.EqualTo(counts));
            Assert.That(tree.transform.localScale, Is.EqualTo(scale));

            world.Clock.Seek(1000);
            world.SetClimate(dry);
            world.Clock.Seek(50);
            Assert.That(map.GetPixels(), Is.EqualTo(dryPixels));
            world.Generate(seed);
            yield return null;
            Assert.That(world.Climate, Is.EqualTo(dry));
            Assert.That(world.WeedCount, Is.EqualTo(dryWeeds));
            var fresh = world.GetComponentsInChildren<WorldSite>();
            var material = fresh.Single(s => s.Id == roadId).GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(((Texture2D)material.GetTexture("_DecayMap")).GetPixels(), Is.EqualTo(dryPixels));
            Assert.That(fresh.Count(b => b.Stage >= DamageStage.PartialCollapse), Is.EqualTo(dryBuildings));
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
