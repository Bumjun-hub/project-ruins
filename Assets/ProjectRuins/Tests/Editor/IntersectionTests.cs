using System;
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
using Object = UnityEngine.Object;

namespace ProjectRuins.Tests
{
    public sealed class IntersectionTests
    {
        [TestCase(0)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        [TestCase(IntersectionPlan.DefaultSeed)]
        public void RepeatedGenerationRestoresEverySite(int seed)
        {
            var first = IntersectionPlan.Generate(seed);
            IntersectionPlan.Validate(first);
            var other = IntersectionPlan.Generate(~seed);
            Assert.That(IntersectionPlan.Generate(seed), Is.EqualTo(first));
            Assert.That(other.Select(x => x.Id), Is.EqualTo(first.Select(x => x.Id)));
            Assert.That(other.Select(x => (x.X, x.Z)), Is.Not.EqualTo(first.Select(x => (x.X, x.Z))));
        }

        [Test]
        public void InitialBlockHasRequiredContents()
        {
            var sites = IntersectionPlan.Generate(IntersectionPlan.DefaultSeed);
            int Count(SiteKind kind) => sites.Count(s => s.Kind == kind);
            Assert.That(Count(SiteKind.Junction), Is.EqualTo(1));
            Assert.That(Count(SiteKind.Road), Is.EqualTo(4));
            Assert.That(Count(SiteKind.Pavement), Is.EqualTo(4));
            Assert.That(Count(SiteKind.Shop), Is.EqualTo(4));
            Assert.That(Count(SiteKind.Apartment), Is.EqualTo(4));
            Assert.That(Count(SiteKind.Car), Is.EqualTo(8));
            Assert.That(Count(SiteKind.Signal), Is.EqualTo(4));
            Assert.That(Count(SiteKind.Lamp), Is.EqualTo(16));
            Assert.That(Count(SiteKind.Shelter), Is.EqualTo(2));
            Assert.That(Count(SiteKind.Bench), Is.EqualTo(6));
            Assert.That(Count(SiteKind.Bin), Is.EqualTo(4));
            Assert.That(Count(SiteKind.Tree), Is.EqualTo(32));
            Assert.That(sites.Where(x => x.Surface).Sum(x => x.Width * x.Depth), Is.EqualTo(88 * 88));
        }

        [Test]
        public void FootprintsStayInBoundsAndCarsClearCrosswalks()
        {
            for (int seed = -128; seed < 128; seed++)
            {
                var sites = IntersectionPlan.Generate(seed);
                IntersectionPlan.Validate(sites);
                foreach (Site car in sites.Where(s => s.Kind == SiteKind.Car))
                {
                    float radius = Mathf.Max(Mathf.Abs(car.X), Mathf.Abs(car.Z));
                    Assert.That(radius - car.Width / 2, Is.GreaterThan(12.4f));
                }
            }
        }

        [Test]
        public void InvalidLayoutsAreRejected()
        {
            var sites = IntersectionPlan.Generate(42);
            sites.Add(sites[0]);
            Assert.Throws<InvalidOperationException>(() => IntersectionPlan.Validate(sites));
            sites[sites.Count - 1] = new Site("outside", SiteKind.Tree, 44, 44, 2, 2, 0, 0);
            Assert.Throws<InvalidOperationException>(() => IntersectionPlan.Validate(sites));
            sites[sites.Count - 1] = new Site("off-road", SiteKind.Car, 13, 13, 1, 1, 0, 0);
            Assert.Throws<InvalidOperationException>(() => IntersectionPlan.Validate(sites));
            sites[sites.Count - 1] = new Site("duplicate-space", SiteKind.Tree, 9, 9, 1, 1, 0, 0);
            Assert.Throws<InvalidOperationException>(() => IntersectionPlan.Validate(sites));
        }

        [UnityTest]
        public IEnumerator SavedWorldRegeneratesWithoutLeftovers()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            // The user can save a different seed in the Inspector.
            Assert.That(world.GetComponentsInChildren<WorldSite>().Select(x => x.Placement),
                Is.EqualTo(IntersectionPlan.Generate(world.Seed)));
            foreach (int seed in new[] { IntersectionPlan.DefaultSeed, -1, IntersectionPlan.DefaultSeed })
            {
                world.Generate(seed);
                yield return null;
                var actual = world.GetComponentsInChildren<WorldSite>(true);
                var expected = IntersectionPlan.Generate(seed);
                Assert.That(actual.Select(s => s.Placement), Is.EqualTo(expected));
                foreach (var view in actual)
                {
                    var site = view.Placement;
                    Assert.That(view.transform.position.x, Is.EqualTo(site.X).Within(.001f), site.Id);
                    Assert.That(view.transform.position.z, Is.EqualTo(site.Z).Within(.001f), site.Id);
                    var renderer = view.GetComponent<MeshRenderer>();
                    Assert.That(renderer.sharedMaterials.All(mat => mat && mat.shader), Is.True, site.Id);
                    Bounds box = renderer.bounds;
                    Assert.That(Mathf.Abs(box.center.x - site.X) + box.extents.x,
                        Is.LessThanOrEqualTo(site.HalfX + .001f), site.Id);
                    Assert.That(Mathf.Abs(box.center.z - site.Z) + box.extents.z,
                        Is.LessThanOrEqualTo(site.HalfZ + .001f), site.Id);
                    if (!site.Surface)
                        Assert.That(box.min.y, Is.EqualTo(site.Kind == SiteKind.Car ? 0 : IntersectionPlan.CurbHeight)
                            .Within(.001f), site.Id);
                }
            }
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
