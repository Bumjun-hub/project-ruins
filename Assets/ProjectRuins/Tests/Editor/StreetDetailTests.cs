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

        private static Mesh FarMesh(WorldSite site)
        {
            Assert.IsTrue(site.Production);
            var lods = site.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(2, lods.Length);
            Assert.AreSame(site.GetComponent<MeshRenderer>(), lods[0].renderers.Single());
            return lods[1].renderers.Single().GetComponent<MeshFilter>().sharedMesh;
        }

        private static Vector2[] Sections(Mesh mesh)
        {
            var sections = mesh.uv3;
            Assert.AreEqual(mesh.vertexCount, sections.Length);
            var indices = mesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var part = sections[indices[i]];
                if (part != sections[indices[i + 1]] || part != sections[indices[i + 2]])
                    Assert.Fail($"{mesh.name} triangle {i / 3} crosses a part boundary.");
            }
            return sections.Distinct().ToArray();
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
                var near = Geometry(tree);
                var far = FarMesh(tree);
                Assert.Less(far.vertexCount, near.vertexCount / 2);
                Assert.That(far.bounds.max.y, Is.EqualTo(near.bounds.max.y).Within(.36f));
                Assert.LessOrEqual(Mathf.Abs(far.bounds.center.x) + far.bounds.extents.x, 1.801f);
                Assert.LessOrEqual(Mathf.Abs(far.bounds.center.z) + far.bounds.extents.z, 1.801f);
                var leaves = tree.GetComponent<MeshRenderer>().sharedMaterials
                    .Where(m => m.HasProperty("_Finish") && m.GetFloat("_Finish") == (float)StreetFinish.Canopy);
                Assert.That(leaves.Any(), Is.True);
                Assert.That(leaves.All(m => m.GetFloat("_Cull") == 0), Is.True);
            }

            var buildings = world.GetComponentsInChildren<WorldSite>().Where(s => s.Structure != null).ToArray();
            Assert.AreEqual(8, buildings.Length);
            world.Clock.Seek(0);
            var original = buildings.Select(FarMesh).ToArray();
            foreach (int year in new[] { 0, 15, 25, 35, 100, 1000, 0 })
            {
                world.Clock.Seek(year);
                foreach (var view in buildings)
                {
                    Mesh mesh = Geometry(view);
                    var far = FarMesh(view);
                    if (view.Stage < DamageStage.PartialCollapse)
                    {
                        Assert.Less(far.vertexCount, mesh.vertexCount);
                        var slot = mesh.uv2[0];
                        Assert.IsTrue(far.uv2.All(uv => uv == slot));
                        var parts = Sections(mesh);
                        CollectionAssert.AreEquivalent(parts, Sections(far));
                        for (int bay = 0; bay < StructurePlan.Bays(view.Placement); bay++)
                        for (int floor = 1; floor < view.Placement.Floors; floor++)
                            CollectionAssert.Contains(parts, new Vector2(bay, floor));
                        for (int roof = 0; roof <= 4; roof++)
                            CollectionAssert.Contains(parts, new Vector2(-2, roof));
                        if (view.Placement.Kind == SiteKind.Apartment)
                            for (int face = 0; face < 4; face++)
                                CollectionAssert.Contains(parts, new Vector2(-3, face));
                    }
                    else Assert.AreSame(mesh, far);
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
            CollectionAssert.AreEqual(original, buildings.Select(FarMesh).ToArray());
            world.Generate(world.Seed);
            yield return null;
            Assert.That(Geometry(Trees()[0]).vertices.SequenceEqual(reference), Is.True);
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
