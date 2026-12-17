using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ProjectRuins.Tests
{
    public sealed class VegetationTests
    {
        private static readonly DecayEnvironment Normal = DecayEnvironment.Baseline;
        private static readonly DecayEnvironment Wet = new DecayEnvironment(.5,.95,.95,.5);
        private static readonly DecayEnvironment Dry = new DecayEnvironment(.5,.08,.08,.5);

        [TestCase(1707)]
        [TestCase(1713)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void CandidateKeysAndAnchorsSurviveReordering(int seed)
        {
            var sites = IntersectionPlan.Generate(seed);
            var plants = VegetationPlan.Build(seed, sites);
            var byId = plants.ToDictionary(p => p.Id);
            sites.Reverse();
            var reversed = VegetationPlan.Build(seed, sites);
            Assert.That(reversed.Count, Is.EqualTo(plants.Count));
            Assert.That(reversed.All(p => byId.TryGetValue(p.Id, out var expected) && p.Equals(expected)), Is.True);
            Assert.That(plants.Count(p => p.Kind == PlantKind.StreetTree), Is.EqualTo(32));
            Assert.That(plants.All(p => Math.Abs(p.X) < 44 && Math.Abs(p.Z) < 44 && p.Y >= 0), Is.True);
            Assert.That(plants.Where(p => p.Kind == PlantKind.Sapling || p.Kind == PlantKind.Weed)
                .All(p => !sites.Any(s => !s.Surface && Math.Abs(p.X - s.X) < s.HalfX &&
                    Math.Abs(p.Z - s.Z) < s.HalfZ)), Is.True);
        }

        [Test]
        public void SeedChangesDistributionAndTimeIsReversible()
        {
            var plants = VegetationPlan.Generate(1707);
            Assert.That(plants.SequenceEqual(VegetationPlan.Generate(1713)), Is.False);
            Assert.That(plants.All(p => p.Growth(0,Normal) == 0 && p.Growth(-1,Normal) == 0), Is.True);
            Assert.That(plants.Any(p => p.Kind == PlantKind.Weed && p.Growth(1,Normal) > 0), Is.True);
            Assert.That(plants.Any(p => p.Kind == PlantKind.Vine && p.Growth(10,Normal) > 0), Is.True);
            var initial = plants.Select(p => p.Growth(25.5,Normal)).ToArray();
            Assert.That(plants.All(p => p.Growth(1000,Normal) >= p.Growth(25.5,Normal)
                && p.Growth(1000,Normal) <= 1 && p.Growth(1000,Normal) == p.Growth(1234,Normal)), Is.True);
            Assert.That(plants.Select(p => p.Growth(25.5,Normal)), Is.EqualTo(initial));
            Assert.Throws<ArgumentOutOfRangeException>(() => plants[0].Growth(double.NaN,Normal));
            Assert.Throws<ArgumentOutOfRangeException>(() => plants[0].Growth(double.PositiveInfinity,Normal));
            Assert.Throws<ArgumentNullException>(() => VegetationPlan.Build(0,null));
        }

        [Test]
        public void ClimateChangesDensityAndGrowthWithoutBreakingVineChains()
        {
            var plants = VegetationPlan.Generate(1713);
            foreach (var kind in new[] {PlantKind.Weed, PlantKind.Vine, PlantKind.Sapling})
            {
                int Active(DecayEnvironment c) => plants.Count(p => p.Kind == kind && p.Growth(100,c) > .002f);
                Assert.That(Active(Wet), Is.GreaterThan(Active(Normal)), kind.ToString());
                Assert.That(Active(Dry), Is.LessThan(Active(Normal)), kind.ToString());
            }
            var tree = plants.First(p => p.Kind == PlantKind.StreetTree);
            Assert.That(tree.Growth(25,new DecayEnvironment(1,.5,.5,.5)), Is.LessThan(tree.Growth(25,Normal)));
            Assert.That(tree.Growth(25,new DecayEnvironment(.5,.5,.5,1)), Is.LessThan(tree.Growth(25,Normal)));
            foreach (var climate in new[] {Dry,Normal,Wet})
            {
                var vines = plants.Where(p => p.Kind == PlantKind.Vine).ToArray();
                for (int i = 1; i < vines.Length; i++)
                    if (vines[i].Y > 1 && vines[i].Growth(50,climate) > 0)
                        Assert.That(vines[i-1].Growth(50,climate), Is.EqualTo(1f).Within(.0001f));
            }
        }

        [UnityTest]
        public IEnumerator CameraSelectsBothLodsAndBatchesInstances()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var camera = Camera.main;
            var shader = Resources.Load<Shader>("RuinsVegetation");
            Assert.That(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader), Is.True);
            var material = Resources.Load<Material>("RuinsPlantInstances");
            Assert.IsNotNull(material);
            Assert.AreSame(shader, material.shader);
            Assert.IsTrue(material.enableInstancing);
            Assert.That(SystemInfo.supportsInstancing, Is.True);
            var tree = world.GetComponentsInChildren<WorldSite>().First(s => s.Placement.Kind == SiteKind.Tree);
            var origin = tree.transform.localScale;
            world.Clock.Seek(100);
            yield return null;
            camera.Render();
            int active = world.WeedCount + world.VineSections + world.SaplingCount;
            Assert.That(world.NearPlants, Is.Positive);
            Assert.That(world.FarPlants, Is.Positive);
            Assert.That(world.NearPlants + world.FarPlants, Is.EqualTo(active));
            Assert.That(world.PlantBatches, Is.InRange(1, (active + 255) / 256 + 5));
            Assert.That(tree.transform.localScale.y, Is.GreaterThan(origin.y));
            var grown = tree.transform.localScale;
            camera.transform.position += Vector3.back * 120;
            camera.Render();
            Assert.That(world.NearPlants, Is.Zero);
            Assert.That(world.FarPlants, Is.EqualTo(active));
            world.SetClimate(Dry);
            Assert.That(world.WeedCount + world.VineSections + world.SaplingCount, Is.LessThan(active));
            world.SetClimate(Normal);
            world.Clock.Seek(1000);
            world.Clock.Seek(100);
            Assert.That(tree.transform.localScale, Is.EqualTo(grown));
            Assert.That(world.WeedCount + world.VineSections + world.SaplingCount, Is.EqualTo(active));
            world.Generate(world.Seed);
            yield return null;
            Assert.That(world.WeedCount + world.VineSections + world.SaplingCount, Is.EqualTo(active));
            world.Clock.Seek(0);
            camera.Render();
            Assert.That(world.PlantBatches, Is.Zero);
            Assert.That(world.WeedCount + world.VineSections + world.SaplingCount, Is.Zero);
            Assert.That(world.GetComponentsInChildren<WorldSite>().Where(x => x.Placement.Kind == SiteKind.Tree)
                .All(x => x.transform.localScale == origin), Is.True);
        }

        [UnityTest]
        public IEnumerator ReusedBatchesFollowTheWorldAndReversibleGrowth()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(1707);
            var candidates = VegetationPlan.Generate(world.Seed);
            var eye = Camera.main;
            var origin = eye.transform.position;
            var rotation = world.transform.rotation;

            void Check()
            {
                int near = 0, far = 0;
                foreach (var plant in candidates)
                {
                    if (plant.Kind == PlantKind.StreetTree || plant.Growth(world.Clock.Year, world.Climate) <= .002f)
                        continue;
                    if (plant.Kind == PlantKind.Vine)
                    {
                        var stage = world.Building(plant.SupportId).Stage;
                        if (stage == DamageStage.Ruins || stage == DamageStage.PartialCollapse && plant.LostOnCollapse)
                            continue;
                    }
                    var position = world.transform.TransformPoint(plant.X, plant.Y, plant.Z);
                    float limit = plant.Kind == PlantKind.Weed ? 22 : plant.Kind == PlantKind.Vine ? 32 : 46;
                    if (Vector3.Distance(origin, position) <= limit) near++;
                    else far++;
                }
                eye.Render();
                Assert.AreEqual(near, world.NearPlants);
                Assert.AreEqual(far, world.FarPlants);
                Assert.AreEqual(near + far, world.ActivePlants);
            }

            world.Clock.Seek(1000);
            Check();
            Check();
            world.transform.SetPositionAndRotation(new Vector3(160, 0, 0), Quaternion.Euler(0, 90, 0));
            Check();
            Assert.Zero(world.NearPlants);
            world.transform.SetPositionAndRotation(Vector3.zero, rotation);
            Check();
            world.SetClimate(Dry);
            Check();
            world.Clock.Seek(0);
            Check();
            Assert.Zero(world.PlantBatches);
            world.SetClimate(Normal);
            world.Clock.Seek(world.PilotShop.Structure.CollapseYear + 2);
            Check();
            world.Clock.Seek(1000);
            Check();
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
