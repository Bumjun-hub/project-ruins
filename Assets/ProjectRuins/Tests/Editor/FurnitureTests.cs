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

namespace ProjectRuins.Tests
{
    public sealed class FurnitureTests
    {
        [TestCase(SiteKind.Bench)]
        [TestCase(SiteKind.Bin)]
        [TestCase(SiteKind.Lamp)]
        [TestCase(SiteKind.Signal)]
        [TestCase(SiteKind.Shelter)]
        public void RegisteredModelsHaveIndependentLodsAndValidUVs(SiteKind kind)
        {
            var card = AssetDatabase.LoadAssetAtPath<AssetRecord>($"{AssetCatalog.Records}/{kind}.asset");
            Assert.IsNotNull(card);
            Assert.AreEqual(AssetUse.Production, card.usage);
            Assert.AreEqual(Resources.Load<GameObject>("EP01/" + kind), card.model);
            var report = AssetValidation.Check(card);
            Assert.IsEmpty(report.Errors, string.Join(", ", report.Errors));
            Assert.AreEqual(2, report.Renderers);
            Assert.AreEqual(1, report.LodGroups);
            var levels = card.model.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(2, levels.Length);
            int previous = int.MaxValue;
            foreach (var level in levels)
            {
                var mesh = level.renderers.Single().GetComponent<MeshFilter>().sharedMesh;
                Assert.Less(mesh.triangles.Length, previous);
                previous = mesh.triangles.Length;
                Assert.AreEqual(0, mesh.bounds.min.y, .001f);
                Assert.IsTrue(mesh.uv2.All(p => p == Vector2.zero));
                var uv = mesh.uv;
                var indices = mesh.triangles;
                Assert.AreEqual(mesh.vertexCount, uv.Length);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = uv[indices[i+1]] - uv[indices[i]];
                    var b = uv[indices[i+2]] - uv[indices[i]];
                    Assert.Greater(Mathf.Abs(a.x*b.y - a.y*b.x), .0000001f, mesh.name);
                }
            }
        }

        [TestCase("Sedan")]
        [TestCase("SUV")]
        public void ImportedCarHasBothLevelsAndCompletePbrMaps(string model)
        {
            var card = AssetDatabase.LoadAssetAtPath<AssetRecord>($"{AssetCatalog.Records}/{model}.asset");
            Assert.AreEqual(TripoTarget.Car, card.tripoTarget);
            Assert.AreEqual(Resources.Load<GameObject>("EP01/" + model), card.model);
            var report = AssetValidation.Check(card);
            Assert.IsEmpty(report.Errors, string.Join(", ", report.Errors));
            var levels = card.model.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(2, levels.Length);
            foreach (var level in levels)
            {
                var renderer = level.renderers.Single();
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);
                Assert.AreEqual(mesh.vertexCount, mesh.tangents.Length);
                Assert.IsTrue(renderer.sharedMaterial.IsKeywordEnabled("_SEDAN"));
                foreach (var map in new[] { "_BaseMap", "_NormalMap", "_MetalMap", "_RoughnessMap" })
                    Assert.IsNotNull(renderer.sharedMaterial.GetTexture(map), map);
            }
        }

        [UnityTest]
        public IEnumerator BothLevelsShareTheSiteDecayAndRestoreOnSeek()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var views = world.GetComponentsInChildren<WorldSite>().Where(v => v.Placement.Kind is SiteKind.Bench or SiteKind.Lamp or SiteKind.Bin or SiteKind.Signal or SiteKind.Shelter).ToArray();
            Assert.AreEqual(32, views.Length);
            Assert.IsTrue(views.All(v => v.Production));
            var slots = new System.Collections.Generic.HashSet<int>();
            var cars = world.GetComponentsInChildren<WorldSite>().Where(v => v.Placement.Kind == SiteKind.Car).ToArray();
            Assert.AreEqual(8, cars.Length);
            Assert.IsTrue(cars.All(v => v.Production));
            var paints = cars.GroupBy(v => v.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
            Assert.AreEqual(2, paints.Length);
            Assert.IsTrue(paints.All(group => group.Count() == 4));
            Assert.AreEqual(2, paints.Select(group => group.Key.GetTexture("_BaseMap")).Distinct().Count());
            foreach (var approach in cars.GroupBy(v => v.Id[0]))
                Assert.AreEqual(2, approach.Select(v => v.GetComponent<MeshRenderer>().sharedMaterial).Distinct().Count());
            foreach (var car in cars)
            {
                var direction = Quaternion.Euler(0, car.Placement.Turn * 90, 0) * Vector3.right;
                Assert.Greater(Vector3.Dot(direction, car.transform.localRotation * Vector3.forward), .999f);
                var renderers = car.GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(2, renderers.Length);
                Assert.IsTrue(renderers.All(r => r.sharedMaterial == renderers[0].sharedMaterial));
            }
            foreach (var view in views.Concat(cars))
            {
                var near = view.GetComponent<MeshRenderer>();
                int slot = (int)view.GetComponent<MeshFilter>().sharedMesh.uv2[0].x;
                Assert.IsTrue(slots.Add(slot) && slot > 0);
                foreach (var renderer in view.GetComponentsInChildren<MeshRenderer>())
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    Assert.IsTrue(mesh.uv2.All(p => p.x == slot));
                    Assert.IsTrue(renderer.sharedMaterials.All(m =>
                        m.GetTexture("_DecayMap") == near.sharedMaterial.GetTexture("_DecayMap")));
                    if (view.Placement.Kind == SiteKind.Signal)
                    {
                        var names = renderer.sharedMaterials.Select(m => m.name).ToArray();
                        Assert.AreEqual(view.Placement.Turn % 2 == 0, names.Contains("Red"));
                        Assert.AreEqual(view.Placement.Turn % 2 != 0, names.Contains("Green"));
                    }
                }
            }
            var map = (Texture2D)views.First().GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_DecayMap");
            Assert.IsTrue(paints.All(group => group.Key.GetTexture("_DecayMap") == map));
            world.Clock.Seek(50);
            var pixels = map.GetPixels();
            foreach (var stop in views.Where(v => v.Placement.Kind == SiteKind.Shelter))
                Assert.Greater(pixels[(int)stop.GetComponent<MeshFilter>().sharedMesh.uv2[0].x].b, 0);
            world.Clock.Seek(1000);
            world.Clock.Seek(50);
            Assert.AreEqual(pixels, map.GetPixels());
        }
    }
}
