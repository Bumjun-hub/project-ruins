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
    public sealed class StructureTests
    {
        private static double[] Years(StructurePlan p) =>
            new[] { 0, p.GlassYear, p.FacadeYear, p.CollapseYear, p.RuinYear };

        [TestCase(1707)]
        [TestCase(1713)]
        [TestCase(int.MinValue)]
        public void AbsoluteYearsHaveStableOrderedThresholds(int seed)
        {
            var sites = IntersectionPlan.Generate(seed).Where(s => s.Floors > 0).ToArray();
            var times = sites.ToDictionary(s => s.Id, s => Years(new StructurePlan(seed, s)));
            Assert.That(times.Count, Is.EqualTo(8));
            Assert.That(times.Values.Select(t => t[3]).Distinct().Count(), Is.GreaterThan(1));
            foreach (var site in sites.Reverse())
            {
                var p = new StructurePlan(seed, site);
                Assert.That(Years(p), Is.EqualTo(times[site.Id]));
                Assert.That(p.Evaluate(1001), Is.EqualTo(DamageStage.Ruins));
                Assert.That(p.Evaluate(-1), Is.EqualTo(DamageStage.Intact));
                for (int i = 4; i > 0; i--)
                {
                    double year = times[site.Id][i];
                    Assert.That(p.Evaluate(year + .001), Is.EqualTo((DamageStage)i));
                    Assert.That(p.Evaluate(year), Is.EqualTo((DamageStage)i));
                    Assert.That(p.Evaluate(year - .001), Is.EqualTo((DamageStage)(i - 1)));
                }
            }
        }

        [Test]
        public void RejectsInvalidStructureInputs()
        {
            var sites = IntersectionPlan.Generate(1707);
            var site = sites.First(s => s.Floors > 0);
            Assert.Throws<System.ArgumentException>(() => new StructurePlan(1707, sites[0]));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StructurePlan(1707, site, 0));
            var plan = new StructurePlan(1707, site);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => plan.Evaluate(double.NaN));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => plan.Evaluate(double.PositiveInfinity));
        }

        [UnityTest]
        public IEnumerator AllBuildingsSwapAndRestoreCollisionAndVineSupport()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var buildings = world.GetComponentsInChildren<WorldSite>().Where(v => v.Structure != null).ToArray();
            Assert.That(buildings.Length, Is.EqualTo(8));
            Physics.SyncTransforms();
            foreach (var view in buildings)
            {
                var filter = view.GetComponent<MeshFilter>();
                var collider = view.GetComponent<MeshCollider>();
                var renderer = view.GetComponent<MeshRenderer>();
                var years = Years(view.Structure);
                var meshes = new Mesh[5];
                var site = view.Placement;
                float x = ((site.Variant & 1) == 0 ? -1 : 1) * (site.Width / 2 - 2);
                var ray = new Ray(view.transform.TransformPoint(x, 30, 0), Vector3.down);
                float Roof()
                {
                    Assert.That(collider.Raycast(ray, out var hit, 35), Is.True, site.Id);
                    return hit.point.y;
                }

                void Check(int index, double year)
                {
                    world.Clock.Seek(year);
                    Assert.That(view.Stage, Is.EqualTo((DamageStage)index));
                    Assert.That(collider.sharedMesh, Is.SameAs(filter.sharedMesh));
                    Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(filter.sharedMesh.subMeshCount));
                    if (!meshes[index]) meshes[index] = filter.sharedMesh;
                    Assert.That(filter.sharedMesh, Is.SameAs(meshes[index]));
                }

                Check(0, 0);
                float roof = Roof();
                for (int i = 1; i <= 4; i++)
                {
                    Check(i - 1, years[i] - .01);
                    Check(i, years[i]);
                    Check(i, years[i] + .01);
                    if (i >= 3) Assert.That(Roof(), Is.LessThan(roof - 1));
                }
                Assert.That(meshes.Distinct().Count(), Is.EqualTo(5));
                for (int i = 4; i > 0; i--) Check(i - 1, years[i] - .01);
                Assert.That(Roof(), Is.EqualTo(roof).Within(.001f));
            }

            world.Clock.Seek(100);
            int vines = world.VineSections;
            var candidates = VegetationPlan.Generate(world.Seed).Where(p => p.Kind == PlantKind.Vine &&
                p.Growth(100, world.PlantClimate) > .002f).ToArray();
            Assert.That(vines, Is.Positive);
            Assert.That(vines, Is.LessThan(candidates.Length));
            Assert.That(vines, Is.EqualTo(candidates.Count(p => !p.LostOnCollapse)));
            world.Clock.Seek(1000);
            Assert.That(world.VineSections, Is.Zero);
            world.Clock.Seek(100);
            Assert.That(world.VineSections, Is.EqualTo(vines));
            world.Generate(world.Seed);
            yield return null;
            Assert.That(world.GetComponentsInChildren<MeshCollider>().Length, Is.EqualTo(8));
            Assert.That(world.VineSections, Is.EqualTo(vines));
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
