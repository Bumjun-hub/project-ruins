using System;
using System.Collections;
using System.Collections.Generic;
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
    public class CityDetailTests
    {
        [TestCase(1707)]
        [TestCase(1713)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void FixturesStayClearOfCrossingsLotsAndPlantRoots(int seed)
        {
            var sites = IntersectionPlan.Generate(seed);
            var fixtures = sites.Where(s => s.Kind == SiteKind.Pavement).SelectMany(CornerPlan.Fixtures).ToArray();
            Assert.AreEqual(20, fixtures.Length);
            Assert.AreEqual(4, fixtures.Count(f => f.Kind == FixtureKind.CycleStand));
            Assert.Throws<ArgumentException>(() => CornerPlan.Fixtures(sites[0]).ToArray());
            foreach (var block in sites.Where(s => s.Kind == SiteKind.Pavement))
            {
                foreach (var f in CornerPlan.Fixtures(block))
                {
                    Assert.LessOrEqual(Math.Abs(f.X - block.X) + f.HalfX, block.HalfX);
                    Assert.LessOrEqual(Math.Abs(f.Z - block.Z) + f.HalfZ, block.HalfZ);
                    Assert.Greater(Math.Max(Math.Abs(f.X) - f.HalfX, Math.Abs(f.Z) - f.HalfZ), 11.9f);
                    Assert.IsFalse(sites.Any(s => !s.Surface && Math.Abs(f.X-s.X) < f.HalfX+s.HalfX &&
                        Math.Abs(f.Z-s.Z) < f.HalfZ+s.HalfZ), f.Kind.ToString());
                    Assert.AreEqual(1, fixtures.Count(b => Math.Abs(f.X-b.X) < f.HalfX+b.HalfX &&
                        Math.Abs(f.Z-b.Z) < f.HalfZ+b.HalfZ));
                }
            }
            var growth = VegetationPlan.Build(seed, sites);
            foreach (var p in growth.Where(p => p.Kind is PlantKind.Weed or PlantKind.Sapling))
                Assert.IsFalse(fixtures.Any(f => f.Contains(p.X, p.Z, 0)), p.Id);
        }

        [UnityTest]
        public IEnumerator BelongingsWeatherAndReappearWithoutChangingTheSiteList()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(1713);
            yield return null;
            world.Clock.Pause();
            world.Clock.Seek(0);
            var sites = world.GetComponentsInChildren<WorldSite>();
            Assert.AreEqual(89, sites.Length);
            var seats = sites.Where(v => v.Placement.Kind is SiteKind.Shelter or SiteKind.Bench).ToArray();
            Assert.AreEqual(8, seats.Length);
            foreach (var seat in seats)
            {
                var item = seat.transform.Find("Left behind");
                Assert.IsTrue(item.gameObject.activeInHierarchy);
                var filter = item.GetComponent<MeshFilter>();
                var original = filter.sharedMesh;
                Assert.AreEqual(.49f, original.bounds.min.y, .001f);
                Assert.That(original.bounds.min.x, Is.GreaterThan(-.8f));
                Assert.That(original.bounds.max.x, Is.LessThan(.8f));
                var levels = seat.GetComponent<LODGroup>().GetLODs();
                var renderer = item.GetComponent<MeshRenderer>();
                CollectionAssert.Contains(levels[0].renderers, renderer);
                CollectionAssert.DoesNotContain(levels[1].renderers, renderer);
                int years = 3 + seat.Placement.Variant % 12;
                world.Clock.Seek(years - .1);
                Assert.IsTrue(item.gameObject.activeSelf);
                world.SetClimate(ClimateModel.Preset(ClimatePreset.Tropical));
                Assert.IsFalse(item.gameObject.activeSelf);
                world.SetClimate(DecayEnvironment.Baseline);
                Assert.IsTrue(item.gameObject.activeSelf);
                world.Clock.Seek(1000);
                Assert.IsFalse(item.gameObject.activeSelf);
                world.Clock.Seek(0);
                Assert.AreSame(original, filter.sharedMesh);
                Assert.IsTrue(item.gameObject.activeInHierarchy);
            }
            var blocks = sites.Where(v => v.Placement.Kind == SiteKind.Pavement).ToArray();
            var before = blocks.ToDictionary(b => b.Id, b => b.GetComponent<MeshFilter>().sharedMesh.vertices);
            foreach (var block in blocks)
            {
                var mesh = block.GetComponent<MeshFilter>().sharedMesh;
                Assert.Less(mesh.vertexCount, 65535);
                Assert.AreEqual(36, mesh.bounds.size.x, .001f);
                Assert.AreEqual(36, mesh.bounds.size.z, .001f);
                world.Clock.Seek(1000);
                Assert.Less(block.GetComponent<MeshFilter>().sharedMesh.vertexCount, mesh.vertexCount);
                world.Clock.Seek(0);
                Assert.AreSame(mesh, block.GetComponent<MeshFilter>().sharedMesh);
                var horizon = block.transform.parent.Find(block.Id + " - backdrop");
                var skyline = horizon.GetComponent<MeshFilter>().sharedMesh;
                Assert.Less(skyline.vertexCount, 65535);
                Assert.Greater(skyline.bounds.max.y, 19);
                Assert.LessOrEqual(skyline.bounds.max.x, 124.001f);
                Assert.LessOrEqual(skyline.bounds.max.z, 124.001f);
            }
            world.Generate(1713);
            yield return null;
            foreach (var b in world.GetComponentsInChildren<WorldSite>().Where(v => v.Placement.Kind == SiteKind.Pavement))
                CollectionAssert.AreEqual(before[b.Id], b.GetComponent<MeshFilter>().sharedMesh.vertices);
        }

        [UnityTest]
        public IEnumerator NorthDrainsAndCrossingKeepTheSameCoordinatesAcrossTheJoin()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var root = world.transform;
            root.SetPositionAndRotation(new Vector3(20,0,-137), Quaternion.Euler(0,90,0));
            var cap = root.Find("EP.01/N-road - backdrop");
            List<Vector3Int> Points(params Transform[] parts)
            {
                var points = new List<Vector3Int>();
                foreach (var part in parts)
                {
                    var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                    var materials = part.GetComponent<MeshRenderer>().sharedMaterials;
                    var vertices = mesh.vertices;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (materials[i].name is not ("Grate" or "Stripe")) continue;
                        foreach (int k in mesh.GetIndices(i))
                        {
                            var p = root.InverseTransformPoint(part.TransformPoint(vertices[k]));
                            if (materials[i].name == "Grate" || Math.Abs(p.z-72) < 1.4f && Math.Abs(p.x) < 7.5f)
                                points.Add(Vector3Int.RoundToInt(p * 100));
                        }
                    }
                }
                return points;
            }
            var reference = Points(cap);
            foreach (int z in new[]{50,60,70,80})
                foreach (int side in new[]{-1,1})
                    Assert.IsTrue(reference.Any(p => Math.Abs(p.z - z*100) <= 43 && p.x*side > 770));
            Assert.IsTrue(reference.Any(p => Math.Abs(p.x) < 150 && Math.Abs(p.z-7200) < 140));
            for (int i=0; i<2; i++)
            {
                world.ObserveNorth(new Vector3(0,2,36));
                var link = world.NorthRoad.Root;
                Assert.IsFalse(cap.gameObject.activeSelf);
                CollectionAssert.AreEquivalent(reference, Points(link.Find("approach"), link.Find("distant road")));
                world.ObserveNorth(Vector3.zero);
                Assert.IsTrue(cap.gameObject.activeSelf);
                Assert.IsNull(world.NorthRoad);
            }
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
