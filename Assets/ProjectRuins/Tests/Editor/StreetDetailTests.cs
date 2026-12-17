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
    public sealed class StreetDetailTests
    {
        [TestCase(1707)]
        [TestCase(1713)]
        public void IvyStemsFollowPiersBetweenWindowBays(int seed)
        {
            var sites = IntersectionPlan.Generate(seed).ToDictionary(s => s.Id);
            float maxOffset = 0;
            foreach (var vine in VegetationPlan.Generate(seed).Where(p => p.Kind == PlantKind.Vine))
            {
                var site = sites[vine.SupportId];
                bool onZ = vine.Yaw % 180 == 0;
                float width = (onZ ? site.HalfX : site.HalfZ) * 2 - 1.4f;
                float step = width / Mathf.Floor(width / 2.85f);
                float along = (onZ ? vine.X - site.X : vine.Z - site.Z) + width / 2;
                maxOffset = Mathf.Max(maxOffset, Mathf.Abs(along - step * Mathf.Round(along / step)));
            }
            Assert.That(maxOffset, Is.InRange(.15f, .36f));
        }

        [UnityTest]
        public IEnumerator StreetCanopiesRegenerateAndBuildingDetailsStayInsidePlots()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            WorldSite[] Trees() => world.GetComponentsInChildren<WorldSite>()
                .Where(s => s.Placement.Kind == SiteKind.Tree).ToArray();
            var trees = Trees();
            Mesh Geometry(WorldSite v) => v.GetComponent<MeshFilter>().sharedMesh;
            var reference = Geometry(trees[0]).vertices;
            Assert.That(trees.Select(t => Geometry(t).bounds.max.y).Distinct().Count(), Is.EqualTo(32));
            foreach (var tree in trees)
            {
                var leaves = tree.GetComponent<MeshRenderer>().sharedMaterials
                    .Where(m => m.HasProperty("_Finish") && m.GetFloat("_Finish") == (float)StreetFinish.Canopy);
                Assert.That(leaves.Any(), Is.True);
                Assert.That(leaves.All(m => m.GetFloat("_Cull") == 0), Is.True);
            }

            var buildings = world.GetComponentsInChildren<WorldSite>().Where(s => s.Structure != null).ToArray();
            foreach (int year in new[] { 0, 25, 35, 100, 1000, 0 })
            {
                world.Clock.Seek(year);
                foreach (var view in buildings)
                {
                    Mesh mesh = Geometry(view);
                    var b = mesh.bounds;
                    Assert.That(Mathf.Abs(b.center.x) + b.extents.x, Is.LessThanOrEqualTo(view.Placement.Width / 2 + .001f));
                    Assert.That(Mathf.Abs(b.center.z) + b.extents.z, Is.LessThanOrEqualTo(view.Placement.Depth / 2 + .001f));
                    Assert.That(b.min.y, Is.EqualTo(0).Within(.001f));
                    Assert.That(mesh.vertexCount, Is.LessThan(65535));
                    if (year == 1000)
                    {
                        // A grounded piece has a flat underside on the 30 cm foundation.
                        var v = mesh.vertices;
                        var indices = mesh.triangles;
                        int contactFaces = 0;
                        for (int i = 0; i < indices.Length; i += 3)
                        {
                            var a = v[indices[i]];
                            var u = v[indices[i + 1]] - a;
                            var w = v[indices[i + 2]] - a;
                            if (Mathf.Abs(a.y - .3f) < .0001f && u.y == 0 && w.y == 0 &&
                                Vector3.Cross(u, w).y < 0) contactFaces++;
                        }
                        Assert.That(contactFaces, Is.GreaterThan(300), view.Id);
                    }
                }
            }
            world.Generate(world.Seed);
            yield return null;
            Assert.That(Geometry(Trees()[0]).vertices.SequenceEqual(reference), Is.True);
        }

        [UnityTest]
        public IEnumerator TowerLobbyLosesPanesAndRestoresAcrossBothCollapseDirections()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            foreach (int side in new[] { 0, 1 })
            {
                int seed = Enumerable.Range(1707, 100).First(n =>
                    (IntersectionPlan.Generate(n).Single(s => s.Id == CollapseSequence.Pilot).Variant & 1) == side);
                world.Clock.Seek(0);
                world.Generate(seed);
                yield return null;
                var shop = world.PilotShop;
                var filter = shop.GetComponent<MeshFilter>();
                var renderer = shop.GetComponent<MeshRenderer>();
                var initial = filter.sharedMesh;
                Assert.AreEqual(9, shop.Placement.Floors);
                Assert.Greater(initial.bounds.max.y, 29f);
                Assert.IsFalse(renderer.sharedMaterials.Any(m => m.name == "Timber"));
                int PaneCount(double year)
                {
                    world.Clock.Seek(year);
                    var mesh = filter.sharedMesh;
                    Assert.Less(mesh.vertexCount, 65535);
                    var materials = renderer.sharedMaterials;
                    int index = System.Array.FindIndex(materials, mat => mat.name == "DisplayPane");
                    if (index < 0) return 0;
                    Assert.AreEqual(3000, materials[index].renderQueue);
                    Assert.AreEqual(0f, materials[index].GetFloat("_ZWrite"));
                    Assert.IsFalse(materials[index].GetShaderPassEnabled("ShadowCaster"));
                    return (int)mesh.GetIndexCount(index) / 6;
                }
                Assert.AreEqual(20, PaneCount(0));
                Assert.AreEqual(16, PaneCount(shop.Structure.GlassYear));
                Assert.AreEqual(12, PaneCount(shop.Structure.FacadeYear));
                Assert.AreEqual(8, PaneCount(shop.Structure.CollapseYear));
                Assert.AreEqual(0, PaneCount(shop.Structure.RuinYear));
                Assert.AreEqual(20, PaneCount(0));
                Assert.AreSame(initial, filter.sharedMesh);
                Assert.AreSame(initial, shop.GetComponent<MeshCollider>().sharedMesh);
            }
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
